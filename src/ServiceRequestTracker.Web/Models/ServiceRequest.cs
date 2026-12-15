namespace ServiceRequestTracker.Web.Models;

public class ServiceRequest
{
    public int RequestId { get; set; }
    public string ReferenceCode { get; set; } = string.Empty; // computed by the database
    public string RequesterName { get; set; } = string.Empty;
    public string RequesterEmail { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
    public string Status { get; set; } = "Open";
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public Category? Category { get; set; }
    public List<RequestStatusHistory> History { get; set; } = new();
}