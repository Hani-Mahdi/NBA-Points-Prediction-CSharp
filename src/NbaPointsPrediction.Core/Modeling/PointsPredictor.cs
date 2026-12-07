using Microsoft.ML;
using NbaPointsPrediction.Core.Data;
using NbaPointsPrediction.Core.Features;

namespace NbaPointsPrediction.Core.Modeling;

public sealed class PointsPredictor
{
    private readonly MLContext mlContext = new(0);
    private readonly ITransformer model;

    private PointsPredictor(ITransformer model)
    {
        this.model = model;
    }

    public static PointsPredictor Load(string modelPath)
    {
        var predictor = new PointsPredictor(new MLContext(0).Model.Load(modelPath, out _));
        return predictor;
    }

    public IReadOnlyList<float> Predict(IReadOnlyList<FeatureRecord> records)
    {
        var data = mlContext.Data.LoadFromEnumerable(records.Select(record => record.ToExample()));
        return mlContext.Data
            .CreateEnumerable<PointsPrediction>(model.Transform(data), reuseRowObject: false)
            .Select(prediction => prediction.PredictedPoints)
            .ToList();
    }

    public CsvTable PredictTable(CsvTable featureTable)
    {
        var records = FeatureDataset.FromTable(featureTable);
        var predictable = records.Where(record => record.HasCompleteFeatures).ToList();
        var predictions = Predict(predictable);

        var predictedByRow = new Dictionary<int, double>();
        for (var index = 0; index < predictable.Count; index++)
        {
            predictedByRow[predictable[index].SourceRow] = predictions[index];
        }

        var outputIndexes = FeatureSchema.PredictionColumns
            .Where(column => column != "pred_pts")
            .Select(featureTable.IndexOf)
            .ToArray();

        var rows = new List<string[]>();
        for (var rowIndex = 0; rowIndex < featureTable.Rows.Count; rowIndex++)
        {
            if (!predictedByRow.TryGetValue(rowIndex, out var predicted))
            {
                continue;
            }

            var source = featureTable.Rows[rowIndex];
            var values = outputIndexes.Select(index => source[index]).Append(CsvValues.Format(predicted)).ToArray();
            if (values.Any(value => value.Length == 0))
            {
                continue;
            }

            rows.Add(values);
        }

        return new CsvTable(FeatureSchema.PredictionColumns, rows);
    }
}
