using System;
using System.Collections.Generic;
using System.Text;
using TMDbLib.Client;
using TMDbLib.Objects.Authentication;
using TruffleBites.Core.Abstractions;
using TruffleBites.Core.Domain;

namespace TruffleBites.Infrastructure;

public sealed class TmdbAuthenticationService(TMDbClient client, ISessionStore sessionStore, TmdbImages images) : IAuthenticationService
{
    private string? _pendingRequestToken;

    public UserAccount? CurrentAccount { get; private set; }

    public async Task<UserAccount?> TryRestoreSessionAsync(CancellationToken ct = default)
    {
        var sessionId = await sessionStore.LoadSessionIdAsync(ct);
        if (sessionId is null)
            return null;

        try
        {
            return await ActivateSessionAsync(sessionId, ct);
        }
        catch (Exception)
        {
            // Expired, revoked, or we're offline: fall back to the login screen.
            // A stale saved session is harmless; the next successful login overwrites it.
            return null;
        }
    }

    public async Task<Uri> BeginLoginAsync(CancellationToken ct = default)
    {
        Token token = await client.AuthenticationRequestAutenticationTokenAsync(ct);
        _pendingRequestToken = token.RequestToken;

        return new Uri($"https://www.themoviedb.org/authenticate/{token.RequestToken}");
    }

    public async Task<UserAccount> CompleteLoginAsync(CancellationToken ct = default)
    {
        if (_pendingRequestToken is null)
            throw new InvalidOperationException("Call BeginLoginAsync first.");

        UserSession session = await client.AuthenticationGetUserSessionAsync(_pendingRequestToken, ct);
        var account = await ActivateSessionAsync(session.SessionId, ct);

        await sessionStore.SaveSessionIdAsync(session.SessionId, ct);
        _pendingRequestToken = null;

        return account;
    }

    private async Task<UserAccount> ActivateSessionAsync(string sessionId, CancellationToken ct)
    {
        await client.SetSessionInformationAsync(sessionId, SessionType.UserSession);

        var details = await client.AccountGetDetailsAsync(ct);
        await images.EnsureLoadedAsync(ct);

        var avatar = details.Avatar;
        var avatarUri = images.ProfileUri(avatar?.Tmdb?.AvatarPath);

        if (avatarUri is null && avatar?.Gravatar?.Hash is { Length: > 0 } hash)
            avatarUri = await TmdbImages.GravatarUriIfExistsAsync(hash, ct);

        CurrentAccount = new UserAccount(details.Id, details.Username, details.Name, avatarUri);
        return CurrentAccount;
    }

    public async Task SignOutAsync(CancellationToken ct = default)
    {
        await sessionStore.ClearAsync(ct);
        CurrentAccount = null;
        _pendingRequestToken = null;
    }
}
