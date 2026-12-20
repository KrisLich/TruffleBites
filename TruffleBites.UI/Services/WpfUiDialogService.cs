using System;
using System.Collections.Generic;
using System.Text;
using Wpf.Ui.Controls;

namespace TruffleBites.UI.Services;

public sealed class WpfUiDialogService : IDialogService
{
    public async Task<bool> ConfirmAsync(string title, string message, string confirmText)
    {
        var box = new Wpf.Ui.Controls.MessageBox
        {
            Title = title,
            Content = message,
            PrimaryButtonText = confirmText,
            CloseButtonText = "Cancel",
            Owner = System.Windows.Application.Current.MainWindow
        };

        var result = await box.ShowDialogAsync();
        return result == Wpf.Ui.Controls.MessageBoxResult.Primary;
    }
}
