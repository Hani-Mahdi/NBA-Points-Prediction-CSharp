using Microsoft.ML.Data;
using NbaPointsPrediction.Core.Features;

namespace NbaPointsPrediction.Core.Modeling;

public sealed class PointsExample
{
    [VectorType(FeatureSchema.FeatureCount)]
    public float[] Features { get; set; } = new float[FeatureSchema.FeatureCount];

    public float Label { get; set; }
}
