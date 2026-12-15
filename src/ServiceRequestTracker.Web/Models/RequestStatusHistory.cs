namespace ServiceRequestTracker.Web.Models;

public class RequestStatusHistory
{
    public int HistoryId { get; set; }
    public int RequestId { get; set; }
    public string? OldStatus { get; set; }
    public string NewStatus { get; set; } = string.Empty;
    public string? Note { get; set; }
    public DateTime ChangedAt { get; set; }

    public ServiceRequest? Request { get; set; }
}