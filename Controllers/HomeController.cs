using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Real_Estate.Hubs;
using Real_Estate.Models;

namespace Real_Estate.Controllers
{
    public class HomeController : BaseController
    {
        private readonly IHubContext<DashboardHub> _hubContext;

        public HomeController(IConfiguration configuration, IHubContext<DashboardHub> hubContext) : base(configuration)
        {
            _hubContext = hubContext;
        }

        // Returns current dashboard stats as JSON (called by SignalR clients or AJAX)
        [HttpGet]
        public IActionResult GetDashboardStats()
        {
            var stats = BuildStats();
            return Json(stats);
        }

        // Returns monthly sales data filtered by period (AJAX)
        [HttpGet]
        public IActionResult GetSalesData(string period = "12")
        {
            var clsOrder = new Real_Estate.Classes.ClsBookingOrder(_connectionString);
            var data = clsOrder.GetMonthlySalesData(SessionCompanyId, SessionProjectId, period);
            return Json(data);
        }

        // Call this from any controller after a write operation to push live updates
        public async Task BroadcastDashboardUpdate()
        {
            var stats = BuildStats();
            await _hubContext.Clients.All.SendAsync("ReceiveDashboardStats", stats);
        }

        private DashboardStatsDto BuildStats()
        {
            var clsHouse  = new Real_Estate.Classes.ClsHouse(_connectionString);
            var clsOrder  = new Real_Estate.Classes.ClsBookingOrder(_connectionString);
            var clsLead   = new Real_Estate.Classes.ClsLead(_connectionString);

            var counts = clsHouse.GetHouseStatusCounts(SessionCompanyId, SessionProjectId);
            counts.TryGetValue(1, out int available);
            counts.TryGetValue(2, out int booked);
            counts.TryGetValue(4, out int hold);

            return new DashboardStatsDto
            {
                TotalProperties      = counts.Values.Sum(),
                AvailableUnits       = available,
                TotalOrders          = clsOrder.GetOrderCount(SessionCompanyId, SessionProjectId),
                TotalLeads           = clsLead.GetLeadCount(SessionCompanyId, SessionProjectId),
                AvailableProperties  = available,
                HoldProperties       = hold,
                BookedCount          = booked
            };
        }

        public IActionResult Index()
        {
            // Pass project context to the layout/view
            ViewBag.SessionProjectId   = SessionProjectId;
            ViewBag.SessionCompanyId   = SessionCompanyId;
            ViewBag.SessionProjectName = SessionProjectName;

            var stats = BuildStats();

            var model = new DashboardViewModel
            {
                TotalProperties      = stats.TotalProperties,
                AvailableUnits       = stats.AvailableUnits,
                TotalOrders          = stats.TotalOrders,
                TotalLeads           = stats.TotalLeads,
                AvailableProperties  = stats.AvailableProperties,
                HoldProperties       = stats.HoldProperties,
                BookedCount          = stats.BookedCount,
                RecentActivities = new List<RecentActivity>
                {
                    new() { Id = 1, Description = "Unit B-305 sold in Skyline Towers", User = "Amit Verma", Type = "Sale", Date = DateTime.Now.AddMinutes(-15) },
                    new() { Id = 2, Description = "New lead: Priya Patel – interested in Green Valley", User = "Sneha Gupta", Type = "Lead", Date = DateTime.Now.AddHours(-1) },
                    new() { Id = 3, Description = "Property A-102 status changed to Reserved", User = "Rahul Sharma", Type = "Property", Date = DateTime.Now.AddHours(-3) },
                    new() { Id = 4, Description = "200 bags of cement received for Horizon Heights", User = "Vikram Singh", Type = "Material", Date = DateTime.Now.AddHours(-5) },
                    new() { Id = 5, Description = "New user Neha Joshi added as Sales Agent", User = "Admin", Type = "User", Date = DateTime.Now.AddHours(-8) },
                    new() { Id = 6, Description = "Sale of Plot P-12 completed – ₹45 Lakhs", User = "Ravi Kumar", Type = "Sale", Date = DateTime.Now.AddDays(-1) },
                    new() { Id = 7, Description = "Lead follow-up: Arjun Mehta – callback scheduled", User = "Sneha Gupta", Type = "Lead", Date = DateTime.Now.AddDays(-1) },
                    new() { Id = 8, Description = "Marble flooring stock updated – 500 sqft added", User = "Vikram Singh", Type = "Material", Date = DateTime.Now.AddDays(-2) },
                }
            };

            // Fetch Property Status Data for Pie Chart
            var clsHouseForPie = new Real_Estate.Classes.ClsHouse(_connectionString);
            model.PropertyStatusData = clsHouseForPie.GetPropertyStatusData(SessionCompanyId, SessionProjectId);

            // Fetch Sales Overview Data for Bar Chart
            var clsOrderForSales = new Real_Estate.Classes.ClsBookingOrder(_connectionString);
            model.SalesOverviewData = clsOrderForSales.GetMonthlySalesData(SessionCompanyId, SessionProjectId);

            // Fetch Todos
            var clsTodo = new Real_Estate.Classes.ClsTodo(_configuration.GetConnectionString("DefaultConnection") ?? "");
            model.Todos = clsTodo.GetAllTodos(1); // Using hardcoded userId 1 for now like in TodoController
            model.Priorities = clsTodo.GetAllPriorityTypes();

            return View(model);
        }
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}
