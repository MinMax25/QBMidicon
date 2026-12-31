using System.Diagnostics;
using System.IO.Pipes;
using System.Text;

namespace QBMidicon.Utilities;

// 単一起動の判定（名前付きMutex）と、既存プロセスへの前面化要求（名前付きパイプ）を担当する。
public sealed class SingleInstanceGuard : IDisposable
{
    private const string ActivateCommand = "Activate";

    private static readonly TimeSpan RetryLimit = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan RetryInterval = TimeSpan.FromMilliseconds(200);
    private static readonly TimeSpan ConnectTimeout = TimeSpan.FromMilliseconds(200);
    private static readonly TimeSpan ReadTimeout = TimeSpan.FromSeconds(2);
    private static readonly UTF8Encoding Utf8NoBom = new(false);

    private readonly Mutex _mutex;
    private readonly string _pipeName;
    private CancellationTokenSource _cts;
    private Task _serverTask;

    private SingleInstanceGuard(Mutex mutex, string pipeName)
    {
        _mutex = mutex;
        _pipeName = pipeName;
    }

    public static SingleInstanceGuard TryAcquire(string appName)
    {
        var mutex = new Mutex(true, appName, out var createdNew);
        if (!createdNew)
        {
            mutex.Dispose();
            return null;
        }

        return new SingleInstanceGuard(mutex, BuildPipeName(appName));
    }

    public static bool RequestActivation(string appName)
    {
        var pipeName = BuildPipeName(appName);
        var stopwatch = Stopwatch.StartNew();

        while (true)
        {
            try
            {
                using var client = new NamedPipeClientStream(".", pipeName, PipeDirection.Out, PipeOptions.CurrentUserOnly);
                client.Connect((int)ConnectTimeout.TotalMilliseconds);

                ForegroundActivation.AllowServerToActivate(client);

                using var writer = new StreamWriter(client, Utf8NoBom);
                writer.WriteLine(ActivateCommand);
                return true;
            }
            catch (Exception ex) when (ex is TimeoutException or IOException or UnauthorizedAccessException)
            {
                Trace.TraceWarning($"SingleInstance: 前面化要求の送信に失敗しました。{ex.Message}");
            }

            if (stopwatch.Elapsed >= RetryLimit)
            {
                Trace.TraceError("SingleInstance: 起動済みのインスタンスへ接続できなかったため、要求を諦めて終了します。");
                return false;
            }

            Thread.Sleep(RetryInterval);
        }
    }

    public void StartServer(Action onActivate)
    {
        _cts = new CancellationTokenSource();
        var token = _cts.Token;
        _serverTask = Task.Run(() => RunServerAsync(onActivate, token));
    }

    private async Task RunServerAsync(Action onActivate, CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try
            {
                await using var server = new NamedPipeServerStream(
                    _pipeName,
                    PipeDirection.In,
                    1,
                    PipeTransmissionMode.Byte,
                    PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);

                await server.WaitForConnectionAsync(token);

                using var readCts = CancellationTokenSource.CreateLinkedTokenSource(token);
                readCts.CancelAfter(ReadTimeout);
                using var reader = new StreamReader(server, Utf8NoBom);
                var command = await reader.ReadLineAsync(readCts.Token);

                if (command == ActivateCommand)
                {
                    onActivate();
                }
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                Trace.TraceError($"SingleInstance: 待受処理で例外が発生しました。{ex}");
                try
                {
                    await Task.Delay(RetryInterval, token);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
    }

    public void Dispose()
    {
        if (_cts != null)
        {
            _cts.Cancel();
            try
            {
                _serverTask?.Wait(TimeSpan.FromSeconds(1));
            }
            catch (AggregateException ex)
            {
                Trace.TraceError($"SingleInstance: 待受の停止で例外が発生しました。{ex}");
            }

            _cts.Dispose();
            _cts = null;
        }

        _mutex.ReleaseMutex();
        _mutex.Dispose();
    }

    private static string BuildPipeName(string appName)
    {
        var user = string.Concat(Environment.UserName.Select(c => char.IsLetterOrDigit(c) ? c : '_'));
        return $"{appName}.Activate.{user}.{Process.GetCurrentProcess().SessionId}";
    }
}
