using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using ServiceRequestTracker.Web.Services;
using ServiceRequestTracker.Web.ViewModels;

namespace ServiceRequestTracker.Web.Controllers;

public class RequestsController : Controller
{
    private readonly IServiceRequestService _service;

    public RequestsController(IServiceRequestService service) => _service = service;

    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] RequestQuery query)
    {
        var vm = await _service.GetListAsync(query);
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var vm = await _service.GetDetailsAsync(id);
        if (vm == null) return NotFound();
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus(int id, string? newStatus, string? note)
    {
        var result = await _service.ChangeStatusAsync(id, newStatus, note);

        if (result.NotFound) return NotFound();

        if (result.Success)
        {
            TempData["Success"] = "Status updated.";
            return RedirectToAction(nameof(Details), new { id });
        }

        ModelState.AddModelError(result.Field ?? string.Empty, result.Error!);

        var vm = await _service.GetDetailsAsync(id);
        if (vm == null) return NotFound();

        vm.PendingStatus = newStatus;
        vm.PendingNote = note;
        return View("Details", vm);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var vm = new CreateRequestViewModel();
        await LoadCategoriesAsync(vm);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateRequestViewModel vm)
    {
        if (ModelState.IsValid)
        {
            var result = await _service.CreateAsync(vm);

            if (result.Request != null)
            {
                TempData["Success"] = $"Request {result.Request.ReferenceCode} was created.";
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError(result.Field ?? string.Empty, result.Error!);
        }

        await LoadCategoriesAsync(vm);
        return View(vm);
    }

    private async Task LoadCategoriesAsync(CreateRequestViewModel vm)
    {
        var categories = await _service.GetCategoriesAsync();
        vm.Categories = categories
            .Select(c => new SelectListItem(c.Name, c.CategoryId.ToString()))
            .ToList();
    }
}