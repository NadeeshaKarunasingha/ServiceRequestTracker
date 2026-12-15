namespace ServiceRequestTracker.Web.ViewModels;

// Values come from the query string, e.g. /Requests?status=Open&page=2
public class RequestQuery
{
    public string? Search { get; set; }
    public string? Status { get; set; }
    public int? CategoryId { get; set; }
    public string? Priority { get; set; }
    public string Sort { get; set; } = "newest";   // newest | oldest | priority
    public int Page { get; set; } = 1;
}