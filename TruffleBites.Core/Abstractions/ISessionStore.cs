using System;
using System.Collections.Generic;
using System.Text;

namespace TruffleBites.Core.Abstractions;

public interface ISessionStore
{
    Task<string?> LoadSessionIdAsync(CancellationToken ct = default);
    Task SaveSessionIdAsync(string sessionId, CancellationToken ct = default);
    Task ClearAsync(CancellationToken ct = default);
}
