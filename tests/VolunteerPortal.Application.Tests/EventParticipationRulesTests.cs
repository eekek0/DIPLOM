using FluentAssertions;
using VolunteerPortal.Application.Business;

namespace VolunteerPortal.Application.Tests;

public sealed class EventParticipationRulesTests
{
    [Fact]
    public void CanSelfCancel_returns_true_when_more_than_two_hours_before_start()
    {
        var start = new DateTimeOffset(2026, 6, 1, 12, 0, 0, TimeSpan.Zero);
        var now = start.AddHours(-3);
        EventParticipationRules.CanSelfCancel(start, now).Should().BeTrue();
    }

    [Fact]
    public void CanSelfCancel_returns_false_within_two_hours()
    {
        var start = new DateTimeOffset(2026, 6, 1, 12, 0, 0, TimeSpan.Zero);
        var now = start.AddHours(-1);
        EventParticipationRules.CanSelfCancel(start, now).Should().BeFalse();
    }

    [Fact]
    public void CanSelfCancel_returns_true_exactly_at_two_hour_boundary()
    {
        var start = new DateTimeOffset(2026, 6, 1, 12, 0, 0, TimeSpan.Zero);
        var now = start.AddHours(-2);
        EventParticipationRules.CanSelfCancel(start, now).Should().BeTrue();
    }
}
