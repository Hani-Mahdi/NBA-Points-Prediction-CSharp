namespace NbaPointsPrediction.Core.Features;

public static class RollingStatistics
{
    public static double[] ShiftWithinGroups<TKey>(IReadOnlyList<double> values, IReadOnlyList<TKey> groupKeys)
        where TKey : notnull
    {
        if (values.Count != groupKeys.Count)
        {
            throw new ArgumentException("Values and group keys must have the same length.");
        }

        var shifted = new double[values.Count];
        var previousByGroup = new Dictionary<TKey, double>();
        for (var index = 0; index < values.Count; index++)
        {
            shifted[index] = previousByGroup.TryGetValue(groupKeys[index], out var previous) ? previous : double.NaN;
            previousByGroup[groupKeys[index]] = values[index];
        }

        return shifted;
    }

    public static double[] Mean(IReadOnlyList<double> values, int window) =>
        Apply(values, window, WindowMean);

    public static double[] SampleStandardDeviation(IReadOnlyList<double> values, int window) =>
        Apply(values, window, WindowSampleStandardDeviation);

    private static double[] Apply(IReadOnlyList<double> values, int window, Func<IReadOnlyList<double>, int, int, double> statistic)
    {
        if (window < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(window));
        }

        var result = new double[values.Count];
        for (var end = 0; end < values.Count; end++)
        {
            var start = end - window + 1;
            result[end] = start < 0 || ContainsMissing(values, start, end)
                ? double.NaN
                : statistic(values, start, end);
        }

        return result;
    }

    private static bool ContainsMissing(IReadOnlyList<double> values, int start, int end)
    {
        for (var index = start; index <= end; index++)
        {
            if (double.IsNaN(values[index]))
            {
                return true;
            }
        }

        return false;
    }

    private static double WindowMean(IReadOnlyList<double> values, int start, int end)
    {
        var sum = 0.0;
        for (var index = start; index <= end; index++)
        {
            sum += values[index];
        }

        return sum / (end - start + 1);
    }

    private static double WindowSampleStandardDeviation(IReadOnlyList<double> values, int start, int end)
    {
        var count = end - start + 1;
        if (count < 2)
        {
            return double.NaN;
        }

        var mean = WindowMean(values, start, end);
        var squaredDeviations = 0.0;
        for (var index = start; index <= end; index++)
        {
            var deviation = values[index] - mean;
            squaredDeviations += deviation * deviation;
        }

        return Math.Sqrt(squaredDeviations / (count - 1));
    }
}
