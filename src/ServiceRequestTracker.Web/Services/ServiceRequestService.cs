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
}