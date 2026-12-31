using System.Diagnostics;
using System.Globalization;
using Avalonia.Threading;
using libQBAvalonia.DialogServices;
using libQBAvalonia.Localization;
using libQBAvalonia.Settings;
using QBMidicon.Models;

namespace QBMidicon.Services;

public static class StartupNotice
{
    public static GenericDialog CreateDialog(string title, string message, DialogType type)
    {
        var options = GenericDialogOptions.Create(type, message, title);

        var vm = new GenericDialogViewModel
        {
            Title = options.Title,
            Message = options.Message,
            Icon = options.Icon,
            IconColor = options.IconColor,
            ShowCancel = false
        };

        var dialog = new GenericDialog { DataContext = vm };
        vm.CompletionSource.Task.ContinueWith(_ => Dispatcher.UIThread.Post(dialog.Close));
        return dialog;
    }

    public static void ShowAndWait(GenericDialog dialog)
    {
        var frame = new DispatcherFrame();
        dialog.Closed += (_, _) => frame.Continue = false;
        dialog.Show();
        Dispatcher.UIThread.PushFrame(frame);
    }

    public static bool TryShowAndWait(GenericDialog dialog)
    {
        try
        {
            ShowAndWait(dialog);
            return true;
        }
        catch (Exception ex)
        {
            Trace.TraceError($"Failed to show the notice dialog: {ex}");
            return false;
        }
    }

    public static string FromReport(string filePath, SettingLoadReport report)
    {
        var messages = new List<string>();

        if (report.IsFileInvalid)
        {
            messages.Add(Format(
                "Setting_Notice_FileInvalid",
                "The settings file could not be read and defaults were restored.\nFile: {0}\nBackup: {1}",
                filePath,
                report.BackupPath));
        }

        var fallbackCode = report.InvalidLanguage ?? report.UnavailableLanguage;
        if (fallbackCode != null)
        {
            var isDisabledPack = report.HasPackErrors
                && report.PackErrors.Any(e => string.Equals(e.FolderName, fallbackCode, StringComparison.OrdinalIgnoreCase));

            if (isDisabledPack)
            {
                messages.Add(Format(
                    "Language_Notice_LanguagePackDisabled",
                    "The selected language pack '{0}' could not be loaded. Falling back to English.",
                    fallbackCode));
            }
            else if (report.IsLanguageInvalid)
            {
                messages.Add(Format(
                    "Setting_Notice_LanguageInvalid",
                    "The configured language '{0}' is invalid. Falling back to English.",
                    fallbackCode));
            }
            else
            {
                messages.Add(Format(
                    "Language_Notice_LanguageUnavailable",
                    "The configured language '{0}' is unavailable. Falling back to English.",
                    fallbackCode));
            }
        }

        if (report.HasPackErrors)
        {
            var header = Resolve("Language_Notice_PackErrors", "Some external language packs could not be loaded:");
            var lines = new List<string> { header };
            foreach (var error in report.PackErrors)
            {
                lines.Add(string.Empty);
                lines.Add(Format(
                    "Language_Notice_PackErrorItem",
                    "{0} ({1}): {2}",
                    error.FolderName,
                    error.Path,
                    error.Reason));
            }

            messages.Add(string.Join(Environment.NewLine, lines));
        }

        return messages.Count == 0 ? null : string.Join(Environment.NewLine + Environment.NewLine, messages);
    }

    public static string HostFailure(Exception exception)
    {
        Trace.TraceError($"Host failure: {exception}");
        return Resolve("Startup_Error_Failed", "Failed to start the application.");
    }

    public static string StartupFailure(Exception exception, string filePath)
    {
        Trace.TraceError($"Startup setting failure ({filePath}): {exception}");
        return exception switch
        {
            SettingBackupException backup => Format(
                "Setting_Error_BackupFailed",
                "Failed to back up the settings file:\n{0}",
                backup.FilePath),
            SettingStoreException store => Format(
                "Setting_Error_ReadFailed",
                "Failed to read the settings file:\n{0}",
                store.FilePath),
            _ => Format(
                "Setting_Error_ReadFailed",
                "Failed to read the settings file:\n{0}",
                filePath),
        };
    }

    public static string SaveFailure(SettingSaveException exception)
    {
        Trace.TraceError($"Setting save failure ({exception.FilePath}): {exception}");
        return Format(
            "Setting_Error_SaveFailed",
            "Failed to save the settings file:\n{0}",
            exception.FilePath);
    }

    private static string Resolve(string key, string fallback)
    {
        return LocalizationManager.Instance[$"QBMidicon.Resources.{key}"] ?? fallback;
    }

    private static string Format(string key, string fallback, params object[] args)
    {
        var template = Resolve(key, fallback);
        return string.Format(CultureInfo.CurrentCulture, template, args);
    }
}
