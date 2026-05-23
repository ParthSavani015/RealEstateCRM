using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Real_Estate.Controllers
{
    [Authorize]
    public class BaseController : Controller
    {
        protected readonly IConfiguration _configuration;
        protected readonly string _connectionString;

        public BaseController(IConfiguration configuration)
        {
            _configuration    = configuration;
            _connectionString = _configuration.GetConnectionString("DefaultConnection")!;
        }

        // ─────────────────────────────────────────────────────────
        //  Session Context — available to every controller that
        //  inherits BaseController. Values come from cookie claims
        //  set at login time (AuthController).
        // ─────────────────────────────────────────────────────────

        /// <summary>
        /// The ProjectId the current user logged in with (scope for all data).
        /// Returns null only if the claim is missing / 0.
        /// </summary>
        protected int? SessionProjectId
        {
            get
            {
                var val = User.FindFirstValue("ProjectId");
                return int.TryParse(val, out var id) && id > 0 ? id : null;
            }
        }

        /// <summary>
        /// The CompanyId linked to the project the user logged in with.
        /// </summary>
        protected int? SessionCompanyId
        {
            get
            {
                var val = User.FindFirstValue("CompanyId");
                return int.TryParse(val, out var id) && id > 0 ? id : null;
            }
        }

        /// <summary>
        /// Human-readable project name from session (for display in UI).
        /// </summary>
        protected string SessionProjectName =>
            User.FindFirstValue("ProjectName") ?? string.Empty;

        /// <summary>
        /// The logged-in user's own Id.
        /// </summary>
        protected int SessionUserId
        {
            get
            {
                var val = User.FindFirstValue(ClaimTypes.NameIdentifier);
                return int.TryParse(val, out var id) ? id : 0;
            }
        }

        /// <summary>
        /// The roles assigned to the user.
        /// </summary>
        protected List<int> SessionRoleIds
        {
            get
            {
                return User.FindAll("RoleId")
                           .Select(c => int.TryParse(c.Value, out var rid) ? rid : 0)
                           .Where(id => id > 0)
                           .ToList();
            }
        }

        // ─────────────────────────────────────────────────────────
        //  RBAC Authorization Check
        // ─────────────────────────────────────────────────────────

        public override async Task OnActionExecutionAsync(Microsoft.AspNetCore.Mvc.Filters.ActionExecutingContext context, Microsoft.AspNetCore.Mvc.Filters.ActionExecutionDelegate next)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                var requestPath = context.HttpContext.Request.Path.Value;
                
                // Allow some paths to always bypass like Logout, AccessDenied, etc.
                if (!string.IsNullOrEmpty(requestPath) && 
                    !requestPath.Contains("/Auth/", StringComparison.OrdinalIgnoreCase) && 
                    !requestPath.Contains("/Home/AccessDenied", StringComparison.OrdinalIgnoreCase) &&
                    !requestPath.Contains("/Notification/", StringComparison.OrdinalIgnoreCase))
                {
                    var clsSettings = new Real_Estate.Classes.ClsSettings(_connectionString);
                    bool hasAccess = clsSettings.HasAccess(SessionUserId, SessionRoleIds, requestPath);

                    if (!hasAccess)
                    {
                        // User does not have permission
                        if (context.HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                        {
                            // If it's an AJAX request, return a 403 Forbidden JSON
                            context.Result = new JsonResult(new Models.ResponseModel { Status = false, Message = "Access Denied: You do not have permission to perform this action." }) { StatusCode = 403 };
                        }
                        else
                        {
                            // Standard request, redirect to Access Denied page
                            context.Result = RedirectToAction("AccessDenied", "Home");
                        }
                        return; // Stop execution
                    }
                }
            }

            await base.OnActionExecutionAsync(context, next);
        }
    }
}
