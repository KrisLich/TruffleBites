using System;
using System.Collections.Generic;
using System.Text;
using System.Reflection;

namespace TruffleBites.UI.Features.About;

public sealed class AboutViewModel
{
    public string Version => AppInfo.Version;
}
