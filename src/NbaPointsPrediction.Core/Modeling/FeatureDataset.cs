using NbaPointsPrediction.Core.Data;
using NbaPointsPrediction.Core.Features;

namespace NbaPointsPrediction.Core.Modeling;

public static class FeatureDataset
{
    public static IReadOnlyList<FeatureRecord> FromTable(CsvTable table)
    {
        var featureIndexes = FeatureSchema.ModelFeatures.Select(table.IndexOf).ToArray();
        var targetIndex = table.IndexOf(FeatureSchema.Target);
        var dateIndex = table.IndexOf("game_date");

        return table.Rows
            .Select((row, rowIndex) => new FeatureRecord(
                rowIndex,
                CsvValues.ParseDate(row[dateIndex]),
                featureIndexes.Select(index => CsvValues.ParseDouble(row[index])).ToArray(),
                CsvValues.ParseDouble(row[targetIndex])))
            .ToList();
    }

    public static IReadOnlyList<FeatureRecord> LoadTrainingSet(IEnumerable<string> featureFiles) =>
        featureFiles
            .SelectMany(path => FromTable(CsvTable.Read(path)))
            .OrderBy(record => record.GameDate)
            .Where(record => record.IsTrainable)
            .ToList();

    public static (IReadOnlyList<FeatureRecord> Train, IReadOnlyList<FeatureRecord> Test) ChronologicalSplit(
        IReadOnlyList<FeatureRecord> orderedRecords,
        double trainFraction = 0.8)
    {
        var splitIndex = (int)(orderedRecords.Count * trainFraction);
        return (orderedRecords.Take(splitIndex).ToList(), orderedRecords.Skip(splitIndex).ToList());
    }
}
