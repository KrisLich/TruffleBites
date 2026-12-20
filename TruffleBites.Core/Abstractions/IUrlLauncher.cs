using System;
using System.Collections.Generic;
using System.Text;

namespace TruffleBites.Core.Abstractions
{
    public interface IUrlLauncher
    {
        void Open(Uri url);
    }
}
