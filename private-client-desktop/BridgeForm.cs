namespace PrivateClientOverlay;

public sealed class BridgeForm : Form
{
    private readonly StudioBridgeServer server;
    private readonly Label statusLabel = new();
    private readonly Label placeLabel = new();
    private readonly Label gameLabel = new();
    private readonly Label modeLabel = new();
    private readonly Label playersLabel = new();
    private readonly Label objectsLabel = new();
    private readonly Label selectionLabel = new();
    private readonly Label updatedLabel = new();

    public BridgeForm(StudioBridgeServer bridgeServer)
    {
        server = bridgeServer;
        Text = "Roblox Studio 실시간 연결";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(510, 590);
        MinimumSize = new Size(510, 590);
        BackColor = Color.FromArgb(10, 17, 30);
        ForeColor = Color.FromArgb(237, 244, 255);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        Icon = SystemIcons.Shield;
        BuildUi();
        server.StatusChanged += OnStatusChanged;
        server.TelemetryReceived += OnTelemetryReceived;
        FormClosed += (_, _) =>
        {
            server.StatusChanged -= OnStatusChanged;
            server.TelemetryReceived -= OnTelemetryReceived;
        };
        OnStatusChanged("로컬 브리지 준비 완료 · 플러그인 연결 대기 중");
        if (server.LatestTelemetry is not null) OnTelemetryReceived(server.LatestTelemetry);
    }

