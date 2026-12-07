using NbaPointsPrediction.Core.Data;
using NbaPointsPrediction.Core.Features;

namespace NbaPointsPrediction.Tests;

public class PlayerFeatureBuilderTests
{
    private const long TeamId = 1;
    private const long OpponentId = 2;

    [Fact]
    public void RollingPointsAverageUsesOnlyEarlierGames()
    {
        var points = new double[] { 10, 20, 30, 40, 50 };
        var rows = PlayerFeatureBuilder.Build(PlayerGames(points), TeamGames(points.Length));

        Assert.True(double.IsNaN(rows[2]["3_roll_avg"]));
        Assert.Equal(20, rows[3]["3_roll_avg"], 10);
        Assert.Equal(30, rows[4]["3_roll_avg"], 10);
    }

    [Fact]
    public void ChangingTheCurrentGameDoesNotChangeItsOwnFeatures()
    {
        var original = new double[] { 12, 18, 25, 9, 31, 22 };
        var altered = (double[])original.Clone();
        altered[^1] = 80;

        var baseline = PlayerFeatureBuilder.Build(PlayerGames(original), TeamGames(original.Length));
        var changed = PlayerFeatureBuilder.Build(PlayerGames(altered), TeamGames(altered.Length));

        foreach (var column in FeatureSchema.EngineeredColumns.Where(column => column != FeatureSchema.TeamPointsWithPlayerColumn))
        {
            var expected = baseline[^1][column];
            var actual = changed[^1][column];
            Assert.True(double.IsNaN(expected) && double.IsNaN(actual) || expected == actual, column);
        }
    }

    [Fact]
    public void OpponentPointsAllowedRollsOverPriorRowsInGameAndTeamOrderLikeTheOriginalPipeline()
    {
        var teamGames = new List<TeamGameLog>();
        for (var game = 0; game < 4; game++)
        {
            teamGames.Add(new TeamGameLog(100 + game, TeamId, 100 + game));
            teamGames.Add(new TeamGameLog(100 + game, OpponentId, 90 + game));
        }

        var pointsAllowed = OpponentDefenseCalculator.RollingPointsAllowed(teamGames);

        Assert.True(double.IsNaN(pointsAllowed[(101, TeamId)][3]));
        Assert.Equal((100.0 + 91.0 + 101.0) / 3.0, pointsAllowed[(102, OpponentId)][3], 10);
        Assert.Equal((101.0 + 92.0 + 102.0) / 3.0, pointsAllowed[(103, OpponentId)][3], 10);
    }

    [Fact]
    public void ModelUsesTheSixteenFeaturesFromTheOriginalPipeline()
    {
        Assert.Equal(FeatureSchema.FeatureCount, FeatureSchema.ModelFeatures.Count);
        Assert.Equal(FeatureSchema.ModelFeatures.Count, FeatureSchema.ModelFeatures.Distinct().Count());
        Assert.All(FeatureSchema.ModelFeatures.Where(feature => feature != "home"), feature => Assert.Contains(feature, FeatureSchema.EngineeredColumns));
    }

    private static List<PlayerGameLog> PlayerGames(IReadOnlyList<double> points) =>
        points.Select((value, index) => new PlayerGameLog(
                7, "Test Player", TeamId, 100 + index, 10 + index, 4, 0.5, 0.8,
                new DateOnly(2023, 1, 1).AddDays(index), "AAA vs. BBB", 30 + index, OpponentId, index % 2 == 0, value))
            .ToList();

    private static List<TeamGameLog> TeamGames(int count) =>
        Enumerable.Range(0, count)
            .SelectMany(index => new[]
            {
                new TeamGameLog(100 + index, TeamId, 110 + index),
                new TeamGameLog(100 + index, OpponentId, 105 - index)
            })
            .ToList();
}
