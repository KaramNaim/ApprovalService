namespace ApprovalService.Infrastructure.BackgroundJobs;

public class ApprovalExpiryOptions
{
    public const string SectionName = "ApprovalExpiry";

    /// <summary>
    /// How often the expiry job runs (in minutes). Default: 5 minutes.
    /// </summary>
    public int IntervalMinutes { get; set; } = 5;

    /// <summary>
    /// How long a request can remain in Pending/PartiallyApproved before it expires (in hours). Default: 48 hours.
    /// </summary>
    public int TimeoutHours { get; set; } = 48;

    /// <summary>
    /// Maximum number of requests to expire per batch. Default: 100.
    /// </summary>
    public int BatchSize { get; set; } = 100;
}
