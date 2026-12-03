using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace PrivateClientOverlay;

public sealed record StudioTelemetry(long PlaceId, long GameId, bool IsRunning, int PlayerCount, int WorkspaceChildCount, string[] Selection, DateTimeOffset ReceivedAt);

public sealed class StudioBridgeServer : IDisposable
{
    public const int Port = 43172;
    private const string WsGuid = "258EAFA5-E914-47DA-95CA-C5AB0DC85B11";
    private readonly CancellationTokenSource stop = new();
    private TcpListener? listener;
    private WebSocket? activeSocket;
    public string Token { get; } = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
    public bool IsConnected { get; private set; }
    public StudioTelemetry? LatestTelemetry { get; private set; }
    public event Action<string>? StatusChanged;
    public event Action<StudioTelemetry>? TelemetryReceived;

    public void Start()
    {
        try
        {
            listener = new TcpListener(IPAddress.Loopback, Port);
            listener.Start();
            SetStatus($"로컬 브리지 준비 완료 · 127.0.0.1:{Port}");
            _ = Task.Run(() => AcceptLoopAsync(stop.Token));
        }
        catch (Exception ex) { SetStatus($"브리지 시작 실패: {ex.Message}"); }
    }

    private async Task AcceptLoopAsync(CancellationToken ct)
    {
        try
        {
            while (!ct.IsCancellationRequested && listener is not null)
            {
                TcpClient client = await listener.AcceptTcpClientAsync(ct);
                _ = Task.Run(() => HandleClientAsync(client, ct), ct);
            }
        }
        catch (OperationCanceledException) { }
        catch (ObjectDisposedException) { }
        catch (Exception ex) { SetStatus($"연결 서버 오류: {ex.Message}"); }
    }

