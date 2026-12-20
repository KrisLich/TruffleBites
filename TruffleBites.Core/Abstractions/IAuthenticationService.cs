using System;
using System.Collections.Generic;
using System.Text;
using TruffleBites.Core.Domain;

namespace TruffleBites.Core.Abstractions;

public interface IAuthenticationService
{
    UserAccount? CurrentAccount { get; }

    /// <summary>Tries to log in with a previously saved session. Returns null if there is none or it no longer works.</summary>
    Task<UserAccount?> TryRestoreSessionAsync(CancellationToken ct = default);

    /// <summary>Starts a login and returns the URL the user must open to approve it.</summary>
    Task<Uri> BeginLoginAsync(CancellationToken ct = default);

    /// <summary>Call after the user approved in the browser.</summary>
    Task<UserAccount> CompleteLoginAsync(CancellationToken ct = default);

    Task SignOutAsync(CancellationToken ct = default);
}
