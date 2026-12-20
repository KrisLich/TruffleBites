using System;
using System.Collections.Generic;
using System.Text;

namespace TruffleBites.UI.Services;

public interface IFileDialogs
{
    string? AskSavePath(string suggestedName, string filter);
    string? AskOpenPath(string filter);
}