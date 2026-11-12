namespace TSQR.Support.Domain;

public enum AppStatus
{
    Active = 1,
    ComingSoon = 2,
    Retired = 3,
}

public enum ServiceState
{
    Up = 1,
    Degraded = 2,
    Down = 3,
}

public enum IncidentStatus
{
    Investigating = 1,
    Ongoing = 2,
    Resolved = 3,
}

public enum TicketCategory
{
    BugReport = 1,
    FeatureRequest = 2,
    AccessIssue = 3,
    GeneralInquiry = 4,
}

public enum TicketStatus
{
    Open = 1,
    InProgress = 2,
    Resolved = 3,
    Closed = 4,
}

public enum TicketPriority
{
    Low = 1,
    Normal = 2,
    High = 3,
    Urgent = 4,
}

public static class Enums
{
    public static string ToLabel(this AppStatus s) => s switch
    {
        AppStatus.Active => "Active",
        AppStatus.ComingSoon => "Coming Soon",
        AppStatus.Retired => "Retired",
        _ => s.ToString(),
    };

    public static string ToLabel(this ServiceState s) => s switch
    {
        ServiceState.Up => "Up",
        ServiceState.Degraded => "Degraded",
        ServiceState.Down => "Down",
        _ => s.ToString(),
    };

    public static string ToLabel(this IncidentStatus s) => s switch
    {
        IncidentStatus.Investigating => "Investigating",
        IncidentStatus.Ongoing => "Ongoing",
        IncidentStatus.Resolved => "Resolved",
        _ => s.ToString(),
    };

    public static string ToLabel(this TicketCategory c) => c switch
    {
        TicketCategory.BugReport => "Bug Report",
        TicketCategory.FeatureRequest => "Feature Request",
        TicketCategory.AccessIssue => "Access Issue",
        TicketCategory.GeneralInquiry => "General Inquiry",
        _ => c.ToString(),
    };

    public static string ToLabel(this TicketStatus s) => s switch
    {
        TicketStatus.Open => "Open",
        TicketStatus.InProgress => "In Progress",
        TicketStatus.Resolved => "Resolved",
        TicketStatus.Closed => "Closed",
        _ => s.ToString(),
    };

    public static string ToLabel(this TicketPriority p) => p switch
    {
        TicketPriority.Low => "Low",
        TicketPriority.Normal => "Normal",
        TicketPriority.High => "High",
        TicketPriority.Urgent => "Urgent",
        _ => p.ToString(),
    };
}