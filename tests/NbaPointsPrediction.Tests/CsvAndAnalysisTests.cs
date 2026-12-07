using NbaPointsPrediction.Core.Analysis;
using NbaPointsPrediction.Core.Data;
using NbaPointsPrediction.Core.Modeling;

namespace NbaPointsPrediction.Tests;

public class CsvAndAnalysisTests
{
    [Fact]
    public void CsvTableRoundTripsQuotedValues()
    {
        var table = new CsvTable(["name", "value"], [["Smith, Jr. \"JJ\"", "1.5"]]);
        using var writer = new StringWriter();
        table.Write(writer);

        var parsed = CsvTable.Parse(new StringReader(writer.ToString()));

        Assert.Equal("Smith, Jr. \"JJ\"", parsed.Rows[0][parsed.IndexOf("name")]);
        Assert.Equal("1.5", parsed.Rows[0][parsed.IndexOf("value")]);
    }

    [Fact]
    public void ChronologicalSplitKeepsTheEarliestEightyPercentForTraining()
    {
        var records = Enumerable.Range(0, 10)
            .Select(index => new FeatureRecord(index, new DateOnly(2023, 1, 1).AddDays(index), new double[16], index))
            .ToList();

        var (train, test) = FeatureDataset.ChronologicalSplit(records);

        Assert.Equal(8, train.Count);
        Assert.Equal(2, test.Count);
        Assert.True(train.Max(record => record.GameDate) < test.Min(record => record.GameDate));
    }

    [Fact]
    public void AnalyzerAveragesAbsolutePercentageErrorPerPlayerAndSkipsScorelessGames()
    {
        var predictions = new CsvTable(
            ["player_id", "player_name", "game_date", "matchup", "pts", "pred_pts"],
            [
                ["1", "Steady", "2025-01-01", "A vs. B", "20", "22"],
                ["1", "Steady", "2025-01-02", "A @ B", "20", "18"],
                ["2", "Volatile", "2025-01-01", "B @ A", "10", "20"],
                ["2", "Volatile", "2025-01-02", "B vs. A", "0", "5"]
            ]);

        var summaries = PredictionErrorAnalyzer.MeanAbsolutePercentageErrorByPlayer(predictions);
        var below = PredictionErrorAnalyzer.PlayersBelowThreshold(predictions, 0.2);

        Assert.Equal(0.1, summaries.Single(summary => summary.PlayerName == "Steady").MeanAbsolutePercentageError, 10);
        Assert.Equal(1.0, summaries.Single(summary => summary.PlayerName == "Volatile").MeanAbsolutePercentageError, 10);
        Assert.Equal("Steady", Assert.Single(below).PlayerName);
    }
}
