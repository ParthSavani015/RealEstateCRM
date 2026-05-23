using Microsoft.AspNetCore.Mvc;
using Real_Estate.Classes;
using Real_Estate.Models;

namespace Real_Estate.Controllers
{
    public class UserController : BaseController
    {
        private readonly ClsUser _clsUser;
        private readonly ClsDropDown _clsDropDown;

        public UserController(IConfiguration configuration) : base(configuration)
        {
            _clsUser     = new ClsUser(_connectionString);
            _clsDropDown = new ClsDropDown(_connectionString);
        }

        /// <summary>
        /// User listing page — filtered to the current session's ProjectId
        /// </summary>
        public IActionResult Index()
        {
            // GetAllUsers(SessionProjectId) → only shows users in the logged-in project
            var model = new UserPageViewModel
            {
                Users  = _clsUser.GetAllUsers(SessionProjectId),
                Roles  = _clsDropDown.GetRoles(),
                States = _clsDropDown.GetStates()
            };

            // Pass session context to the view for display & hidden field defaults
            ViewBag.SessionProjectId   = SessionProjectId;
            ViewBag.SessionCompanyId   = SessionCompanyId;
            ViewBag.SessionProjectName = SessionProjectName;

            return View(model);
        }

        /// <summary>
        /// Get user by Id (for edit modal) — scoped to current project
        /// </summary>
        [HttpGet]
        public IActionResult GetUser(int id)
        {
            var user = _clsUser.GetUserById(id);
            if (user == null)
                return Json(new ResponseModel { Status = false, Message = "User not found!" });

            return Json(new ResponseModel { Status = true, Data = user });
        }

        /// <summary>
        /// Add new user — CompanyId and ProjectId auto-bound from session (cannot be overridden by form)
        /// </summary>
        [HttpPost]
        public IActionResult AddUser(UserModel model, int[] SelectedRoles, IFormFile? UserImageFile)
        {
            model.CompanyId = SessionCompanyId;   // from login claims
            model.ProjectId = SessionProjectId;   // from login claims
            model.RoleIds   = SelectedRoles?.ToList() ?? new();
 
            if (UserImageFile != null && UserImageFile.Length > 0)
            {
                var uploadsDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "user");
                if (!Directory.Exists(uploadsDir))
                    Directory.CreateDirectory(uploadsDir);
 
                var ext      = Path.GetExtension(UserImageFile.FileName);
                var fileName = $"user_{DateTime.Now:yyyyMMddHHmmss}{ext}";
                var filePath = Path.Combine(uploadsDir, fileName);
 
                using (var stream = new FileStream(filePath, FileMode.Create))
                    UserImageFile.CopyTo(stream);
 
                model.UserImage = $"/uploads/user/{fileName}";
            }
 
            var result = _clsUser.AddUser(model);
            return Json(result);
        }

        /// <summary>
        /// Update user — CompanyId and ProjectId preserved from session
        /// </summary>
        [HttpPost]
        public IActionResult UpdateUser(UserModel model, int[] SelectedRoles, IFormFile? UserImageFile)
        {
            model.CompanyId = SessionCompanyId;
            model.ProjectId = SessionProjectId;
            model.RoleIds   = SelectedRoles?.ToList() ?? new();
 
            if (UserImageFile != null && UserImageFile.Length > 0)
            {
                var uploadsDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "user");
                if (!Directory.Exists(uploadsDir))
                    Directory.CreateDirectory(uploadsDir);
 
                var ext      = Path.GetExtension(UserImageFile.FileName);
                var fileName = $"user_{DateTime.Now:yyyyMMddHHmmss}{ext}";
                var filePath = Path.Combine(uploadsDir, fileName);
 
                using (var stream = new FileStream(filePath, FileMode.Create))
                    UserImageFile.CopyTo(stream);
 
                model.UserImage = $"/uploads/user/{fileName}";
            }
            else if (model.Id > 0)
            {
                var existing = _clsUser.GetUserById(model.Id);
                if (existing != null)
                    model.UserImage = existing.UserImage;
            }
 
            var result = _clsUser.UpdateUser(model);
            return Json(result);
        }

        /// <summary>
        /// Soft delete user
        /// </summary>
        [HttpPost]
        public IActionResult DeleteUser(int id)
        {
            var result = _clsUser.DeleteUser(id);
            return Json(result);
        }

        /// <summary>
        /// Cascading city dropdown
        /// </summary>
        [HttpGet]
        public IActionResult GetCitiesByState(int stateId)
        {
            var cities = _clsDropDown.GetCitiesByState(stateId);
            return Json(cities);
        }
        /// <summary>
        /// User Profile Page
        /// </summary>
        public IActionResult UserProfile()
        {
            var userIdStr = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdStr))
                return RedirectToAction("Login", "Auth");

            int userId = int.Parse(userIdStr);
            var user = _clsUser.GetUserById(userId);

            if (user == null)
                return RedirectToAction("Index", "Home");

            return View("UserProfileView", user);
        }
    }
}
