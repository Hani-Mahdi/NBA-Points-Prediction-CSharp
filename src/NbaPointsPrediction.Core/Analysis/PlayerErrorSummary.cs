namespace NbaPointsPrediction.Core.Analysis;

public sealed record PlayerErrorSummary(string PlayerName, int Games, double MeanAbsolutePercentageError);
