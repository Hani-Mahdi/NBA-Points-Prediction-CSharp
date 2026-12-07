using System.Globalization;
using NbaPointsPrediction.Core.Analysis;
using NbaPointsPrediction.Core.Data;
using NbaPointsPrediction.Core.Features;
using NbaPointsPrediction.Core.Modeling;
using NbaPointsPrediction.Ingestion;

namespace NbaPointsPrediction.Cli;

public sealed class PipelineCommands
{
    private readonly CommandLineOptions options;
    private readonly SeasonFiles files;
    private readonly TextWriter output;

    public PipelineCommands(CommandLineOptions options, TextWriter output)
    {
        this.options = options;
        this.output = output;
        files = new SeasonFiles(options.DataDirectory, options.ModelsDirectory);
    }

    public async Task<int> RunAsync()
    {
        switch (options.Command)
        {
            case "ingest":
                await IngestAsync();
                return 0;
            case "features":
                BuildFeatures();
                return 0;
            case "train":
                Train();
                return 0;
            case "predict":
                Predict();
                return 0;
            case "analyze":
                Analyze();
                return 0;
            case "pipeline":
                if (!options.SkipIngest)
                {
                    await RunStepAsync("ingest", IngestAsync);
                }

                await RunStepAsync("features", () => { BuildFeatures(); return Task.CompletedTask; });
                await RunStepAsync("train", () => { Train(); return Task.CompletedTask; });
                output.WriteLine();
                output.WriteLine("Pipeline finished.");
                return 0;
            default:
                WriteUsage();
                return options.Command == "help" ? 0 : 2;
        }
    }

    private async Task RunStepAsync(string name, Func<Task> step)
    {
        output.WriteLine();
        output.WriteLine($"Running {name}...");
        await step();
    }

    private Task IngestAsync()
    {
        output.WriteLine($"Ingesting seasons {string.Join(", ", options.TrainingSeasons)} into {files.RawDirectory}");
        return SeasonIngestor.RunAsync(files.RawDirectory, options.TrainingSeasons);
    }

    private void BuildFeatures()
    {
        foreach (var season in options.TrainingSeasons)
        {
            var players = GameLogReader.ReadPlayerLogs(files.PlayerLogs(season));
            var teams = GameLogReader.ReadTeamLogs(files.TeamLogs(season));
            var rows = PlayerFeatureBuilder.Build(players, teams);
            FeatureTableWriter.Write(rows, files.PlayerFeatures(season));
            output.WriteLine($"{season}: {rows.Count} player-game rows -> {files.PlayerFeatures(season)}");
        }
    }

    private void Train()
    {
        var records = FeatureDataset.LoadTrainingSet(options.TrainingSeasons.Select(files.PlayerFeatures));
        var report = new PointsModelTrainer().TrainAndSave(records, files.Model);

        output.WriteLine($"Trainer: {report.TrainerName}");
        output.WriteLine($"Rows: {report.TrainingRows} train / {report.TestRows} test (chronological 80/20)");
        output.WriteLine(string.Create(CultureInfo.InvariantCulture, $"MAE: {report.MeanAbsoluteError:F4}"));
        output.WriteLine(string.Create(CultureInfo.InvariantCulture, $"R^2: {report.RSquared:F4}"));
        output.WriteLine(string.Create(CultureInfo.InvariantCulture, $"Intercept: {report.Bias:F4}"));
        for (var index = 0; index < FeatureSchema.ModelFeatures.Count; index++)
        {
            output.WriteLine(string.Create(CultureInfo.InvariantCulture, $"  {FeatureSchema.ModelFeatures[index],-26} {report.Weights[index],10:F4}"));
        }

        output.WriteLine($"Model saved to: {report.ModelPath}");
    }

    private void Predict()
    {
        var featureTable = CsvTable.Read(files.PlayerFeatures(options.PredictionSeason));
        var predictions = PointsPredictor.Load(files.Model).PredictTable(featureTable);
        predictions.Write(files.Predictions);
        output.WriteLine($"{predictions.Rows.Count} predictions saved to: {files.Predictions}");
    }

    private void Analyze()
    {
        var predictions = CsvTable.Read(files.Predictions);
        var players = PredictionErrorAnalyzer.PlayersBelowThreshold(predictions, options.ErrorThreshold);
        output.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{players.Count} players with mean absolute percentage error below {options.ErrorThreshold:P0}:"));
        foreach (var player in players)
        {
            output.WriteLine(string.Create(CultureInfo.InvariantCulture, $"  {player.PlayerName,-28} {player.MeanAbsolutePercentageError,8:P1}  ({player.Games} games)"));
        }
    }

    private void WriteUsage()
    {
        output.WriteLine("Usage: nba-points <command> [options]");
        output.WriteLine();
        output.WriteLine("Commands:");
        output.WriteLine("  ingest     Download and clean league game logs from stats.nba.com");
        output.WriteLine("  features   Build rolling player features from cleaned game logs");
        output.WriteLine("  train      Train the ML.NET OLS regression model and report MAE");
        output.WriteLine("  predict    Predict points for a season and write predictions_v1.csv");
        output.WriteLine("  analyze    List players whose mean absolute percentage error is under the threshold");
        output.WriteLine("  pipeline   Run ingest, features and train in order");
        output.WriteLine();
        output.WriteLine("Options:");
        output.WriteLine("  --data-dir <path>     Data root (default: data)");
        output.WriteLine("  --models-dir <path>   Model output directory (default: models)");
        output.WriteLine("  --seasons <range>     Season end years, e.g. 2018-2023 (default: 2018-2023)");
        output.WriteLine("  --season <year>       Season end year to predict (default: 2025)");
        output.WriteLine("  --threshold <value>   Analysis error threshold (default: 0.2)");
        output.WriteLine("  --skip-ingest         Run pipeline from existing raw CSV files");
    }
}
