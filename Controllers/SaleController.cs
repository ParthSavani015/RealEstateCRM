using Microsoft.AspNetCore.Mvc;
using Real_Estate.Classes;
using Real_Estate.Models;

namespace Real_Estate.Controllers
{
    public class SaleController : BaseController
    {
        private readonly ClsSale _clsSale;
        private readonly ClsProject _clsProject;
        private readonly ClsBookingOrder _clsBookingOrder;
        private readonly ClsBanakhat _clsBanakhat;
        private readonly ClsDropDown _clsDropDown;

        public SaleController(IConfiguration configuration) : base(configuration)
        {
            _clsSale = new ClsSale(_connectionString);
            _clsProject = new ClsProject(_connectionString);
            _clsBookingOrder = new ClsBookingOrder(_connectionString);
            _clsBanakhat = new ClsBanakhat(_connectionString);
            _clsDropDown = new ClsDropDown(_connectionString);
        }

        public IActionResult Index(int? projectId)
        {
            if (SessionCompanyId == null) return RedirectToAction("Index", "Auth");

            int activeProjectId = projectId ?? SessionProjectId ?? 0;
            
            var model = _clsSale.GetSalesAnalysis(SessionCompanyId.Value, activeProjectId > 0 ? activeProjectId : null);
            
            // Get projects for dropdown
            model.Projects = _clsProject.GetAllProjects(SessionCompanyId.Value);
            model.SelectedProjectId = activeProjectId > 0 ? activeProjectId : null;

            return View(model);
        }

        public IActionResult OutstandingPayment()
        {
            if (SessionCompanyId == null || SessionProjectId == null)
                return RedirectToAction("Index", "Home");

            var model = new OutstandingPaymentPageViewModel
            {
                Orders           = _clsBookingOrder.GetAllBookings(SessionCompanyId.Value, SessionProjectId.Value),
                PaymentModes     = _clsDropDown.GetPaymentModes(),
                BanakhatSchedule = _clsBanakhat.GetAllBanakhatPaymentSchedules(SessionCompanyId.Value, SessionProjectId.Value),
                CompanyId        = SessionCompanyId.Value,
                ProjectId        = SessionProjectId
            };
            return View(model);
        }
    }
}
