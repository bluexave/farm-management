using Sylva.Business.Sessions;
using Xunit;

namespace Sylva.Tests.Sessions;

public sealed class SessionPolicyTests
{
    [Fact]
    public void IdleDeadline_UsesFiveMinuteWindow()
    {
        var now = new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
        var absolute = now.AddHours(1);

        Assert.Equal(now.AddMinutes(5), SessionPolicy.IdleDeadline(now, absolute));
    }

    [Fact]
    public void IdleDeadline_NeverExceedsAbsoluteExpiry()
    {
        var now = new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
        var absolute = now.AddMinutes(2);

        Assert.Equal(absolute, SessionPolicy.IdleDeadline(now, absolute));
    }
}
