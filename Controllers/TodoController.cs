using Microsoft.AspNetCore.Mvc;
using Real_Estate.Classes;
using Real_Estate.Models;

namespace Real_Estate.Controllers
{
    public class TodoController : Controller
    {
        private readonly ClsTodo _clsTodo;
        private readonly int _currentUserId = 1; // Assuming a fixed user ID for now, replace with actual authentication logic

        public TodoController(IConfiguration configuration)
        {
            string connectionString = configuration.GetConnectionString("DefaultConnection") ?? "";
            _clsTodo = new ClsTodo(connectionString);
        }

        public IActionResult Index()
        {
            // You can replace _currentUserId with User.FindFirst("UserId")?.Value if using authentication
            var todos = _clsTodo.GetAllTodos(); // Pass _currentUserId if you want user-specific todos
            ViewBag.Priorities = _clsTodo.GetAllPriorityTypes();
            return View(todos);
        }

        [HttpPost]
        public IActionResult SaveTodo(TodoListModel model)
        {
            // If UserId is not set from the form, set it here
            if (model.UserId == null || model.UserId == 0)
            {
                model.UserId = _currentUserId;
            }

            var response = _clsTodo.SaveTodo(model);
            return Json(response);
        }

        [HttpPost]
        public IActionResult ToggleStatus(int id, bool isCompleted)
        {
            var response = _clsTodo.ToggleTodoCompletion(id, isCompleted);
            return Json(response);
        }

        [HttpPost]
        public IActionResult DeleteTodo(int id)
        {
            var response = _clsTodo.DeleteTodo(id);
            return Json(response);
        }
    }
}
