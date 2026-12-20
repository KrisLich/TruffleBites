using System;
using System.Collections.Generic;
using System.Text;
using Wpf.Ui.Abstractions;

namespace TruffleBites.UI.Navigation;

public sealed class PageProvider(IServiceProvider services) : INavigationViewPageProvider
{
    public object? GetPage(Type pageType) => services.GetService(pageType);
}
