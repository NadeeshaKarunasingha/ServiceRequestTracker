namespace ServiceRequestTracker.Web.ViewModels;

public class HistoryItem
{
    public string? OldStatus { get; set; }
    public string NewStatus { get; set; } = string.Empty;
    public string? Note { get; set; }
    public DateTime ChangedAt { get; set; }
}

public class RequestDetailsViewModel
{
    public int RequestId { get; set; }
    public string ReferenceCode { get; set; } = string.Empty;
    public string RequesterName { get; set; } = string.Empty;
    public string RequesterEmail { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public List<HistoryItem> History { get; set; } = new();

    // Only the statuses this request is allowed to move to right now
    public List<string> AllowedNextStatuses { get; set; } = new();

    // Used to keep what the user typed when the form shows an error
    public string? PendingStatus { get; set; }
    public string? PendingNote { get; set; }
}