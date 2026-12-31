using System.Diagnostics;

namespace QBMidicon.Services;

// 終了状態と終了処理を一箇所に集約し、保存・停止・破棄の競合を防ぐ。
public sealed class ShutdownCoordinator
{
    public enum ShutdownState
    {
        Running,
        Stopping,
        Stopped,
    }

    private readonly object _gate = new();
    private readonly Action _saveSettings;
    private readonly Func<Task> _stopHostAsync;
    private readonly Action _disposeHost;
    private readonly Action<Exception> _reportSaveFailure;
    private readonly Func<bool> _requestShutdown;
    private readonly Action<string, Exception> _logError;
    private ShutdownState _state = ShutdownState.Running;
    private Task _shutdownTask = Task.CompletedTask;

    public ShutdownCoordinator(
        Action saveSettings,
        Func<Task> stopHostAsync,
        Action disposeHost,
        Action<Exception> reportSaveFailure,
        Func<bool> requestShutdown,
        Action<string, Exception> logError = null)
    {
        _saveSettings = saveSettings;
        _stopHostAsync = stopHostAsync;
        _disposeHost = disposeHost;
        _reportSaveFailure = reportSaveFailure;
        _requestShutdown = requestShutdown;
        _logError = logError ?? DefaultLogError;
    }

    public ShutdownState State
    {
        get
        {
            lock (_gate)
            {
                return _state;
            }
        }
    }

    public Task ShutdownTask
    {
        get
        {
            lock (_gate)
            {
                return _shutdownTask;
            }
        }
    }

    public bool TryBeginShutdown()
    {
        lock (_gate)
        {
            if (_state != ShutdownState.Running)
            {
                return false;
            }

            _state = ShutdownState.Stopping;
            _shutdownTask = RunShutdownAsync();
            return true;
        }
    }

    public void RunSynchronousShutdown(string reason)
    {
        lock (_gate)
        {
            if (_state == ShutdownState.Stopping)
            {
                _logError($"終了処理の実行中に終了要求を受けたため、同期終了を行いません（{reason}）", null);
                return;
            }

            if (_state == ShutdownState.Stopped)
            {
                return;
            }

            _state = ShutdownState.Stopping;
        }

        try
        {
            SaveSettingsSafely();
            DisposeHostSafely();
        }
        finally
        {
            SetState(ShutdownState.Stopped);
        }
    }

    private async Task RunShutdownAsync()
    {
        await Task.Yield();

        Exception saveFailure = null;
        try
        {
            saveFailure = SaveSettingsSafely();
            await StopHostSafelyAsync();
            DisposeHostSafely();
        }
        finally
        {
            SetState(ShutdownState.Stopped);
        }

        if (saveFailure != null)
        {
            ReportSaveFailureSafely(saveFailure);
        }

        RequestShutdownSafely();
    }

    private Exception SaveSettingsSafely()
    {
        try
        {
            _saveSettings();
            return null;
        }
        catch (Exception ex)
        {
            _logError("設定の保存に失敗しました", ex);
            return ex;
        }
    }

    private async Task StopHostSafelyAsync()
    {
        try
        {
            await _stopHostAsync();
        }
        catch (Exception ex)
        {
            _logError("ホストの停止に失敗しました", ex);
        }
    }

    private void DisposeHostSafely()
    {
        try
        {
            _disposeHost();
        }
        catch (Exception ex)
        {
            _logError("ホストの破棄に失敗しました", ex);
        }
    }

    private void ReportSaveFailureSafely(Exception saveFailure)
    {
        try
        {
            _reportSaveFailure(saveFailure);
        }
        catch (Exception ex)
        {
            _logError("設定保存失敗の通知に失敗しました", ex);
        }
    }

    private void RequestShutdownSafely()
    {
        try
        {
            if (!_requestShutdown())
            {
                _logError("終了要求が受理されませんでした", null);
            }
        }
        catch (Exception ex)
        {
            _logError("終了要求に失敗しました", ex);
        }
    }

    private void SetState(ShutdownState state)
    {
        lock (_gate)
        {
            _state = state;
        }
    }

    private static void DefaultLogError(string message, Exception exception)
    {
        if (exception == null)
        {
            Trace.TraceWarning(message);
            return;
        }

        Trace.TraceError($"{message}: {exception}");
    }
}
