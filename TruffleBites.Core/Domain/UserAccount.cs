using System;
using System.Collections.Generic;
using System.Text;

namespace TruffleBites.Core.Domain
{
    public sealed record UserAccount(int Id, string Username, string? Name, Uri? AvatarUri)
    {
        public string DisplayName => string.IsNullOrWhiteSpace(Name) ? Username : Name;
    }
}
