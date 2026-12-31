using libQBAvalonia.DialogServices;

namespace QBMidicon.Tests;

internal sealed class FakeDialogService : IDialogService
{
    public string? NextOpenFilePath { get; set; }
    public string? NextSaveFilePath { get; set; }
    public string? NextSelectFolderPath { get; set; }
    public bool? NextConfirmResult { get; set; } = true;

    public List<string> ErrorMessages { get; } = [];
    public List<string> ConfirmMessages { get; } = [];

    public Task<string?> ShowOpenFileDialog(string? title, string? filter = "", string? path = "")
        => Task.FromResult(NextOpenFilePath);

    public Task<string?> ShowSaveFileDialog(string? title, string? filter = "", string? path = "", string? suggestedFileName = "")
        => Task.FromResult(NextSaveFilePath);

    public Task<string?> ShowSelectFolderDialog(string? title, string? path = "")
        => Task.FromResult(NextSelectFolderPath);

    public Task<bool?> ShowGenericDialogAsync(GenericDialogOptions options)
        => Task.FromResult<bool?>(true);

    public Task ShowInformationAsync(string message, string? title = null)
        => Task.CompletedTask;

    public Task ShowAlertAsync(string message, string? title = null)
        => Task.CompletedTask;

    public Task ShowErrorAsync(string message, string? title = null)
    {
        ErrorMessages.Add(message);
        return Task.CompletedTask;
    }

    public Task<bool?> ShowWarningAsync(string message, string? title = null)
        => Task.FromResult<bool?>(true);

    public Task<bool?> ShowConfirmAsync(string message, string? title = null)
    {
        ConfirmMessages.Add(message);
        return Task.FromResult(NextConfirmResult);
    }
}
