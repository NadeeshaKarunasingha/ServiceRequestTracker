using ServiceRequestTracker.Web.Models;
using ServiceRequestTracker.Web.ViewModels;

namespace ServiceRequestTracker.Web.Services;

public record CreateResult(ServiceRequest? Request, string? Field, string? Error);

public interface IServiceRequestService
{
    Task<List<Category>> GetCategoriesAsync();
    Task<CreateResult> CreateAsync(CreateRequestViewModel model);
        Task<RequestListViewModel> GetListAsync(RequestQuery query);
}