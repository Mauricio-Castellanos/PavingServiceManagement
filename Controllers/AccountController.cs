using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using PavingServiceManagement.Models;
namespace PavingServiceManagement.Controllers;

public class AccountController : Controller
{
    private readonly UserManager<IdentityUser> users;
    private readonly SignInManager<IdentityUser> signIn;
    public AccountController(UserManager<IdentityUser> users, SignInManager<IdentityUser> signIn)
    { this.users = users; this.signIn = signIn; }

    public IActionResult Login() => View(new LoginInput());
    public IActionResult Register() => View(new RegisterInput());
    public IActionResult AccessDenied() => View();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginInput input)
    {
        if (!ModelState.IsValid) return View(input);
        // Identity checks the password hash and issues the authentication cookie.
        // The same message covers unknown accounts, bad passwords and lockouts.
        var result = await signIn.PasswordSignInAsync(input.Email, input.Password, false, lockoutOnFailure: true);
        if (result.Succeeded) return RedirectToAction("Index", "Dashboard");
        ModelState.AddModelError("", "Unable to sign in. Check your details or try again later.");
        return View(input);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterInput input)
    {
        if (!ModelState.IsValid) return View(input);
        var user = new IdentityUser { UserName = input.Email, Email = input.Email };
        var result = await users.CreateAsync(user, input.Password);
        if (result.Succeeded)
        {
            // A public registration can never choose a staff role.
            var roleResult = await users.AddToRoleAsync(user, "Customer");
            if (!roleResult.Succeeded)
            {
                await users.DeleteAsync(user);
                ModelState.AddModelError("", "Registration is unavailable. Please try again later.");
                return View(input);
            }
            await signIn.SignInAsync(user, false);
            return RedirectToAction("Index", "Dashboard");
        }
        foreach (var error in result.Errors) ModelState.AddModelError("", error.Description);
        return View(input);
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signIn.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }
}
