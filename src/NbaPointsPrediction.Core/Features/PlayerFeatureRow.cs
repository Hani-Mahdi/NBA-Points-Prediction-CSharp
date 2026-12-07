using NbaPointsPrediction.Core.Data;

namespace NbaPointsPrediction.Core.Features;

public sealed class PlayerFeatureRow
{
    public PlayerFeatureRow(PlayerGameLog game, IReadOnlyDictionary<string, double> engineered)
    {
        Game = game;
        Engineered = engineered;
    }

    public PlayerGameLog Game { get; }

    public IReadOnlyDictionary<string, double> Engineered { get; }

    public double this[string column] => Engineered[column];
}
