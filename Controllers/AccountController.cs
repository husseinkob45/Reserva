using System.Security.Claims;
using DevicesApp.Data;
using DevicesApp.Models;
using DevicesApp.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DevicesApp.Controllers;

[Route("Account")]
public class AccountController : Controller
{
    [AllowAnonymous]
    [HttpGet("Login")]
    public IActionResult Login(string? returnUrl = null, bool loggedOut = false)
    {
        ViewData["LoggedOut"] = loggedOut;
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [AllowAnonymous]
    [HttpPost("Login")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var admin = AdminUserStore.FindByUsername(model.Username.Trim());
        if (admin is null ||
            !PasswordHashing.Verify(model.Password, admin.PasswordHash))
        {
            ModelState.AddModelError(string.Empty, "The username or password is incorrect.");
            return View(model);
        }

        var principal = new ClaimsPrincipal(
            new ClaimsIdentity(
                [new Claim(ClaimTypes.Name, admin.Username)],
                CookieAuthenticationDefaults.AuthenticationScheme));
        await HttpContext.SignInAsync(principal);

        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
        {
            return LocalRedirect(model.ReturnUrl);
        }

        return RedirectToAction("Index", "Home");
    }

    [HttpPost("Logout")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return RedirectToAction(nameof(Login), new { loggedOut = true });
    }

    [Authorize]
    [HttpPost("ChangePassword")]
    [ValidateAntiForgeryToken]
    public IActionResult ChangePassword([FromBody] ChangePasswordRequest request)
    {
        if (!ModelState.IsValid)
        {
            var validationMessage = ModelState.Values
                .SelectMany(value => value.Errors)
                .Select(error => error.ErrorMessage)
                .FirstOrDefault(message => !string.IsNullOrWhiteSpace(message));

            return BadRequest(new { message = validationMessage ?? "The password change request is invalid." });
        }

        var username = User.Identity?.Name;
        if (string.IsNullOrWhiteSpace(username))
        {
            return Unauthorized(new { message = "Please sign in again before changing your password." });
        }

        var admin = AdminUserStore.FindByUsername(username);
        if (admin is null)
        {
            return NotFound(new { message = "The administrator account could not be found." });
        }

        if (!PasswordHashing.Verify(request.CurrentPassword, admin.PasswordHash))
        {
            return BadRequest(new { message = "The current password is incorrect." });
        }

        var newPasswordHash = PasswordHashing.Hash(request.NewPassword);
        if (!AdminUserStore.UpdatePassword(username, newPasswordHash))
        {
            return NotFound(new { message = "The administrator account could not be found." });
        }

        return Ok(new { message = "Password changed successfully." });
    }
}