    private async Task HandleClientAsync(TcpClient client, CancellationToken ct)
    {
        using (client)
        {
            WebSocket? socket = null;
            try
            {
                NetworkStream stream = client.GetStream();
                string? header = await ReadHeaderAsync(stream, ct);
                if (header is null || !TryUpgrade(header, out string response))
                {
                    await stream.WriteAsync(Encoding.ASCII.GetBytes("HTTP/1.1 400 Bad Request\r\nConnection: close\r\nContent-Length: 0\r\n\r\n"), ct);
                    return;
                }
                await stream.WriteAsync(Encoding.ASCII.GetBytes(response), ct);
                socket = WebSocket.CreateFromStream(stream, true, null, TimeSpan.FromSeconds(20));
                activeSocket = socket;

                string? auth = await ReceiveTextAsync(socket, ct);
                if (auth is null || !Authorized(auth))
                {
                    SetStatus("인증 실패 · 앱의 현재 토큰을 플러그인에 입력하세요.");
                    try { await socket.CloseOutputAsync(WebSocketCloseStatus.PolicyViolation, "Invalid token", CancellationToken.None); } catch { }
                    return;
                }

                IsConnected = true;
                SetStatus("Roblox Studio 연결됨 · 실시간 수신 중");
                await SendJsonAsync(socket, new { kind = "auth_ok", app = "Private Client Companion" }, ct);

                while (!ct.IsCancellationRequested && socket.State == WebSocketState.Open)
                {
                    string? text = await ReceiveTextAsync(socket, ct);
                    if (text is null) break;
                    if (ParseTelemetry(text, out StudioTelemetry? telemetry) && telemetry is not null)
                    {
                        LatestTelemetry = telemetry;
                        TelemetryReceived?.Invoke(telemetry);
                    }
                }
            }
            catch (OperationCanceledException) { }
            catch (WebSocketException) { }
            catch (IOException) { }
            catch (Exception ex) { SetStatus($"연결 처리 오류: {ex.Message}"); }
            finally
            {
                if (ReferenceEquals(activeSocket, socket)) activeSocket = null;
                if (socket is not null)
                {
                    try { if (socket.State == WebSocketState.Open) await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "Closed", CancellationToken.None); } catch { }
                    socket.Dispose();
                }
                if (IsConnected)
                {
                    IsConnected = false;
                    SetStatus("Studio 연결이 끊어졌습니다. 플러그인에서 다시 연결하세요.");
                }
            }
        }
    }

    private static async Task<string?> ReadHeaderAsync(NetworkStream stream, CancellationToken ct)
    {
        using var buffer = new MemoryStream();
        byte[] one = new byte[1];
        while (buffer.Length < 16384)
        {
            int n = await stream.ReadAsync(one.AsMemory(0, 1), ct);
            if (n == 0) return null;
            buffer.WriteByte(one[0]);
            if (buffer.Length >= 4)
            {
                byte[] bytes = buffer.GetBuffer();
                int end = (int)buffer.Length;
                if (bytes[end - 4] == 13 && bytes[end - 3] == 10 && bytes[end - 2] == 13 && bytes[end - 1] == 10)
                    return Encoding.ASCII.GetString(bytes, 0, end);
            }
        }
        return null;
    }

    private static bool TryUpgrade(string header, out string response)
    {
        response = "";
        string[] lines = header.Split("\r\n", StringSplitOptions.None);
        if (lines.Length == 0 || !lines[0].StartsWith("GET /studio ", StringComparison.Ordinal)) return false;
        string? key = null;
        bool upgrade = false;
        foreach (string line in lines.Skip(1))
        {
            int i = line.IndexOf(':');
            if (i < 1) continue;
            string name = line[..i].Trim();
            string value = line[(i + 1)..].Trim();
            if (name.Equals("Sec-WebSocket-Key", StringComparison.OrdinalIgnoreCase)) key = value;
            if (name.Equals("Upgrade", StringComparison.OrdinalIgnoreCase) && value.Equals("websocket", StringComparison.OrdinalIgnoreCase)) upgrade = true;
        }
        if (string.IsNullOrWhiteSpace(key) || !upgrade) return false;
        string accept = Convert.ToBase64String(SHA1.HashData(Encoding.ASCII.GetBytes(key + WsGuid)));
        response = "HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\n" +
                   $"Sec-WebSocket-Accept: {accept}\r\n\r\n";
        return true;
    }

    private bool Authorized(string json)
    {
        try
        {
            using JsonDocument doc = JsonDocument.Parse(json);
            JsonElement root = doc.RootElement;
            if (!root.TryGetProperty("kind", out JsonElement kind) || kind.GetString() != "auth") return false;
            if (!root.TryGetProperty("token", out JsonElement tokenNode)) return false;
            byte[] given = Encoding.UTF8.GetBytes(tokenNode.GetString() ?? "");
            byte[] expected = Encoding.UTF8.GetBytes(Token);
            return given.Length == expected.Length && CryptographicOperations.FixedTimeEquals(given, expected);
        }
        catch { return false; }
    }

    private static bool ParseTelemetry(string json, out StudioTelemetry? telemetry)
    {
        telemetry = null;
        try
        {
            using JsonDocument doc = JsonDocument.Parse(json);
            JsonElement root = doc.RootElement;
            if (!root.TryGetProperty("kind", out JsonElement kind) || kind.GetString() != "telemetry") return false;
            long placeId = ReadLong(root, "placeId");
            long gameId = ReadLong(root, "gameId");
            bool running = root.TryGetProperty("isRunning", out JsonElement runningNode) && runningNode.ValueKind == JsonValueKind.True;
            int players = (int)Math.Clamp(ReadLong(root, "playerCount"), 0, 100000);
            int children = (int)Math.Clamp(ReadLong(root, "workspaceChildCount"), 0, 100000);
            var selected = new List<string>();
            if (root.TryGetProperty("selection", out JsonElement list) && list.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement item in list.EnumerateArray().Take(10))
                {
                    if (item.ValueKind != JsonValueKind.String) continue;
                    string value = new string((item.GetString() ?? "").Where(c => !char.IsControl(c)).Take(70).ToArray());
                    if (!string.IsNullOrWhiteSpace(value)) selected.Add(value);
                }
            }
            telemetry = new StudioTelemetry(placeId, gameId, running, players, children, selected.ToArray(), DateTimeOffset.Now);
            return true;
        }
        catch { return false; }
    }

    private static long ReadLong(JsonElement root, string key)
        => root.TryGetProperty(key, out JsonElement node) && node.TryGetInt64(out long value) ? value : 0;

    private static async Task<string?> ReceiveTextAsync(WebSocket socket, CancellationToken ct)
    {
        byte[] buffer = new byte[8192];
        using var message = new MemoryStream();
        while (true)
        {
            WebSocketReceiveResult result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), ct);
            if (result.MessageType == WebSocketMessageType.Close) return null;
            if (result.MessageType != WebSocketMessageType.Text) continue;
            if (message.Length + result.Count > 32768) return null;
            message.Write(buffer, 0, result.Count);
            if (result.EndOfMessage) return Encoding.UTF8.GetString(message.ToArray());
        }
    }

    private static Task SendJsonAsync(WebSocket socket, object data, CancellationToken ct)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(data));
        return socket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, ct);
    }

    private void SetStatus(string value) => StatusChanged?.Invoke(value);

    public void Dispose()
    {
        stop.Cancel();
        try { listener?.Stop(); } catch { }
        try { activeSocket?.Abort(); } catch { }
        stop.Dispose();
        listener = null;
    }
}
