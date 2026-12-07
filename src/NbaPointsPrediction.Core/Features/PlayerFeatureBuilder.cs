using NbaPointsPrediction.Core.Data;

namespace NbaPointsPrediction.Core.Features;

public static class PlayerFeatureBuilder
{
    public static IReadOnlyList<PlayerFeatureRow> Build(IReadOnlyList<PlayerGameLog> games, IReadOnlyList<TeamGameLog> teamGames)
    {
        var columns = new Dictionary<string, double[]>(StringComparer.Ordinal);
        var playerNames = games.Select(game => game.PlayerName).ToList();

        void AddRollingMeans(IReadOnlyList<double> values, Func<int, string> columnName)
        {
            var shifted = RollingStatistics.ShiftWithinGroups(values, playerNames);
            foreach (var window in FeatureSchema.RollingWindows)
            {
                columns[columnName(window)] = RollingStatistics.Mean(shifted, window);
            }
        }

        var points = games.Select(game => game.Points).ToList();
        AddRollingMeans(points, FeatureSchema.PointsAverage);

        var shiftedPoints = RollingStatistics.ShiftWithinGroups(points, playerNames);
        foreach (var window in FeatureSchema.RollingWindows)
        {
            columns[FeatureSchema.PointsStandardDeviation(window)] = RollingStatistics.SampleStandardDeviation(shiftedPoints, window);
        }

        var teamPointsLookup = teamGames
            .GroupBy(game => (game.GameId, game.TeamId))
            .ToDictionary(group => group.Key, group => group.First().Points);

        var teamPointsWithPlayer = games
            .Select(game => teamPointsLookup.TryGetValue((game.GameId, game.TeamId), out var teamPoints)
                ? teamPoints
                : throw new InvalidDataException($"No team log for game {game.GameId} and team {game.TeamId}."))
            .ToArray();
        columns[FeatureSchema.TeamPointsWithPlayerColumn] = teamPointsWithPlayer;
        AddRollingMeans(teamPointsWithPlayer, FeatureSchema.TeamPointsWithPlayer);

        var pointsAllowed = OpponentDefenseCalculator.RollingPointsAllowed(teamGames);
        foreach (var window in FeatureSchema.RollingWindows)
        {
            columns[FeatureSchema.OpponentPointsAllowed(window)] = games
                .Select(game => game.OpponentTeamId is long opponentId && pointsAllowed.TryGetValue((game.GameId, opponentId), out var byWindow)
                    ? byWindow[window]
                    : double.NaN)
                .ToArray();
        }

        AddRollingMeans(games.Select(game => game.Minutes).ToList(), window => FeatureSchema.Rolling(window, "min"));
        AddRollingMeans(games.Select(game => game.FieldGoalsAttempted).ToList(), window => FeatureSchema.Rolling(window, "fga"));
        AddRollingMeans(games.Select(game => game.FieldGoalPercentage).ToList(), window => FeatureSchema.Rolling(window, "fg_pct"));
        AddRollingMeans(games.Select(game => game.FreeThrowsAttempted).ToList(), window => FeatureSchema.Rolling(window, "fta"));
        AddRollingMeans(games.Select(game => game.FreeThrowPercentage).ToList(), window => FeatureSchema.Rolling(window, "ft_pct"));

        return games
            .Select((game, index) => new PlayerFeatureRow(
                game,
                FeatureSchema.EngineeredColumns.ToDictionary(column => column, column => columns[column][index], StringComparer.Ordinal)))
            .OrderBy(row => row.Game.GameDate)
            .ToList();
    }
}
