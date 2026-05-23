using Microsoft.AspNetCore.Mvc;
using Real_Estate.Models;

namespace Real_Estate.Controllers
{
    public class MaterialController : Controller
    {
        public IActionResult Index()
        {
            var materials = new List<MaterialViewModel>
            {
                new() { Id = 1, MaterialName = "Cement (OPC 53 Grade)", Quantity = 200, InOut = "In", Date = DateTime.Now.AddDays(-1), Unit = "Bags", Project = "Horizon Heights" },
                new() { Id = 2, MaterialName = "TMT Steel Bars (12mm)", Quantity = 50, InOut = "In", Date = DateTime.Now.AddDays(-1), Unit = "Tonnes", Project = "Skyline Towers" },
                new() { Id = 3, MaterialName = "Red Bricks", Quantity = 5000, InOut = "Out", Date = DateTime.Now.AddDays(-2), Unit = "Pieces", Project = "Green Valley" },
                new() { Id = 4, MaterialName = "Sand (River)", Quantity = 30, InOut = "In", Date = DateTime.Now.AddDays(-2), Unit = "Tonnes", Project = "Horizon Heights" },
                new() { Id = 5, MaterialName = "Marble Flooring", Quantity = 500, InOut = "In", Date = DateTime.Now.AddDays(-3), Unit = "Sq Ft", Project = "Palm Residency" },
                new() { Id = 6, MaterialName = "PVC Pipes (4 inch)", Quantity = 100, InOut = "Out", Date = DateTime.Now.AddDays(-3), Unit = "Pieces", Project = "Skyline Towers" },
                new() { Id = 7, MaterialName = "Electrical Wire (2.5mm)", Quantity = 500, InOut = "In", Date = DateTime.Now.AddDays(-4), Unit = "Meters", Project = "Green Valley" },
                new() { Id = 8, MaterialName = "White Cement", Quantity = 50, InOut = "Out", Date = DateTime.Now.AddDays(-4), Unit = "Bags", Project = "Palm Residency" },
                new() { Id = 9, MaterialName = "Ceramic Tiles", Quantity = 800, InOut = "In", Date = DateTime.Now.AddDays(-5), Unit = "Sq Ft", Project = "Horizon Heights" },
                new() { Id = 10, MaterialName = "Plywood (19mm)", Quantity = 40, InOut = "Out", Date = DateTime.Now.AddDays(-5), Unit = "Sheets", Project = "Skyline Towers" },
            };

            return View(materials);
        }
    }
}