    private Label MakeLabel(string text, int x, int y, int width, int height, float size = 9.5f, bool bold = false, Color? color = null)
        => new()
        {
            Text = text, Location = new Point(x, y), Size = new Size(width, height),
            ForeColor = color ?? Color.FromArgb(225, 236, 249), BackColor = Color.Transparent,
            Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular)
        };

    private Panel MakeCard(int x, int y, int width, int height)
        => new() { Location = new Point(x, y), Size = new Size(width, height), BackColor = Color.FromArgb(20, 32, 52) };

    private Button MakeButton(string text, Color color)
    {
        var button = new Button
        {
            Text = text, FlatStyle = FlatStyle.Flat, BackColor = color, ForeColor = Color.White,
            Font = new Font("Segoe UI", 9, FontStyle.Bold), Cursor = Cursors.Hand
        };
        button.FlatAppearance.BorderSize = 0;
        return button;
    }

    private void BuildUi()
    {
        Controls.Add(MakeLabel("ROBLOX STUDIO LIVE BRIDGE", 22, 18, 450, 28, 15, true));
        Controls.Add(MakeLabel("Studio 플러그인에서 보내는 데이터를 이 앱에서 확인합니다.", 23, 49, 460, 22, 9, false, Color.FromArgb(151, 172, 194)));

        var connection = MakeCard(18, 82, 474, 96);
        connection.Controls.Add(MakeLabel("CONNECTION", 14, 10, 220, 18, 8.5f, true, Color.FromArgb(120, 230, 198)));
        statusLabel.SetBounds(14, 38, 440, 24);
        statusLabel.Font = new Font("Segoe UI", 11, FontStyle.Bold);
        statusLabel.ForeColor = Color.FromArgb(120, 230, 198);
        connection.Controls.Add(statusLabel);
        connection.Controls.Add(MakeLabel($"Local only · 127.0.0.1:{StudioBridgeServer.Port}", 14, 67, 440, 18, 8.5f, false, Color.FromArgb(157, 178, 201)));
        Controls.Add(connection);

        var token = MakeCard(18, 190, 474, 88);
        token.Controls.Add(MakeLabel("ONE-TIME SESSION TOKEN", 14, 9, 260, 18, 8.5f, true, Color.FromArgb(175, 156, 255)));
        var tokenBox = new TextBox
        {
            Text = server.Token, ReadOnly = true, Location = new Point(14, 34), Size = new Size(325, 30),
            BackColor = Color.FromArgb(8, 15, 27), ForeColor = Color.FromArgb(224, 237, 255),
            BorderStyle = BorderStyle.FixedSingle, Font = new Font("Consolas", 10, FontStyle.Bold)
        };
        token.Controls.Add(tokenBox);
        var copy = MakeButton("토큰 복사", Color.FromArgb(48, 80, 111));
        copy.SetBounds(350, 33, 108, 31);
        copy.Click += (_, _) =>
        {
            try { Clipboard.SetText(server.Token); MessageBox.Show(this, "토큰을 복사했습니다.", "Private Client", MessageBoxButtons.OK, MessageBoxIcon.Information); }
            catch { MessageBox.Show(this, "복사하지 못했습니다.", "Private Client", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        };
        token.Controls.Add(copy);
        Controls.Add(token);

        var live = MakeCard(18, 290, 474, 166);
        live.Controls.Add(MakeLabel("LIVE DATA", 14, 9, 240, 18, 8.5f, true, Color.FromArgb(120, 230, 198)));
        placeLabel.SetBounds(14, 36, 440, 20);
        gameLabel.SetBounds(14, 60, 440, 20);
        modeLabel.SetBounds(14, 84, 440, 20);
        playersLabel.SetBounds(14, 108, 440, 20);
        objectsLabel.SetBounds(14, 132, 440, 20);
        foreach (var label in new[] { placeLabel, gameLabel, modeLabel, playersLabel, objectsLabel })
        {
            label.Font = new Font("Segoe UI", 9.5f);
            label.ForeColor = Color.FromArgb(221, 235, 250);
            live.Controls.Add(label);
        }
        Controls.Add(live);

        var selection = MakeCard(18, 468, 474, 62);
        selectionLabel.SetBounds(14, 8, 445, 44);
        selectionLabel.Font = new Font("Segoe UI", 9);
        selectionLabel.ForeColor = Color.FromArgb(166, 184, 205);
        selection.Controls.Add(selectionLabel);
        Controls.Add(selection);

        updatedLabel.SetBounds(22, 540, 460, 18);
        updatedLabel.Font = new Font("Segoe UI", 8.5f);
        updatedLabel.ForeColor = Color.FromArgb(143, 163, 188);
        Controls.Add(updatedLabel);

        var close = MakeButton("닫기", Color.FromArgb(43, 64, 89));
        close.SetBounds(382, 557, 110, 28);
        close.Click += (_, _) => Close();
        Controls.Add(close);
    }

    private void OnStatusChanged(string status)
    {
        if (IsDisposed) return;
        void Update()
        {
            if (IsDisposed) return;
            statusLabel.Text = status;
            statusLabel.ForeColor = status.Contains("연결됨") ? Color.FromArgb(120, 230, 198) : Color.FromArgb(244, 211, 126);
        }
        if (IsHandleCreated && InvokeRequired) { try { BeginInvoke((Action)Update); } catch { } }
        else if (IsHandleCreated) Update();
    }

    private void OnTelemetryReceived(StudioTelemetry data)
    {
        if (IsDisposed) return;
        void Update()
        {
            if (IsDisposed) return;
            placeLabel.Text = $"Place ID: {data.PlaceId}";
            gameLabel.Text = $"Experience ID: {data.GameId}";
            modeLabel.Text = $"테스트 상태: {(data.IsRunning ? "Play 테스트 실행 중" : "Studio 편집 모드")}";
            playersLabel.Text = $"현재 테스트 플레이어 수: {data.PlayerCount}";
            objectsLabel.Text = $"Workspace 최상위 오브젝트 수: {data.WorkspaceChildCount}";
            selectionLabel.Text = "선택 항목: " + (data.Selection.Length == 0 ? "없음" : string.Join(", ", data.Selection));
            updatedLabel.Text = $"마지막 업데이트: {data.ReceivedAt:HH:mm:ss}";
        }
        if (IsHandleCreated && InvokeRequired) { try { BeginInvoke((Action)Update); } catch { } }
        else if (IsHandleCreated) Update();
    }
}
