using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Web.Models;
using TaskFlow.Web.Data;
using System.Security.Claims;

namespace TaskFlow.Web.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly AppDbContext _context;

        public HomeController(ILogger<HomeController> logger, AppDbContext context)
        {
            _logger = logger;
            _context = context;
        }

        [AllowAnonymous]
        public IActionResult Index()
        {
            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                if (User.IsInRole("Admin") || User.IsInRole("Moderator"))
                    return View("IndexAdmin");
                if (User.IsInRole("User"))
                    return RedirectToAction("Dashboard", "Home");
            }
            return View("Landing");
        }
        [Authorize]
        public async Task<IActionResult> Dashboard()
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var userTasks = await _context.Items
                .Include(t => t.Project)
                .Include(t => t.ReviewedBy)
                .Where(t => t.SubmittedById == currentUserId)
                .OrderByDescending(t => t.CreatedAt)
                .ToListAsync();

            return View(userTasks);
        }

        [AllowAnonymous]
        public IActionResult Privacy() => View();

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error() =>
            View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}