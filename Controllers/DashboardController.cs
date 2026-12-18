using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace PavingServiceManagement.Controllers;

[Authorize]
public class DashboardController : Controller
{
    // One navigation link takes each role to its own starting point.
    // The destination controllers still check access on every request.
    public IActionResult Index() => User.IsInRole("Employee")
        ? RedirectToAction("Index", "Jobs") : RedirectToAction("Index", "Requests");
}
