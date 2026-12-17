namespace FlowBoard.Domain;

/// <summary>
/// Fractional positions: a moved item lands on the midpoint between its neighbours,
/// so only one row changes. When two neighbours get too close the column is renumbered.
/// </summary>
public static class Positioning
{
    public const double Step = 1000d;
    public const double MinGap = 1e-6;

    /// <param name="before">Position of the item that will sit right before (above) the moved one.</param>
    /// <param name="after">Position of the item that will sit right after (below) the moved one.</param>
    public static double Between(double? before, double? after) => (before, after) switch
    {
        (null, null) => Step,
        (double b, null) => b + Step,
        (null, double a) => a - Step,
        (double b, double a) => b + ((a - b) / 2d),
    };

    public static bool NeedsRebalance(double? before, double? after) =>
        before is double b && after is double a && a - b < MinGap;

    /// <summary>Evenly spaced positions for <paramref name="count"/> items: 1000, 2000, 3000…</summary>
    public static IReadOnlyList<double> Spread(int count) =>
        Enumerable.Range(1, count).Select(i => i * Step).ToArray();
}
