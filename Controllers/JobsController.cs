using System.Security.Claims;
using System.Text.RegularExpressions;
using PavingServiceManagement.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PavingServiceManagement.Data;
using PavingServiceManagement.Models;
namespace PavingServiceManagement.Controllers;

[Authorize(Roles = "Administrator,Employee")]
public class JobsController : Controller
{
    private readonly ApplicationDbContext db;
    private readonly UserManager<IdentityUser> users;
    public JobsController(ApplicationDbContext db, UserManager<IdentityUser> users)
    { this.db = db; this.users = users; }

    public async Task<IActionResult> Index() => View(await VisibleJobs().OrderBy(j => j.ScheduledDate).ToListAsync());

    public async Task<IActionResult> Details(int id, string? zip,
        [FromServices] WeatherService weather, CancellationToken cancellation)
    {
        var job = await VisibleJobs().FirstOrDefaultAsync(j => j.Id == id);
        if (job == null) return NotFound();

        // A trailing US ZIP is enough. Staff can also enter one on the job page.
        zip ??= Regex.Match(job.Request.PropertyAddress, @"\b([0-9]{5})(?:-[0-9]{4})?\s*$").Groups[1].Value;
        if (!Regex.IsMatch(zip, @"\A[0-9]{5}\z"))
            return View(new JobDetails(job, "", null, "Enter the five-digit US ZIP code for this job."));
        var forecast = await weather.GetAsync(zip, cancellation);
        var message = forecast == null ? "Forecast unavailable. Check the ZIP code or try again later." : null;
        return View(new JobDetails(job, zip, forecast, message));
    }

    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> Create(int id)
    {
        var request = await db.ServiceRequests.Include(r => r.Job).FirstOrDefaultAsync(r => r.Id == id);
        if (request == null) return NotFound();
        if (request.Status != "New" || request.Job != null) return BadRequest("This request cannot be scheduled.");
        await PrepareForm(id);
        return View(new JobInput());
    }

    [Authorize(Roles = "Administrator"), HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int id, JobInput input)
    {
        var request = await db.ServiceRequests.Include(r => r.Job).FirstOrDefaultAsync(r => r.Id == id);
        if (request == null) return NotFound();
        if (request.Status != "New" || request.Job != null) return BadRequest("This request cannot be scheduled.");
        await ValidateSchedule(input);
        if (!ModelState.IsValid) { await PrepareForm(id); return View(input); }
        var job = new Job { ServiceRequestId = id, EmployeeId = input.EmployeeId!,
            ScheduledDate = input.ScheduledDate!.Value.Date, EstimatedCost = input.EstimatedCost,
            UpdatedBy = User.Identity!.Name! };
        // Save both changes together so a request cannot appear scheduled
        // without an actual job and employee behind it.
        db.Jobs.Add(job);
        request.Status = "Scheduled";
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("The request has changed. Reload it before scheduling.");
        }
        catch (DbUpdateException)
        {
            if (await db.Jobs.AsNoTracking().AnyAsync(j => j.ServiceRequestId == id))
                return BadRequest("A job was already created for this request. Refresh the request list.");
            throw;
        }
        return RedirectToAction(nameof(Details), new { id = job.Id });
    }

    [Authorize(Roles = "Administrator"), HttpGet]
    public async Task<IActionResult> Schedule(int id)
    {
        var job = await VisibleJobs().FirstOrDefaultAsync(j => j.Id == id);
        if (job == null) return NotFound();
        if (job.Status == "Completed") return BadRequest("Completed jobs cannot be rescheduled.");
        await PrepareForm(job.ServiceRequestId);
        return View("Create", new JobInput
        {
            EmployeeId = job.EmployeeId, ScheduledDate = job.ScheduledDate,
            EstimatedCost = job.EstimatedCost
        });
    }

    // Only administrators can change the assignment, date or estimate.
    [Authorize(Roles = "Administrator"), HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Schedule(int id, JobInput input)
    {
        var job = await VisibleJobs().FirstOrDefaultAsync(j => j.Id == id);
        if (job == null) return NotFound();
        if (job.Status == "Completed") return BadRequest("Completed jobs cannot be rescheduled.");
        await ValidateSchedule(input);
        if (!ModelState.IsValid)
        {
            await PrepareForm(job.ServiceRequestId);
            return View("Create", input);
        }
        job.EmployeeId = input.EmployeeId;
        job.ScheduledDate = input.ScheduledDate!.Value.Date;
        job.EstimatedCost = input.EstimatedCost;
        job.UpdatedBy = User.Identity!.Name!;
        job.UpdatedAt = DateTime.UtcNow;
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateConcurrencyException) { return JobChanged(); }
        TempData["Message"] = "Schedule updated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task ValidateSchedule(JobInput input)
    {
        var employee = await users.FindByIdAsync(input.EmployeeId ?? "");
        if (employee == null || !await users.IsInRoleAsync(employee, "Employee"))
            ModelState.AddModelError(nameof(input.EmployeeId), "Select an employee.");
        if (input.ScheduledDate?.Date < DateTime.Today)
            ModelState.AddModelError(nameof(input.ScheduledDate), "Choose today or a later date.");
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var job = await VisibleJobs().FirstOrDefaultAsync(j => j.Id == id);
        if (job == null) return NotFound();
        ViewBag.JobId = id;
        return View(new JobProgressInput { Status = job.Status, Notes = job.Notes });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, JobProgressInput input)
    {
        var job = await VisibleJobs().FirstOrDefaultAsync(j => j.Id == id);
        if (job == null) return NotFound();
        if (!new[] { "Scheduled", "In Progress", "Completed" }.Contains(input.Status))
            ModelState.AddModelError(nameof(input.Status), "Select a listed status.");
        if (!ModelState.IsValid) { ViewBag.JobId = id; return View(input); }
        // Keep the customer's status in sync. Only the staff view renders Notes.
        job.Status = input.Status;
        job.Request.Status = input.Status;
        job.Notes = input.Notes;
        job.UpdatedAt = DateTime.UtcNow;
        job.UpdatedBy = User.Identity!.Name!;
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateConcurrencyException) { return JobChanged(); }
        TempData["Message"] = "Job progress saved.";
        return RedirectToAction(nameof(Details), new { id });
    }

    private IActionResult JobChanged()
    {
        TempData["Warning"] = "Another user changed this job. Review the latest schedule and try again.";
        return RedirectToAction(nameof(Index));
    }

    // Reuse the same assignment rule on lists, detail pages and updates.
    // An employee cannot switch to another person's job by changing the URL.
    private IQueryable<Job> VisibleJobs()
    {
        var query = db.Jobs.Include(j => j.Request).Include(j => j.Employee).AsQueryable();
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return User.IsInRole("Administrator") ? query : query.Where(j => j.EmployeeId == userId);
    }

    private async Task PrepareForm(int id)
    {
        ViewBag.RequestId = id;
        ViewBag.Employees = new SelectList(await users.GetUsersInRoleAsync("Employee"), "Id", "Email");
    }
}
