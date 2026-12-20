using TruffleBites.Core.Domain;

namespace TruffleBites.Core.Tests.Domain;

public class RatingScaleTests
{
    [Theory]
    [InlineData(4.1, 4.0)]
    [InlineData(4.2, 4.0)]
    [InlineData(4.3, 4.5)]
    [InlineData(4.4, 4.5)]
    [InlineData(4.6, 4.5)]
    [InlineData(4.7, 4.5)]
    [InlineData(4.8, 5.0)]
    [InlineData(4.9, 5.0)]
    [InlineData(0.25, 0.5)]   // a tie goes up
    [InlineData(0.75, 1.0)]
    [InlineData(0.1, 0.5)]    // never below TMDB's minimum
    [InlineData(0.2, 0.5)]
    [InlineData(9.9, 10.0)]
    [InlineData(10.0, 10.0)]
    public void Rounds_to_the_nearest_half_point_that_TMDB_accepts(double precise, double expected) =>
        Assert.Equal(expected, RatingScale.ToTmdb(precise));

    [Theory]
    [InlineData(0.5, true)]
    [InlineData(4.5, true)]
    [InlineData(10.0, true)]
    [InlineData(4.6, false)]
    [InlineData(0.0, false)]
    [InlineData(10.5, false)]
    public void Only_half_points_between_a_half_and_ten_are_accepted_by_TMDB(double rating, bool expected) =>
        Assert.Equal(expected, RatingScale.IsValid(rating));

    [Theory]
    [InlineData(4.6, true)]
    [InlineData(0.1, true)]
    [InlineData(10.0, true)]
    [InlineData(4.65, false)]
    [InlineData(0.0, false)]
    [InlineData(10.1, false)]
    public void Precise_ratings_are_tenths_between_point_one_and_ten(double rating, bool expected) =>
        Assert.Equal(expected, RatingScale.IsValidPrecise(rating));

    [Theory]
    [InlineData(4.6000000001, 4.6)]
    [InlineData(4.64, 4.6)]
    [InlineData(4.66, 4.7)]
    public void Rounding_to_a_tenth_removes_floating_point_noise(double raw, double expected) =>
        Assert.Equal(expected, RatingScale.RoundToPrecise(raw));

    [Fact]
    public void The_dropdown_values_run_from_half_a_point_to_ten_in_half_points()
    {
        Assert.Equal(20, RatingScale.Values.Count);
        Assert.Equal(0.5, RatingScale.Values[0]);
        Assert.Equal(10.0, RatingScale.Values[^1]);
        Assert.All(RatingScale.Values, v => Assert.True(RatingScale.IsValid(v)));
    }
}