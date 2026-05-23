using Microsoft.AspNetCore.Mvc;
using Real_Estate.Classes;
using Real_Estate.Models;

namespace Real_Estate.Controllers
{
    public class SettingsController : BaseController
    {
        private readonly ClsCompany _clsCompany;
        private readonly ClsProject _clsProject;
        private readonly ClsDropDown _clsDropDown;
        private readonly ClsAgreement _clsAgreement;
        private readonly ClsSettings _clsSettings;
        private readonly ClsUser _clsUser;

        public SettingsController(IConfiguration configuration) : base(configuration)
        {
            _clsCompany   = new ClsCompany(_connectionString);
            _clsProject   = new ClsProject(_connectionString);
            _clsDropDown  = new ClsDropDown(_connectionString);
            _clsAgreement = new ClsAgreement(_connectionString);
            _clsSettings  = new ClsSettings(_connectionString);
            _clsUser      = new ClsUser(_connectionString);
        }

        /// <summary>
        /// Default settings page — redirects to Company Profile
        /// </summary>
        public IActionResult Index()
        {
            return RedirectToAction("CompanyProfile");
        }

        // ─────────────────────────────────────────────────────────
        //  COMPANY PROFILE
        // ─────────────────────────────────────────────────────────

        /// <summary>
        /// Company Profile page
        /// </summary>
        public IActionResult CompanyProfile()
        {
            var company = _clsCompany.GetCompany();
            var model = new CompanyProfileViewModel
            {
                Company = company ?? new CompanyModel(),
                States  = _clsDropDown.GetStates()
            };
            return View(model);
        }

        /// <summary>
        /// Save or update company profile (with optional logo upload)
        /// </summary>
        [HttpPost]
        public IActionResult SaveCompany(CompanyModel model, IFormFile? LogoFile)
        {
            try
            {
                if (LogoFile != null && LogoFile.Length > 0)
                {
                    var uploadsDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "company");
                    if (!Directory.Exists(uploadsDir))
                        Directory.CreateDirectory(uploadsDir);

                    var ext      = Path.GetExtension(LogoFile.FileName);
                    var fileName = $"logo_{DateTime.Now:yyyyMMddHHmmss}{ext}";
                    var filePath = Path.Combine(uploadsDir, fileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                        LogoFile.CopyTo(stream);

                    model.Logo = $"/uploads/company/{fileName}";
                }
                else if (model.Id > 0)
                {
                    var existing = _clsCompany.GetCompany();
                    if (existing != null)
                        model.Logo = existing.Logo;
                }

                var result = _clsCompany.SaveCompany(model);
                return Json(result);
            }
            catch (Exception ex)
            {
                return Json(new ResponseModel { Status = false, Message = "Error: " + ex.Message });
            }
        }

        /// <summary>
        /// Remove company logo
        /// </summary>
        [HttpPost]
        public IActionResult RemoveLogo(int id)
        {
            try
            {
                var company = _clsCompany.GetCompany();
                if (company != null && !string.IsNullOrEmpty(company.Logo))
                {
                    var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", company.Logo.TrimStart('/'));
                    if (System.IO.File.Exists(filePath))
                        System.IO.File.Delete(filePath);

                    company.Logo = null;
                    _clsCompany.SaveCompany(company);
                }
                return Json(new ResponseModel { Status = true, Message = "Logo removed successfully!" });
            }
            catch (Exception ex)
            {
                return Json(new ResponseModel { Status = false, Message = "Error: " + ex.Message });
            }
        }

        /// <summary>
        /// Get cities by state (cascading dropdown)
        /// </summary>
        [HttpGet]
        public IActionResult GetCitiesByState(int stateId)
        {
            var cities = _clsDropDown.GetCitiesByState(stateId);
            return Json(cities);
        }

        // ─────────────────────────────────────────────────────────
        //  PROJECT DETAILS
        // ─────────────────────────────────────────────────────────

        /// <summary>
        /// Project Details listing page — scoped to the session company
        /// </summary>
        public IActionResult ProjectDetails()
        {
            var company  = _clsCompany.GetCompany();

            // Scope: show only projects for the current company
            var projects = _clsProject.GetAllProjects(SessionCompanyId ?? company?.Id);

            var model = new ProjectPageViewModel
            {
                Projects    = projects,
                CompanyId   = SessionCompanyId ?? company?.Id ?? 0,
                CompanyName = SessionProjectName.Length > 0
                                ? $"{company?.CompanyName ?? "—"} › {SessionProjectName}"
                                : company?.CompanyName ?? "—"
            };

            return View(model);
        }


        /// <summary>
        /// Get a single project by Id (for edit modal)
        /// </summary>
        [HttpGet]
        public IActionResult GetProject(int id)
        {
            var project = _clsProject.GetProjectById(id);
            if (project == null)
                return Json(new ResponseModel { Status = false, Message = "Project not found!" });

            return Json(new ResponseModel { Status = true, Data = project });
        }

