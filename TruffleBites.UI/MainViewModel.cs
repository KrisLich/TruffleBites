using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using TruffleBites.Core.Abstractions;
using TruffleBites.Core.Domain;
using TruffleBites.UI.Messages;

namespace TruffleBites.UI;

public sealed partial class MainViewModel : IRecipient<SignOutRequestedMessage>, IDisposable
{
    private readonly IAuthenticationService _authentication;
    private readonly IMessenger _messenger;

    public MainViewModel(IAuthenticationService authentication, IMessenger messenger)
    {
        _authentication = authentication;
        _messenger = messenger;

        Account = authentication.CurrentAccount
            ?? throw new InvalidOperationException("MainViewModel requires a logged-in user.");

        messenger.RegisterAll(this);
    }

    public UserAccount Account { get; }
    public bool HasAvatar => Account.AvatarUri is not null;
    public bool HasNoAvatar => !HasAvatar;

    public event Action? SignedOut;

    public void Receive(SignOutRequestedMessage message) => SignOutCommand.Execute(null);

    [RelayCommand]
    private async Task SignOutAsync()
    {
        await _authentication.SignOutAsync();
        SignedOut?.Invoke();
    }

    // Called when this login's scope is disposed. Without it, a previous login's view model
    // would still react to the next sign-out request and open a second login window.
    public void Dispose() => _messenger.UnregisterAll(this);
}