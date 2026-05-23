using Microsoft.AspNetCore.Mvc;
using Real_Estate.Classes;
using Real_Estate.Models;

namespace Real_Estate.Controllers
{
    public class LeadController : BaseController
    {
        private readonly ClsLead _clsLead;
        private readonly ClsUser _clsUser;
        private readonly ClsDropDown _clsDropDown;
        private readonly ClsEmail _clsEmail;

        public LeadController(IConfiguration configuration) : base(configuration)
        {
            _clsLead     = new ClsLead(_connectionString);
            _clsUser     = new ClsUser(_connectionString);
            _clsDropDown = new ClsDropDown(_connectionString);
            _clsEmail    = new ClsEmail(_connectionString);
        }

        /// <summary>
        /// Lead listing page — scoped to the session company/project
        /// </summary>
        public IActionResult Index()
        {
            var leads        = _clsLead.GetAllLeads(SessionCompanyId, SessionProjectId);
            var statuses     = _clsDropDown.GetLeadStatuses();
            var sources      = _clsDropDown.GetLeadSources();
            var houseTypes   = _clsDropDown.GetHouseTypes();
            var properties   = _clsLead.GetProperties(SessionProjectId);
            var users        = _clsUser.GetAllUsers(SessionProjectId);
            var paymentModes = _clsDropDown.GetPaymentModes();

            // Default status = first status in list (typically "New Lead")
            var defaultStatusId = statuses.Count > 0 ? statuses[0].Id : 0;

            var model = new LeadPageViewModel
            {
                Leads           = leads,
                Statuses        = statuses,
                Sources         = sources,
                HouseTypes      = houseTypes,
                Properties      = properties,
                Users           = users,
                PaymentModes    = paymentModes,
                CompanyId       = SessionCompanyId ?? 0,
                ProjectId       = SessionProjectId,
                DefaultStatusId = defaultStatusId
            };
            return View(model);
        }

        public IActionResult Followups()
        {
            if (SessionProjectId == null) return RedirectToAction("Index", "Home");

            var followups = _clsLead.GetAllFollowups(SessionCompanyId ?? 0, SessionProjectId.Value);
            var statuses  = _clsDropDown.GetLeadStatuses();

            var model = new FollowupPageViewModel
            {
                Followups = followups,
                Statuses  = statuses,
                CompanyId = SessionCompanyId ?? 0,
                ProjectId = SessionProjectId
            };
            return View(model);
        }

        /// <summary>
        /// Get a single lead by Id (for edit modal / detail panel)
        /// </summary>
        [HttpGet]
        public IActionResult GetLead(int id)
        {
            try
            {
                var lead = _clsLead.GetLeadById(id);
                if (lead == null)
                    return Json(new ResponseModel { Status = false, Message = "Lead not found!" });

                return Json(new ResponseModel { Status = true, Data = lead });
            }
            catch (System.Exception ex)
            {
                return Json(new ResponseModel { Status = false, Message = "Internal Error: " + ex.ToString() });
            }
        }

        /// <summary>
        /// Add a new lead
        /// </summary>
        [HttpPost]
        public IActionResult AddLead(LeadModel model)
        {
            // Inject session scope
            model.CompanyId = SessionCompanyId ?? model.CompanyId;
            model.ProjectId = SessionProjectId ?? model.ProjectId;

            var result = _clsLead.AddLead(model, User.Identity?.Name ?? "A user");

            // Automated Email Trigger
            if (result.Status && !string.IsNullOrWhiteSpace(model.Email))
            {
                try
                {
                    // Fetch project/company details for placeholders
                    var project = new ClsProject(_connectionString).GetProjectById(model.ProjectId);
                    var company = new ClsCompany(_connectionString).GetCompanyById(model.CompanyId);

                    var templateData = new Dictionary<string, string>
                    {
                        { "Name", model.Name },
                        { "Mobile", model.Mobile },
                        { "ProjectName", project?.ProjectName ?? "Our Project" },
                        { "CompanyName", company?.CompanyName ?? "Our Real Estate" }
                    };

                    // Send the email (runs in background to not block the UI)
                    Task.Run(() => _clsEmail.SendEmailWithTemplate(model.Email, "Add_Lead_Email", templateData));
                }
                catch (Exception ex)
                {
                    // Log error but don't fail the lead creation
                    System.Diagnostics.Debug.WriteLine("Auto-Email Error: " + ex.Message);
                }
            }

            return Json(result);
        }

        /// <summary>
        /// Update an existing lead
        /// </summary>
        [HttpPost]
        public IActionResult UpdateLead(LeadModel model)
        {
            model.CompanyId = SessionCompanyId ?? model.CompanyId;
            model.ProjectId = SessionProjectId ?? model.ProjectId;

            var result = _clsLead.UpdateLead(model, User.Identity?.Name ?? "A user");
            return Json(result);
        }

        /// <summary>
        /// Soft delete a lead
        /// </summary>
        [HttpPost]
        public IActionResult DeleteLead(int id)
        {
            var result = _clsLead.DeleteLead(id);
            return Json(result);
        }

        /// <summary>
        /// Get follow-up history for a lead
        /// </summary>
        [HttpGet]
        public IActionResult GetFollowups(int leadId)
        {
            var followups = _clsLead.GetLeadFollowupList(leadId);
            return Json(new ResponseModel { Status = true, Data = followups });
        }

        /// <summary>
        /// Add a new follow-up for a lead
        /// </summary>
        [HttpPost]
        public IActionResult AddFollowup(LeadFollowupModel model)
        {
            model.AddedBy = SessionUserId;
            var result = _clsLead.AddFollowup(model);
            return Json(result);
        }

        [HttpPost]
        public IActionResult UpdateFollowup(LeadFollowupModel model)
        {
            var result = _clsLead.UpdateFollowup(model);
            return Json(result);
        }

        [HttpGet]
        public IActionResult GetOtherInterestedLeads(int propertyId, int excludeLeadId)
        {
            var leads = _clsLead.GetOtherInterestedLeads(propertyId, excludeLeadId);
            return Json(new ResponseModel { Status = true, Data = leads });
        }
    }
}
