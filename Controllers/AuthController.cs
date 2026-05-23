using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using Real_Estate.Classes;
using Real_Estate.Models;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace Real_Estate.Controllers
{
    public class AuthController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly string _connectionString;

        public AuthController(IConfiguration configuration)
        {
            _configuration    = configuration;
            _connectionString = _configuration.GetConnectionString("DefaultConnection")!;
        }

        /// <summary>
        /// Show login page
        /// </summary>
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Home");

            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        /// <summary>
        /// Process login — validates Username, Password and ProjectCode
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Login(LoginModel model, string? returnUrl = null)
        {
            if (string.IsNullOrWhiteSpace(model.Username) ||
                string.IsNullOrWhiteSpace(model.Password) ||
                string.IsNullOrWhiteSpace(model.ProjectCode))
            {
                ViewBag.Error = "Please enter username, password and project code.";
                return View(model);
            }

            var clsAuth = new ClsAuth(_connectionString);
            var user    = clsAuth.ValidateLogin(model.Username, model.Password, model.ProjectCode);

            if (user == null)
            {
                ViewBag.Error = "Invalid credentials or project code.";
                return View(model);
            }

            // Generate JWT
            var token = GenerateJwtToken(user);

            // Build claims — include CompanyId, ProjectId, ProjectName
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name,            user.Name),
                new Claim("Username",                 user.Username),
                new Claim("UserImage",                user.UserImage ?? ""),
                new Claim("CompanyId",                (user.CompanyId ?? 0).ToString()),
                new Claim("ProjectId",                (user.ProjectId ?? 0).ToString()),
                new Claim("ProjectName",              user.ProjectName ?? ""),
                new Claim("ProjectLogo",              user.ProjectLogo ?? ""),
                new Claim("JwtToken",                 token)
            };

            // Add role claims
            if (!string.IsNullOrEmpty(user.RoleNames))
            {
                foreach (var role in user.RoleNames.Split(',').Select(r => r.Trim()))
                    claims.Add(new Claim(ClaimTypes.Role, role));
            }
            if (user.RoleIds != null)
            {
                foreach (var rid in user.RoleIds)
                    claims.Add(new Claim("RoleId", rid.ToString()));
            }

            var identity  = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal,
                new AuthenticationProperties
                {
                    IsPersistent = true,
                    ExpiresUtc   = DateTimeOffset.UtcNow.AddMinutes(
                        Convert.ToInt32(_configuration["Jwt:ExpireMinutes"] ?? "480"))
                });

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction("Index", "Home");
        }

        /// <summary>
        /// Logout
        /// </summary>
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login", "Auth");
        }

        // ── JWT Generator ──
        private string GenerateJwtToken(UserModel user)
        {
            var key         = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]!));
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new List<Claim>
            {
                new Claim(JwtRegisteredClaimNames.Sub,        user.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.UniqueName, user.Username),
                new Claim(JwtRegisteredClaimNames.Jti,        Guid.NewGuid().ToString()),
                new Claim("name",        user.Name),
                new Claim("companyId",   (user.CompanyId ?? 0).ToString()),
                new Claim("projectId",   (user.ProjectId ?? 0).ToString()),
                new Claim("projectName", user.ProjectName ?? "")
            };

            if (!string.IsNullOrEmpty(user.RoleNames))
            {
                foreach (var role in user.RoleNames.Split(',').Select(r => r.Trim()))
                    claims.Add(new Claim(ClaimTypes.Role, role));
            }
            if (user.RoleIds != null)
            {
                foreach (var rid in user.RoleIds)
                    claims.Add(new Claim("roleid", rid.ToString()));
            }

            var token = new JwtSecurityToken(
                issuer:             _configuration["Jwt:Issuer"],
                audience:           _configuration["Jwt:Audience"],
                claims:             claims,
                expires:            DateTime.UtcNow.AddMinutes(Convert.ToInt32(_configuration["Jwt:ExpireMinutes"] ?? "480")),
                signingCredentials: credentials
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
