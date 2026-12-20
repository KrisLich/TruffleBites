namespace TruffleBites.UI.Features.Compare;

public enum ComparisonFilter { All, Both, OnlyTheirs, OnlyMine }

public sealed record FilterOption(ComparisonFilter Filter, string Label);