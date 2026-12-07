using Microsoft.ML;
using Microsoft.ML.Data;
using Microsoft.ML.Trainers;

namespace NbaPointsPrediction.Core.Modeling;

public sealed class PointsModelTrainer
{
    private readonly MLContext mlContext;

    public PointsModelTrainer(int seed = 0)
    {
        mlContext = new MLContext(seed);
    }

    public TrainingReport TrainAndSave(IReadOnlyList<FeatureRecord> orderedRecords, string modelPath)
    {
        var (trainRecords, testRecords) = FeatureDataset.ChronologicalSplit(orderedRecords);
        if (trainRecords.Count == 0 || testRecords.Count == 0)
        {
            throw new InvalidOperationException("Not enough complete feature rows to train and evaluate.");
        }

        var trainingData = mlContext.Data.LoadFromEnumerable(trainRecords.Select(record => record.ToExample()));
        var testData = mlContext.Data.LoadFromEnumerable(testRecords.Select(record => record.ToExample()));

        var trainer = mlContext.Regression.Trainers.Ols(
            labelColumnName: nameof(PointsExample.Label),
            featureColumnName: nameof(PointsExample.Features));

        var model = trainer.Fit(trainingData);
        var metrics = mlContext.Regression.Evaluate(model.Transform(testData), labelColumnName: nameof(PointsExample.Label));

        SaveModel(model, trainingData.Schema, modelPath);

        return new TrainingReport(
            "OLS (Microsoft.ML.Mkl.Components)",
            trainRecords.Count,
            testRecords.Count,
            metrics.MeanAbsoluteError,
            metrics.RSquared,
            model.Model.Weights.Select(weight => (double)weight).ToList(),
            model.Model.Bias,
            modelPath);
    }

    private void SaveModel(RegressionPredictionTransformer<OlsModelParameters> model, DataViewSchema schema, string modelPath)
    {
        var directory = Path.GetDirectoryName(Path.GetFullPath(modelPath));
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        mlContext.Model.Save(model, schema, modelPath);
    }
}
