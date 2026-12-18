using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PavingServiceManagement.Data;
using PavingServiceManagement.Models;
using PavingServiceManagement.Services;

namespace PavingServiceManagement.Controllers;

public class RequestsController : Controller
{
    private readonly ApplicationDbContext db;
    public RequestsController(ApplicationDbContext db) => this.db = db;

    // GET shows the form. Guests and customers can both request an estimate.
    [HttpGet]
    public IActionResult Create(string? service)
    {
        var selected = ServiceCatalog.All.FirstOrDefault(s => s.Name == service);
        return View(new ServiceRequestInput
        {
            ServiceType = selected?.Name ?? "",
            Email = User.IsInRole("Customer") ? User.Identity!.Name! : ""
        });
    }

    // CREATE. Bind only customer-editable fields. Ownership comes from Identity.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ServiceRequestInput input)
    {
        ValidateService(input);
        if (!ModelState.IsValid) return View(input);

        var request = new ServiceRequest();
        CopyFields(input, request);
        if (User.IsInRole("Customer"))
            request.CustomerId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        // Add tracks the new row. SaveChanges writes it and fills in its ID.
        db.ServiceRequests.Add(request);
        await db.SaveChangesAsync();
        TempData["Message"] = $"Request #{request.Id} was saved. The team can now review it.";
        if (request.CustomerId != null || User.IsInRole("Administrator"))
            return RedirectToAction(nameof(Details), new { id = request.Id });
        return RedirectToAction(nameof(Confirmation));
    }

    public IActionResult Confirmation() => View();

    // READ. Filter only records this account can see. EF translates the query
    // to SQL when ToListAsync runs. A read-only list needs no change tracking.
    [Authorize(Roles = "Customer,Administrator")]
    public async Task<IActionResult> Index(string? search, string? status)
    {
        var query = VisibleRequests().AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(r => r.FullName.ToLower().Contains(term)
                || r.ServiceType.ToLower().Contains(term));
        }
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(r => r.Status == status);
        ViewBag.Search = search;
        ViewBag.Status = status;
        return View(await query.OrderByDescending(r => r.CreatedAt).ToListAsync());
    }

    [Authorize(Roles = "Customer,Administrator")]
    public async Task<IActionResult> Details(int id)
    {
        var request = await FindVisible(id);
        return request == null ? NotFound() : View(request);
    }

    [Authorize(Roles = "Customer,Administrator"), HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var request = await FindVisible(id);
        if (request == null) return NotFound();
        if (!CanEdit(request)) return Changed(id);

        ViewBag.RequestId = id;
        var input = new ServiceRequestInput();
        CopyFields(request, input);
        return View(input);
    }

    // UPDATE. Recheck ownership and status on POST. Only new requests are editable.
    [Authorize(Roles = "Customer,Administrator"), HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ServiceRequestInput input)
    {
        var request = await FindVisible(id);
        if (request == null) return NotFound();
        if (!CanEdit(request)) return Changed(id);

        ViewBag.RequestId = id;
        ValidateService(input);
        if (!ModelState.IsValid) return View(input);
        CopyFields(input, request);
        // The office could schedule this request between reading and saving it.
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateConcurrencyException) { return Changed(id); }
        TempData["Message"] = $"Changes to request #{id} were saved.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // Cancellation keeps the record and its reference number.
    [Authorize(Roles = "Customer,Administrator"), HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var request = await FindVisible(id);
        if (request == null) return NotFound();
        if (!CanEdit(request)) return Changed(id);
        request.Status = "Cancelled";
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateConcurrencyException) { return Changed(id); }
        TempData["Message"] = "Request cancelled. Its history is still available.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // DELETE requires an administrator. A GET can only show the confirmation page.
    [Authorize(Roles = "Administrator"), HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var request = await FindVisible(id);
        if (request == null) return NotFound();
        if (!CanDelete(request)) return Changed(id);
        return View(request);
    }

    [Authorize(Roles = "Administrator"), HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var request = await FindVisible(id);
        if (request == null) return NotFound();
        if (!CanDelete(request)) return Changed(id);

        // Remove marks this row for a real SQL DELETE. A linked job is protected
        // both by the check above and by the database foreign key.
        db.ServiceRequests.Remove(request);
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException) { return Changed(id); }
        TempData["Message"] = $"Request #{id} was permanently deleted.";
        return RedirectToAction(nameof(Index));
    }

    private static bool CanEdit(ServiceRequest r) => r.Job == null && r.Status == "New";
    private static bool CanDelete(ServiceRequest r) =>
        r.Job == null && r.Status is "New" or "Cancelled";

    // Every detail and write action starts with this same ownership filter.
    // A matching contact email alone never grants access to a guest request.
    private IQueryable<ServiceRequest> VisibleRequests()
    {
        if (User.IsInRole("Administrator")) return db.ServiceRequests;
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return db.ServiceRequests.Where(r => userId != null && r.CustomerId == userId);
    }

    private Task<ServiceRequest?> FindVisible(int id) =>
        VisibleRequests().Include(r => r.Job).FirstOrDefaultAsync(r => r.Id == id);

    private void ValidateService(ServiceRequestInput input)
    {
        if (!string.IsNullOrEmpty(input.ServiceType) &&
            !ServiceCatalog.All.Any(s => s.Name == input.ServiceType))
            ModelState.AddModelError(nameof(input.ServiceType), "Select a listed service.");
    }

    private static void CopyFields(ServiceRequestInput from, ServiceRequestInput to)
    {
        to.FullName = from.FullName.Trim();
        to.Email = from.Email.Trim();
        to.Phone = from.Phone.Trim();
        to.PropertyAddress = from.PropertyAddress.Trim();
        to.ServiceType = from.ServiceType;
        to.Description = from.Description?.Trim();
    }

    private IActionResult Changed(int id)
    {
        TempData["Warning"] = "This request could not be changed. Review its current status.";
        return RedirectToAction(nameof(Details), new { id });
    }
}
