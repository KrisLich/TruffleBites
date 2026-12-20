using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using TruffleBites.Core.Abstractions;

namespace TruffleBites.Infrastructure
{
    public sealed class ShellUrlLauncher : IUrlLauncher
    {
        public void Open(Uri url) =>
            Process.Start(new ProcessStartInfo(url.AbsoluteUri) { UseShellExecute = true });
    }
}
