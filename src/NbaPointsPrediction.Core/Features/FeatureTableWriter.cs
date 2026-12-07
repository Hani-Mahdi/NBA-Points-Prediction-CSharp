using NbaPointsPrediction.Core.Data;

namespace NbaPointsPrediction.Core.Features;

public static class FeatureTableWriter
{
    public static CsvTable ToTable(IReadOnlyList<PlayerFeatureRow> rows)
    {
        var records = rows
            .Select(row => BaseValues(row.Game)
                .Concat(FeatureSchema.EngineeredColumns.Select(column => CsvValues.Format(row[column])))
                .ToArray())
            .ToList();

        return new CsvTable(FeatureSchema.AllColumns, records);
    }

    public static void Write(IReadOnlyList<PlayerFeatureRow> rows, string path) => ToTable(rows).Write(path);

    private static IEnumerable<string> BaseValues(PlayerGameLog game) =>
    [
        CsvValues.Format(game.PlayerId),
        game.PlayerName,
        CsvValues.Format(game.TeamId),
        CsvValues.Format(game.GameId),
        CsvValues.Format(game.FieldGoalsAttempted),
        CsvValues.Format(game.FreeThrowsAttempted),
        CsvValues.Format(game.FieldGoalPercentage),
        CsvValues.Format(game.FreeThrowPercentage),
        CsvValues.Format(game.GameDate),
        game.Matchup,
        CsvValues.Format(game.Minutes),
        game.OpponentTeamId is long opponentId ? CsvValues.Format(opponentId) : string.Empty,
        CsvValues.Format(game.IsHome),
        CsvValues.Format(game.Points)
    ];
}
