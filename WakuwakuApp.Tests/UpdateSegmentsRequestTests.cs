using System.ComponentModel.DataAnnotations;
using WakuwakuApp.Api.Contracts;

namespace WakuwakuApp.Tests;

public class UpdateSegmentsRequestTests
{
    private static readonly DateTimeOffset Ten = new(2026, 11, 6, 10, 0, 0, TimeSpan.Zero);

    private static SegmentInput Session(int id, DateTimeOffset? startedAt, DateTimeOffset? endedAt) =>
        new(id, $"Session {id}", startedAt, endedAt);

    // This covers the Validate method only. [Required] is run by ASP.NET Core, not by this test.
    private static string Errors(params SegmentInput[] segments) =>
        string.Join(" ", new UpdateSegmentsRequest(segments)
            .Validate(new ValidationContext(new object()))
            .Select(result => result.ErrorMessage));

    [Fact]
    public void Sessions_with_no_times_are_accepted() =>
        Assert.Empty(Errors(Session(1, null, null), Session(2, null, null)));

    [Fact]
    public void A_session_that_ends_when_the_next_starts_is_accepted() =>
        Assert.Empty(Errors(Session(1, Ten, Ten.AddHours(1)), Session(2, Ten.AddHours(1), Ten.AddHours(2))));

    [Fact]
    public void Sessions_with_and_without_times_can_be_mixed() =>
        Assert.Empty(Errors(Session(1, Ten, Ten.AddHours(1)), Session(2, null, null), Session(3, Ten.AddHours(2), Ten.AddHours(3))));

    [Fact]
    public void A_session_far_in_the_future_is_rejected()
    {
        var end = new DateTimeOffset(9999, 12, 31, 23, 0, 0, TimeSpan.Zero);
        Assert.Contains("2000 to 2099", Errors(Session(1, end.AddHours(-1), end)));
    }

    [Fact]
    public void An_empty_list_is_rejected() => Assert.Contains("must be sent", Errors());

    [Fact]
    public void A_null_session_is_rejected() => Assert.Contains("must be sent", Errors([null!]));

    [Fact]
    public void A_repeated_session_is_rejected() =>
        Assert.Contains("only once", Errors(Session(1, null, null), Session(1, null, null)));

    [Fact]
    public void Only_a_start_is_accepted() => Assert.Empty(Errors(Session(1, Ten, null)));

    [Fact]
    public void Sessions_with_only_starts_are_accepted() =>
        Assert.Empty(Errors(Session(1, Ten, null), Session(2, Ten.AddHours(1), null), Session(3, null, null)));

    [Fact]
    public void A_session_with_only_a_start_can_come_before_a_timed_one() =>
        Assert.Empty(Errors(Session(1, Ten, null), Session(2, Ten.AddHours(1), Ten.AddHours(2))));

    [Fact]
    public void Only_an_end_is_rejected() => Assert.Contains("needs a start", Errors(Session(1, null, Ten)));

    [Fact]
    public void A_start_far_in_the_future_is_rejected_without_an_end() =>
        Assert.Contains("2000 to 2099", Errors(Session(1, new DateTimeOffset(2100, 1, 1, 0, 0, 0, TimeSpan.Zero), null)));

    [Fact]
    public void A_start_with_seconds_is_rejected_without_an_end() =>
        Assert.Contains("whole minute", Errors(Session(1, Ten.AddSeconds(10), null)));

    [Fact]
    public void Two_sessions_with_the_same_start_are_rejected() =>
        Assert.Contains("overlap", Errors(Session(1, Ten, null), Session(2, Ten, Ten.AddHours(1))));

    [Fact]
    public void A_start_inside_a_timed_session_is_rejected() =>
        Assert.Contains("overlap", Errors(Session(1, Ten, Ten.AddHours(1)), Session(2, Ten.AddMinutes(30), null)));

    [Fact]
    public void An_end_before_the_start_is_rejected() =>
        Assert.Contains("must end after", Errors(Session(1, Ten, Ten.AddMinutes(-1))));

    [Fact]
    public void An_end_equal_to_the_start_is_rejected() => Assert.Contains("must end after", Errors(Session(1, Ten, Ten)));

    [Fact]
    public void Times_with_seconds_are_rejected() =>
        Assert.Contains("whole minute", Errors(Session(1, Ten.AddSeconds(10), Ten.AddMinutes(1))));

    [Fact]
    public void Overlapping_sessions_are_rejected() =>
        Assert.Contains("overlap", Errors(Session(1, Ten, Ten.AddHours(1)), Session(2, Ten.AddMinutes(59), Ten.AddHours(2))));

    [Fact]
    public void An_overlap_is_found_when_sessions_are_out_of_order() =>
        Assert.Contains("overlap", Errors(Session(2, Ten.AddMinutes(30), Ten.AddHours(2)), Session(1, Ten, Ten.AddHours(1))));

    [Fact]
    public void A_session_inside_another_is_rejected() =>
        Assert.Contains("overlap", Errors(Session(1, Ten, Ten.AddHours(3)), Session(2, Ten.AddHours(1), Ten.AddHours(2))));

    [Fact]
    public void An_overlap_between_the_first_and_last_of_three_is_found() =>
        Assert.Contains("overlap", Errors(
            Session(1, Ten, Ten.AddHours(1)),
            Session(2, Ten.AddHours(2), Ten.AddHours(3)),
            Session(3, Ten.AddMinutes(30), Ten.AddMinutes(45))));

    [Fact]
    public void Times_in_different_offsets_are_compared_as_the_same_moment()
    {
        var japan = TimeSpan.FromHours(9);
        var overlap = Errors(
            Session(1, Ten, Ten.AddHours(1)),
            Session(2, new DateTimeOffset(2026, 11, 6, 19, 30, 0, japan), new DateTimeOffset(2026, 11, 6, 20, 30, 0, japan)));

        Assert.Contains("overlap", overlap);
    }
}
