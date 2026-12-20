using System;
using System.Collections.Generic;
using System.Text;

namespace TruffleBites.UI.Services;

public interface IDialogService
{
    Task<bool> ConfirmAsync(string title, string message, string confirmText);
}
