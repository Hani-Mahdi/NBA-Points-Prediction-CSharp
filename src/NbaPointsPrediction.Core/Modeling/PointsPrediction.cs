using Microsoft.ML.Data;

namespace NbaPointsPrediction.Core.Modeling;

public sealed class PointsPrediction
{
    [ColumnName("Score")]
    public float PredictedPoints { get; set; }
}
