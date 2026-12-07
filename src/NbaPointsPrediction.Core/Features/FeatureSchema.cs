namespace NbaPointsPrediction.Core.Features;

public static class FeatureSchema
{
    public const int FeatureCount = 16;

    public const string Target = "pts";

    public static readonly IReadOnlyList<int> RollingWindows = [3, 5, 10];

    public static readonly IReadOnlyList<string> ModelFeatures =
    [
        "3_roll_avg",
        "5_roll_avg",
        "10_roll_avg",
        "3_roll_min",
        "5_roll_min",
        "3_roll_fga",
        "5_roll_fga",
        "3_roll_fta",
        "5_roll_fta",
        "3_roll_ptsa",
        "3_roll_team_pts_w_player",
        "5_roll_team_pts_w_player",
        "10_roll_team_pts_w_player",
        "3_roll_pts_std",
        "5_roll_pts_std",
        "home"
    ];

    public static readonly IReadOnlyList<string> BaseColumns =
    [
        "player_id", "player_name", "team_id", "game_id", "fga", "fta", "fg_pct", "ft_pct",
        "game_date", "matchup", "min", "opp_id", "home", "pts"
    ];

    public static readonly IReadOnlyList<string> PredictionColumns =
    [
        "player_id", "player_name", "game_date", "matchup", "pts", "pred_pts"
    ];

    public static string PointsAverage(int window) => $"{window}_roll_avg";

    public static string PointsStandardDeviation(int window) => $"{window}_roll_pts_std";

    public static string TeamPointsWithPlayer(int window) => $"{window}_roll_team_pts_w_player";

    public static string OpponentPointsAllowed(int window) => $"{window}_roll_ptsa";

    public static string Rolling(int window, string statistic) => $"{window}_roll_{statistic}";

    public const string TeamPointsWithPlayerColumn = "team_pts_w_player";

    public static IReadOnlyList<string> EngineeredColumns { get; } = BuildEngineeredColumns();

    public static IReadOnlyList<string> AllColumns { get; } = BaseColumns.Concat(EngineeredColumns).ToList();

    private static List<string> BuildEngineeredColumns()
    {
        var columns = new List<string>();
        columns.AddRange(RollingWindows.Select(PointsAverage));
        columns.AddRange(RollingWindows.Select(PointsStandardDeviation));
        columns.Add(TeamPointsWithPlayerColumn);
        columns.AddRange(RollingWindows.Select(TeamPointsWithPlayer));
        columns.AddRange(RollingWindows.Select(OpponentPointsAllowed));
        foreach (var statistic in new[] { "min", "fga", "fg_pct", "fta", "ft_pct" })
        {
            columns.AddRange(RollingWindows.Select(window => Rolling(window, statistic)));
        }

        return columns;
    }
}
