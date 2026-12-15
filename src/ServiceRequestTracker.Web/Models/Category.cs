namespace ServiceRequestTracker.Web.Models;

public class Category
{
    public int CategoryId { get; set; }
    public string Name { get; set; } = string.Empty;

    public List<ServiceRequest> ServiceRequests { get; set; } = new();
}