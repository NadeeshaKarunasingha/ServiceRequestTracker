using ServiceRequestTracker.Web.Models;
using ServiceRequestTracker.Web.ViewModels;

namespace ServiceRequestTracker.Web.Services;

public record CreateResult(ServiceRequest? Request, string? Field, string? Error);

public record StatusChangeResult(bool Success, string? Field, string? Error, bool NotFound = false);

public interface IServiceRequestService
{
    Task<List<Category>> GetCategoriesAsync();
    Task<CreateResult> CreateAsync(CreateRequestViewModel model);
    Task<RequestListViewModel> GetListAsync(RequestQuery query);
    Task<RequestDetailsViewModel?> GetDetailsAsync(int id);
    Task<StatusChangeResult> ChangeStatusAsync(int id, string? newStatus, string? note);
}