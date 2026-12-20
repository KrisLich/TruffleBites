using System;
using System.Collections.Generic;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TruffleBites.Core.Abstractions;

namespace TruffleBites.UI.Features.Login
{
    public sealed partial class LoginViewModel(
    IAuthenticationService authentication,
    IUrlLauncher urlLauncher) : ObservableObject
    {
        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(StartLoginCommand), nameof(CompleteLoginCommand))]
        private bool _isBusy;

        [ObservableProperty]
        private bool _isAwaitingApproval;

        [ObservableProperty]
        private string? _errorMessage;

        [ObservableProperty]
        private string? _approvalUrl;

        public event Action? LoginSucceeded;

        [RelayCommand(CanExecute = nameof(CanRun))]
        private Task StartLoginAsync() => RunAsync(async () =>
        {
            var url = await authentication.BeginLoginAsync();
            ApprovalUrl = url.AbsoluteUri;
            IsAwaitingApproval = true;

            try
            {
                urlLauncher.Open(url);
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Could not open your browser ({ex.Message}). Copy the link below into it instead.";
            }
        });

        [RelayCommand(CanExecute = nameof(CanRun))]
        private Task CompleteLoginAsync() => RunAsync(async () =>
        {
            await authentication.CompleteLoginAsync();
            LoginSucceeded?.Invoke();
        });

        private bool CanRun() => !IsBusy;

        private async Task RunAsync(Func<Task> action)
        {
            ErrorMessage = null;
            IsBusy = true;
            try
            {
                await action();
            }
            catch (Exception ex)
            {
                // Placeholder: later, Infrastructure will translate TMDbLib errors
                // into friendly domain errors and this catch gets narrower.
                ErrorMessage = ex.Message;
            }
            finally
            {
                IsBusy = false;
            }
        }
    }
}
