using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Wpf.Ui.Controls;

namespace TruffleBites.UI.Features.Setup;

public partial class ApiKeySetupWindow : FluentWindow
{
    private readonly ApiKeySetupViewModel _viewModel;

    public ApiKeySetupWindow(ApiKeySetupViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();
        Loaded += (_, _) => KeyPasswordBox.Focus();
    }

    // A PasswordBox can't be bound, so its text is handed to the view model here.
    private void OnPasswordChanged(object sender, RoutedEventArgs e) =>
        _viewModel.ApiKey = KeyPasswordBox.Password;

    private void OnRevealChanged(object sender, RoutedEventArgs e)
    {
        if (ShowKeyCheckBox.IsChecked == true)
        {
            KeyPasswordBox.Visibility = Visibility.Collapsed;
            KeyTextBox.Visibility = Visibility.Visible;
            KeyTextBox.Focus();
            KeyTextBox.CaretIndex = KeyTextBox.Text.Length;
        }
        else
        {
            KeyPasswordBox.Password = _viewModel.ApiKey;
            KeyTextBox.Visibility = Visibility.Collapsed;
            KeyPasswordBox.Visibility = Visibility.Visible;
            KeyPasswordBox.Focus();
        }
    }
}