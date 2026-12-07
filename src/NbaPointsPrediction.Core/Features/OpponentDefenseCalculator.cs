using NbaPointsPrediction.Core.Data;

namespace NbaPointsPrediction.Core.Features;

public static class OpponentDefenseCalculator
{
    public static IReadOnlyDictionary<(long GameId, long TeamId), IReadOnlyDictionary<int, double>> RollingPointsAllowed(
        IReadOnlyList<TeamGameLog> teamGames)
    {
        var ordered = teamGames
            .OrderBy(game => game.GameId)
            .ThenBy(game => game.TeamId)
            .ToList();

        var totalPointsByGame = ordered
            .GroupBy(game => game.GameId)
            .ToDictionary(group => group.Key, group => group.Sum(game => game.Points));

        var pointsAllowed = ordered
            .Select(game => totalPointsByGame[game.GameId] - game.Points)
            .ToList();

        var shifted = RollingStatistics.ShiftWithinGroups(pointsAllowed, ordered.Select(game => game.TeamId).ToList());
        var rollingByWindow = FeatureSchema.RollingWindows
            .ToDictionary(window => window, window => RollingStatistics.Mean(shifted, window));

        var result = new Dictionary<(long GameId, long TeamId), IReadOnlyDictionary<int, double>>();
        for (var index = 0; index < ordered.Count; index++)
        {
            var position = index;
            result[(ordered[index].GameId, ordered[index].TeamId)] = FeatureSchema.RollingWindows
                .ToDictionary(window => window, window => rollingByWindow[window][position]);
        }

        return result;
    }
}
