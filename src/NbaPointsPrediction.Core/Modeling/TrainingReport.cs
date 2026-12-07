namespace NbaPointsPrediction.Core.Modeling;

public sealed record TrainingReport(
    string TrainerName,
    int TrainingRows,
    int TestRows,
    double MeanAbsoluteError,
    double RSquared,
    IReadOnlyList<double> Weights,
    double Bias,
    string ModelPath);
