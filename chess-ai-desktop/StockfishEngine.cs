using System.Diagnostics;

namespace KnightMind;

public sealed class StockfishEngine : IDisposable
{
    private readonly string executablePath;
    private readonly object sync = new();
    private readonly SemaphoreSlim commandLock = new(1, 1);
    private Process? process;
    private TaskCompletionSource<string>? waiter;
    private Func<string, bool>? waiterPredicate;
    private readonly List<string> recentOutput = new();

    public bool IsRunning => process is { HasExited: false };

    public StockfishEngine(string executablePath)
    {
        this.executablePath = executablePath;
    }

    public async Task StartAsync()
    {
        if (!File.Exists(executablePath))
            throw new FileNotFoundException("Stockfish 엔진 파일을 찾을 수 없습니다.", executablePath);

        var start = new ProcessStartInfo
        {
            FileName = executablePath,
            WorkingDirectory = Path.GetDirectoryName(executablePath) ?? AppContext.BaseDirectory,
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        process = new Process { StartInfo = start, EnableRaisingEvents = true };
        process.OutputDataReceived += OnOutput;
        process.ErrorDataReceived += (_, e) =>
        {
            if (!string.IsNullOrWhiteSpace(e.Data))
                AddLog("[engine] " + e.Data);
        };
        if (!process.Start())
            throw new InvalidOperationException("Stockfish 프로세스를 시작하지 못했습니다.");

        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        await SendAndWaitAsync("uci", line => line.Trim() == "uciok", 12000);
        await SendAndWaitAsync("isready", line => line.Trim() == "readyok", 12000);
    }

    public async Task<string> GetBestMoveAsync(string fen, int elo, int moveTimeMs)
    {
        await commandLock.WaitAsync();
        try
        {
            EnsureRunning();
            SendLine("setoption name Threads value 1");
            SendLine("setoption name Hash value 128");
            SendLine("setoption name UCI_LimitStrength value true");
            SendLine($"setoption name UCI_Elo value {Math.Clamp(elo, 1320, 3190)}");
            await SendAndWaitAsync("isready", line => line.Trim() == "readyok", 10000);

            SendLine("position fen " + fen);
            string best = await SendAndWaitAsync(
                "go movetime " + Math.Clamp(moveTimeMs, 120, 5000),
                line => line.StartsWith("bestmove ", StringComparison.Ordinal),
                Math.Clamp(moveTimeMs, 120, 5000) + 15000);

            string[] parts = best.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 2 || parts[1] == "(none) ")
                return "";
            return parts[1].Trim();
        }
        finally
        {
            commandLock.Release();
        }
    }

    private async Task<string> SendAndWaitAsync(string command, Func<string, bool> predicate, int timeoutMs)
    {
        EnsureRunning();
        var completion = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        lock (sync)
        {
            if (waiter is not null)
                throw new InvalidOperationException("엔진이 다른 명령을 처리 중입니다.");
            waiter = completion;
            waiterPredicate = predicate;
        }

        try
        {
            SendLine(command);
            return await completion.Task.WaitAsync(TimeSpan.FromMilliseconds(timeoutMs));
        }
        catch
        {
            lock (sync)
            {
                if (ReferenceEquals(waiter, completion))
                {
                    waiter = null;
                    waiterPredicate = null;
                }
            }
            throw;
        }
    }

    private void OnOutput(object? sender, DataReceivedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(e.Data))
            return;

        AddLog(e.Data);
        lock (sync)
        {
            if (waiter is not null && waiterPredicate is not null && waiterPredicate(e.Data))
            {
                waiter.TrySetResult(e.Data);
                waiter = null;
                waiterPredicate = null;
            }
        }
    }

    private void AddLog(string line)
    {
        lock (recentOutput)
        {
            recentOutput.Add(line);
            if (recentOutput.Count > 40)
                recentOutput.RemoveAt(0);
        }
    }

    private void SendLine(string command)
    {
        EnsureRunning();
        process!.StandardInput.WriteLine(command);
        process.StandardInput.Flush();
    }

    private void EnsureRunning()
    {
        if (process is null || process.HasExited)
            throw new InvalidOperationException("Stockfish 엔진이 실행 중이 아닙니다.");
    }

    public void Dispose()
    {
        try
        {
            if (process is { HasExited: false })
            {
                try { process.StandardInput.WriteLine("quit"); } catch { }
                if (!process.WaitForExit(1200))
                    process.Kill(true);
            }
        }
        catch { }
        process?.Dispose();
        commandLock.Dispose();
    }
}
