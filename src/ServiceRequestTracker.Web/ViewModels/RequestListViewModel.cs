using ServiceRequestTracker.Web.Models;

namespace ServiceRequestTracker.Web.ViewModels;

public class RequestListItem
{
    public int RequestId { get; set; }
    public string ReferenceCode { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string RequesterName { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class RequestListViewModel
{
    public RequestQuery Query { get; set; } = new();
    public List<RequestListItem> Items { get; set; } = new();
    public List<Category> Categories { get; set; } = new();
    public Dictionary<string, int> StatusCounts { get; set; } = new();

    public int TotalCount { get; set; }
    public int PageSize { get; set; } = 10;
    public int CurrentPage { get; set; } = 1;
    public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
}