using System;
using System.Collections.Generic;
using System.Text;

namespace TruffleBites.UI.Messages;

public sealed record MovieRatedMessage(int MovieId, double Rating);
