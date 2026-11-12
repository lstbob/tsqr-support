using TSQR.Support.Application.Queries;
using TSQR.Support.Domain;

namespace TSQR.Support.Tests;

public class FormattingTests
{
    [Theory]
    [InlineData(0, "0m")]
    [InlineData(30, "30m")]
    [InlineData(60, "1h")]
    [InlineData(90, "1h 30m")]
    [InlineData(125, "2h 05m")]
    public void FormatDuration_FormatsMinutesAndHours(int minutes, string expected)
    {
        Assert.Equal(expected, Formatters.FormatDuration(minutes));
    }

    [Theory]
    [InlineData(AppStatus.ComingSoon, "Coming Soon")]
    [InlineData(ServiceState.Degraded, "Degraded")]
    [InlineData(IncidentStatus.Investigating, "Investigating")]
    [InlineData(TicketCategory.FeatureRequest, "Feature Request")]
    [InlineData(TicketStatus.InProgress, "In Progress")]
    [InlineData(TicketStatus.Closed, "Closed")]
    [InlineData(TicketPriority.Urgent, "Urgent")]
    public void ToLabel_FormatsKnownValues(Enum value, string expected)
    {
        var actual = value switch
        {
            AppStatus app => app.ToLabel(),
            ServiceState service => service.ToLabel(),
            IncidentStatus incident => incident.ToLabel(),
            TicketCategory category => category.ToLabel(),
            TicketStatus ticket => ticket.ToLabel(),
            TicketPriority priority => priority.ToLabel(),
            _ => throw new ArgumentOutOfRangeException(nameof(value)),
        };

        Assert.Equal(expected, actual);
    }
}
