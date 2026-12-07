namespace NbaPointsPrediction.Core.Modeling;

public sealed record FeatureRecord(
    int SourceRow,
    DateOnly GameDate,
    IReadOnlyList<double> Features,
    double Points)
{
    public bool HasCompleteFeatures => Features.All(value => !double.IsNaN(value));

    public bool IsTrainable => HasCompleteFeatures && !double.IsNaN(Points);

    public PointsExample ToExample() => new()
    {
        Features = Features.Select(value => (float)value).ToArray(),
        Label = (float)Points
    };
}
