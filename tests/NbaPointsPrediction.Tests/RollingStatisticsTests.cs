using NbaPointsPrediction.Core.Features;

namespace NbaPointsPrediction.Tests;

public class RollingStatisticsTests
{
    [Fact]
    public void MeanAveragesTheTrailingWindowAndLeavesIncompleteWindowsMissing()
    {
        var result = RollingStatistics.Mean([10, 20, 30, 40], 3);

        Assert.True(double.IsNaN(result[0]));
        Assert.True(double.IsNaN(result[1]));
        Assert.Equal(20, result[2], 10);
        Assert.Equal(30, result[3], 10);
    }

    [Fact]
    public void MeanIsMissingWhenAnyValueInTheWindowIsMissing()
    {
        var result = RollingStatistics.Mean([1, double.NaN, 3, 4, 5], 2);

        Assert.True(double.IsNaN(result[1]));
        Assert.True(double.IsNaN(result[2]));
        Assert.Equal(3.5, result[3], 10);
        Assert.Equal(4.5, result[4], 10);
    }

    [Fact]
    public void StandardDeviationUsesSampleDenominator()
    {
        var result = RollingStatistics.SampleStandardDeviation([2, 4, 4, 4, 5, 5, 7, 9], 8);

        Assert.Equal(2.138089935299395, result[7], 10);
    }

    [Fact]
    public void ShiftWithinGroupsUsesOnlyThePreviousValueOfTheSameGroup()
    {
        var shifted = RollingStatistics.ShiftWithinGroups([5, 7, 100, 9], ["a", "a", "b", "a"]);

        Assert.True(double.IsNaN(shifted[0]));
        Assert.Equal(5, shifted[1]);
        Assert.True(double.IsNaN(shifted[2]));
        Assert.Equal(7, shifted[3]);
    }
}
