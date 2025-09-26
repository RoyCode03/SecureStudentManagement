using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace SecureStudentManagement.Controllers
{
    public class AccountController : Controller
    {
        private readonly ILogger<AccountController> _logger;
        private readonly IConfiguration _configuration;

        public AccountController(ILogger<AccountController> logger, IConfiguration configuration)
        {
            _logger = logger;
            _configuration = configuration;
        }

        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        public IActionResult Login(string provider, string returnUrl = null)
        {
            // If no provider is selected, default to Google
            if (string.IsNullOrEmpty(provider))
            {
                provider = GoogleDefaults.AuthenticationScheme;
            }

            // Initiate the login flow
            var properties = new AuthenticationProperties
            {
                RedirectUri = Url.Action("GoogleResponse", new { returnUrl }),
                // Add state parameter to include the return URL
                Items = { { "returnUrl", returnUrl } }
            };

            return Challenge(properties, provider);
        }
        
        [HttpGet]
        public async Task<IActionResult> GoogleResponse(string returnUrl = null)
        {
            var result = await HttpContext.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);

            if (!result.Succeeded)
            {
                _logger.LogWarning("External authentication failed");
                return RedirectToAction("Login");
            }

            // Get the user's email
            var email = result.Principal.FindFirstValue(ClaimTypes.Email);
            if (string.IsNullOrEmpty(email))
            {
                _logger.LogWarning("Could not retrieve email from Google authentication");
                return RedirectToAction("Login");
            }

            _logger.LogInformation("User authenticated with email: {Email}", email);

            // Check if user is an admin
            if (IsUserAdmin(email))
            {
                // Create a new identity with admin role
                var claims = result.Principal.Claims.ToList();
                
                // Check if the role claim already exists
                if (!claims.Any(c => c.Type == "role" && c.Value == "admin"))
                {
                    claims.Add(new Claim("role", "admin"));
                }
                
                var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                var principal = new ClaimsPrincipal(identity);

                // Sign in with the updated claims
                await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, result.Properties);
                
                // Redirect to dashboard for admin users
                return RedirectToAction("Index", "Dashboard");
            }
            else
            {
                // For non-admin users, redirect to home page or access denied
                _logger.LogWarning("User {Email} is not an admin", email);
                return RedirectToAction("AccessDenied");
            }
        }

        [HttpPost]
        public IActionResult GoogleLogin(string returnUrl = null)
        {
            var properties = new AuthenticationProperties
            {
                RedirectUri = Url.Action("GoogleResponse", new { returnUrl }),
                Items = { { "returnUrl", returnUrl } }
            };

            return Challenge(properties, GoogleDefaults.AuthenticationScheme);
        }

        // Method to determine if a user is an admin using configuration
        private bool IsUserAdmin(string email)
        {
            if (string.IsNullOrEmpty(email))
                return false;

            // Get admin emails from configuration
            var adminEmails = _configuration.GetSection("AdminUsers:Emails").Get<List<string>>();
            
            if (adminEmails == null || !adminEmails.Any())
            {
                _logger.LogWarning("Admin emails not configured properly");
                // Fallback to hardcoded emails only if configuration is missing
                adminEmails = new List<string> { "admin@futuretech.edu", "director@futuretech.edu", "promisesthe98@gmail.com" };
            }

            return adminEmails.Contains(email.ToLower());
        }

        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Index", "Home");
        }

        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}
