
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using POS_Admin.Models;
using POS_Admin.Services;
using System.Security.Claims;

namespace POS_Admin.Controllers
{
    public class AccountController : Controller
    {
        private readonly PosApiService _api;

        public AccountController(PosApiService api)
        {
            _api = api;
        }

        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            try
            {
                var result = await _api.LoginAsync(
                    model.Username,
                    model.Password
                );

                if (result == null || string.IsNullOrWhiteSpace(result.Token))
                {
                    ModelState.AddModelError(
                        "",
                        "Invalid username or password."
                    );

                    return View(model);
                }

                // Only Admin accounts can enter this dashboard.
                if (!string.Equals(
                    result.Role,
                    "Admin",
                    StringComparison.OrdinalIgnoreCase))
                {
                    ModelState.AddModelError(
                        "",
                        "Access denied. Admin account required."
                    );

                    return View(model);
                }

                if (result.MustChangePassword)
                {
                    ModelState.AddModelError(
                        "",
                        "This account must change its password before accessing the dashboard."
                    );

                    return View(model);
                }

                var claims = new List<Claim>
                {
                    new Claim(
                        ClaimTypes.NameIdentifier,
                        result.UserId ?? ""
                    ),
                    new Claim(
                        ClaimTypes.Name,
                        result.Username ?? model.Username
                    ),
                    new Claim(
                        ClaimTypes.Role,
                        result.Role ?? "Admin"
                    ),
                    new Claim(
                        "FullName",
                        result.FullName ?? ""
                    ),
                    new Claim(
                        "access_token",
                        result.Token
                    )
                };

                var identity = new ClaimsIdentity(
                    claims,
                    CookieAuthenticationDefaults.AuthenticationScheme
                );

                var principal = new ClaimsPrincipal(identity);

                await HttpContext.SignInAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme,
                    principal
                );

                return RedirectToAction(
                    "Index",
                    "Dashboard"
                );
            }
            catch (HttpRequestException)
            {
                ModelState.AddModelError(
                    "",
                    "Cannot connect to POS API. Make sure POS_API is running."
                );

                return View(model);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(
                CookieAuthenticationDefaults.AuthenticationScheme
            );

            return RedirectToAction("Login");
        }

        public IActionResult AccessDenied()
        {
            return Content("You do not have permission to access this page.");
        }
    }
}
