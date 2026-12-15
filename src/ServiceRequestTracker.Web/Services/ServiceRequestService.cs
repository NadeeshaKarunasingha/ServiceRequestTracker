using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using ServiceRequestTracker.Web.Data;
using ServiceRequestTracker.Web.Models;
using ServiceRequestTracker.Web.ViewModels;

namespace ServiceRequestTracker.Web.Services;

public class ServiceRequestService : IServiceRequestService
{
    private const string DuplicateMessage =
        "An open request with this title already exists for this email address.";

    private readonly AppDbContext _db;

    public ServiceRequestService(AppDbContext db) => _db = db;

    public Task<List<Category>> GetCategoriesAsync() =>
        _db.Categories.OrderBy(c => c.Name).ToListAsync();

    public async Task<CreateResult> CreateAsync(CreateRequestViewModel model)
    {
        var name = model.RequesterName.Trim();
        var email = model.RequesterEmail.Trim();
        var title = model.Title.Trim();
        var description = model.Description.Trim();

        // Re-check after trimming, so "   ab   " is not accepted as a 5+ character title
        if (title.Length < 5)
            return new CreateResult(null, nameof(model.Title), "Title must be at least 5 characters.");

        if (!await _db.Categories.AnyAsync(c => c.CategoryId == model.CategoryId))
            return new CreateResult(null, nameof(model.CategoryId), "Please select a valid category.");

        // Duplicate guardrail: same email + title while the other ticket is still Open or In Progress
        var isDuplicate = await _db.ServiceRequests.AnyAsync(r =>
            r.RequesterEmail == email &&
            r.Title == title &&
            (r.Status == "Open" || r.Status == "In Progress"));

        if (isDuplicate)
            return new CreateResult(null, nameof(model.Title), DuplicateMessage);

        var request = new ServiceRequest
        {
            RequesterName = name,
            RequesterEmail = email,
            CategoryId = model.CategoryId!.Value,
            Title = title,
            Description = description,
            Priority = model.Priority,
            Status = "Open",
            // First audit-trail entry, saved in the same transaction as the request
            History =
            {
                new RequestStatusHistory { OldStatus = null, NewStatus = "Open", Note = "Request created" }
            }
        };

        _db.ServiceRequests.Add(request);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            // Two identical requests submitted at the same moment: the database unique index stops the second one
            return new CreateResult(null, nameof(model.Title), DuplicateMessage);
        }

        return new CreateResult(request, null, null);
    }

        public async Task<RequestListViewModel> GetListAsync(RequestQuery query)
    {
        const int pageSize = 10;

        // Ignore unknown sort values
        query.Sort = query.Sort is "oldest" or "priority" ? query.Sort : "newest";

        var q = _db.ServiceRequests.AsNoTracking().AsQueryable();

        // Each filter is optional and they combine with AND
        if (!string.IsNullOrWhiteSpace(query.Status))
            q = q.Where(r => r.Status == query.Status);

        if (query.CategoryId.HasValue)
            q = q.Where(r => r.CategoryId == query.CategoryId.Value);

        if (!string.IsNullOrWhiteSpace(query.Priority))
            q = q.Where(r => r.Priority == query.Priority);

        var search = query.Search?.Trim();
        if (!string.IsNullOrEmpty(search))
        {
            q = q.Where(r => r.Title.Contains(search)
                          || r.ReferenceCode.Contains(search)
                          || r.RequesterName.Contains(search));
        }

        // Sorting: priority is ranked High > Medium > Low (not alphabetically)
        q = query.Sort switch
        {
            "oldest" => q.OrderBy(r => r.CreatedAt).ThenBy(r => r.RequestId),
            "priority" => q.OrderByDescending(r => r.Priority == "High" ? 3 : r.Priority == "Medium" ? 2 : 1)
                           .ThenByDescending(r => r.CreatedAt),
            _ => q.OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.RequestId)
        };

        // Pagination is done in the database (Skip/Take), not in memory
        var total = await q.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        var page = Math.Clamp(query.Page, 1, totalPages);

        var items = await q
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new RequestListItem
            {
                RequestId = r.RequestId,
                ReferenceCode = r.ReferenceCode,
                Title = r.Title,
                CategoryName = r.Category!.Name,
                RequesterName = r.RequesterName,
                Priority = r.Priority,
                Status = r.Status,
                CreatedAt = r.CreatedAt
            })
            .ToListAsync();

        // Summary bar: live counts for all requests, not affected by the filters
        var counts = await _db.ServiceRequests
            .GroupBy(r => r.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Status, x => x.Count);

        foreach (var status in new[] { "Open", "In Progress", "Resolved", "Closed" })
            counts.TryAdd(status, 0);

        return new RequestListViewModel
        {
            Query = query,
            Items = items,
            Categories = await GetCategoriesAsync(),
            StatusCounts = counts,
            TotalCount = total,
            PageSize = pageSize,
            CurrentPage = page
        };
    }
}