        /// <summary>
        /// Add a new project
        /// </summary>
        [HttpPost]
        public IActionResult AddProject(ProjectModel model, IFormFile? ProjectLogoFile)
        {
            if (ProjectLogoFile != null && ProjectLogoFile.Length > 0)
            {
                var uploadsDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "project");
                if (!Directory.Exists(uploadsDir))
                    Directory.CreateDirectory(uploadsDir);

                var ext      = Path.GetExtension(ProjectLogoFile.FileName);
                var fileName = $"project_{DateTime.Now:yyyyMMddHHmmss}{ext}";
                var filePath = Path.Combine(uploadsDir, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                    ProjectLogoFile.CopyTo(stream);

                model.Project_logo = $"/uploads/project/{fileName}";
            }
            
            var result = _clsProject.AddProject(model);
            return Json(result);
        }

        /// <summary>
        /// Update an existing project
        /// </summary>
        [HttpPost]
        public IActionResult UpdateProject(ProjectModel model, IFormFile? ProjectLogoFile)
        {
            if (ProjectLogoFile != null && ProjectLogoFile.Length > 0)
            {
                var uploadsDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "project");
                if (!Directory.Exists(uploadsDir))
                    Directory.CreateDirectory(uploadsDir);

                var ext      = Path.GetExtension(ProjectLogoFile.FileName);
                var fileName = $"project_{DateTime.Now:yyyyMMddHHmmss}{ext}";
                var filePath = Path.Combine(uploadsDir, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                    ProjectLogoFile.CopyTo(stream);

                model.Project_logo = $"/uploads/project/{fileName}";
            }
            else if (model.Id > 0)
            {
                var existing = _clsProject.GetProjectById(model.Id);
                if (existing != null)
                    model.Project_logo = existing.Project_logo;
            }
            
            var result = _clsProject.UpdateProject(model);
            return Json(result);
        }

        /// <summary>
        /// Soft-delete a project
        /// </summary>
        [HttpPost]
        public IActionResult DeleteProject(int id)
        {
            var result = _clsProject.DeleteProject(id);
            return Json(result);
        }

        // ─────────────────────────────────────────────────────────
        //  AGREEMENT TEMPLATES
        // ─────────────────────────────────────────────────────────

        public IActionResult AgreementTemplates()
        {
            var templates = _clsAgreement.GetAllTemplates();
            return View(templates);
        }

        [HttpGet]
        public IActionResult GetAgreementTemplate(int id)
        {
            var template = _clsAgreement.GetTemplateById(id);
            if (template == null) return Json(new ResponseModel { Status = false, Message = "Template not found." });
            return Json(new ResponseModel { Status = true, Data = template });
        }

        [HttpPost]
        public IActionResult SaveAgreementTemplate(AgreementTemplateModel model)
        {
            var result = _clsAgreement.SaveTemplate(model);
            return Json(result);
        }

        [HttpPost]
        public IActionResult DeleteAgreementTemplate(int id)
        {
            var result = _clsAgreement.DeleteTemplate(id);
            return Json(result);
        }

        // ─────────────────────────────────────────────────────────
        //  ROLE & PAGE ACCESS CONTROL
        // ─────────────────────────────────────────────────────────

        public IActionResult AccessControl()
        {
            var model = new AccessControlViewModel
            {
                Roles = _clsSettings.GetAllRoles(),
                Users = _clsUser.GetAllUsers(),
                Pages = _clsSettings.GetAllPages()
            };
            return View(model);
        }

        [HttpGet]
        public IActionResult GetRoleAccess(int roleId)
        {
            var access = _clsSettings.GetRolePageAccess(roleId);
            return Json(new ResponseModel { Status = true, Data = access });
        }

        [HttpPost]
        public IActionResult SaveRoleAccess([FromQuery] int roleId, [FromBody] List<RolePageAccessModel> accessList)
        {
            var result = _clsSettings.SaveRolePageAccess(roleId, accessList);
            return Json(result);
        }

        [HttpGet]
        public IActionResult GetUserAccess(int userId)
        {
            var access = _clsSettings.GetUserPageAccess(userId);
            return Json(new ResponseModel { Status = true, Data = access });
        }

        [HttpPost]
        public IActionResult SaveUserAccess([FromQuery] int userId, [FromBody] List<UserPageAccessModel> accessList)
        {
            var result = _clsSettings.SaveUserPageAccess(userId, accessList);
            return Json(result);
        }

        [HttpPost]
        public IActionResult SaveRole(RoleModel model)
        {
            var result = _clsSettings.SaveRole(model);
            return Json(result);
        }

        [HttpPost]
        public IActionResult DeleteRole(int id)
        {
            var result = _clsSettings.DeleteRole(id);
            return Json(result);
        }

        [HttpGet]
        public IActionResult GetPage(int id)
        {
            var page = _clsSettings.GetPageById(id);
            if (page == null) return Json(new ResponseModel { Status = false, Message = "Page not found." });
            return Json(new ResponseModel { Status = true, Data = page });
        }

        [HttpPost]
        public IActionResult SavePage(PageModel model)
        {
            var result = _clsSettings.SavePage(model);
            return Json(result);
        }

        [HttpPost]
        public IActionResult DeletePage(int id)
        {
            var result = _clsSettings.DeletePage(id);
            return Json(result);
        }
    }
}
