using NbaPointsPrediction.Core.Data;

namespace NbaPointsPrediction.Core.Analysis;

public static class PredictionErrorAnalyzer
{
    public static IReadOnlyList<PlayerErrorSummary> MeanAbsolutePercentageErrorByPlayer(CsvTable predictions)
    {
        var name = predictions.IndexOf("player_name");
        var actual = predictions.IndexOf("pts");
        var predicted = predictions.IndexOf("pred_pts");

        return predictions.Rows
            .Select(row => (Player: row[name], Actual: CsvValues.ParseDouble(row[actual]), Predicted: CsvValues.ParseDouble(row[predicted])))
            .Where(row => row.Actual > 0)
            .GroupBy(row => row.Player, StringComparer.Ordinal)
            .Select(group => new PlayerErrorSummary(
                group.Key,
                group.Count(),
                group.Average(row => Math.Abs((row.Predicted - row.Actual) / row.Actual))))
            .ToList();
    }

    public static IReadOnlyList<PlayerErrorSummary> PlayersBelowThreshold(CsvTable predictions, double threshold = 0.2) =>
        MeanAbsolutePercentageErrorByPlayer(predictions)
            .Where(summary => summary.MeanAbsolutePercentageError < threshold)
            .OrderBy(summary => summary.MeanAbsolutePercentageError)
            .ToList();
}
