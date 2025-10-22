using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Web.Data;
using TaskFlow.Web.Models;
using Microsoft.AspNetCore.Identity;

namespace TaskFlow.Web.Controllers
{
    [Authorize]
    public class TasksController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _env;
        private readonly UserManager<AppUser> _userManager;

        public TasksController(AppDbContext context, IWebHostEnvironment env, UserManager<AppUser> userManager)
        {
            _context = context;
            _env = env;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var tasks = await _context.Items
                .Include(t => t.AssignedTo)
                .Include(t => t.Project)
                .ToListAsync();

            ViewData["Projects"] = await _context.Projects.ToListAsync();
            return View(tasks);
        }

        [Authorize]
        public async Task<IActionResult> Details(int id)
        {
            var task = await _context.Items
                .Include(t => t.Project)
                .Include(t => t.SubmittedBy)
                .Include(t => t.AssignedTo)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (task == null)
                return NotFound();

            var currentUserId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            var isAdminOrManager = User.IsInRole("Admin") || User.IsInRole("Moderator");
            if (task.AssignedToId != null && task.AssignedToId != currentUserId && !isAdminOrManager)
            {
                return Forbid();
            }

            return View(task);
        }
        public async Task<IActionResult> MyTasks(int? projectId, DateTime? fromDate, DateTime? toDate)
        {
            var currentUserId = _userManager.GetUserId(User);

            var query = _context.Items
                .Include(t => t.AssignedTo)
                .Include(t => t.Project)
                .Include(t => t.SubmittedBy)
                .Where(t => (t.AssignedToId == null || t.AssignedToId == currentUserId) && t.Status != "Implemented")
                .AsQueryable();

            if (projectId.HasValue)
                query = query.Where(t => t.ProjectId == projectId.Value);

            if (fromDate.HasValue)
                query = query.Where(t => t.CreatedAt >= fromDate.Value);

            if (toDate.HasValue)
                query = query.Where(t => t.CreatedAt <= toDate.Value);

            var tasks = await query.OrderByDescending(t => t.CreatedAt).ToListAsync();

            ViewData["Projects"] = await _context.Projects.ToListAsync();
            return View(tasks);
        }
        public async Task<IActionResult> Submit(int id)
        {
            var task = await _context.Items
                .Include(t => t.AssignedTo)
                .Include(t => t.Project)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (task == null)
                return NotFound();

            var currentUserId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

            if (task.AssignedToId != null && task.AssignedToId != currentUserId)
                return Forbid();

            var model = new TaskSubmissionViewModel
            {
                TaskId = task.Id
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Submit(TaskSubmissionViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var task = await _context.Items
                .Include(t => t.SubmissionFiles)
                .FirstOrDefaultAsync(t => t.Id == model.TaskId);

            if (task == null) return NotFound();

            var currentUserId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

            if (task.AssignedToId != null && task.AssignedToId != currentUserId)
                return Forbid();

            task.SubmittedById = currentUserId;
            if (task.Status == "Rejected")
            {
                task.ModeratorComment = null;
                task.ReviewedById = null;
                task.GithubLink = null;
                task.SubmissionDescription = null;
            }

            if (task.SubmissionFiles.Any())
            {
                var folder = Path.Combine(_env.WebRootPath, "submissions", task.Id.ToString());
                foreach (var f in task.SubmissionFiles)
                {
                    var path = Path.Combine(folder, f.FileName);
                    if (System.IO.File.Exists(path))
                        System.IO.File.Delete(path);
                }

                task.SubmissionFiles.Clear();
            }

            if (model.Files != null && model.Files.Count > 0)
            {
                var folder = Path.Combine(_env.WebRootPath, "submissions", task.Id.ToString());
                Directory.CreateDirectory(folder);

                foreach (var f in model.Files)
                {
                    var filePath = Path.Combine(folder, f.FileName);
                    using var stream = new FileStream(filePath, FileMode.Create);
                    await f.CopyToAsync(stream);

                    task.SubmissionFiles.Add(new SubmissionFile
                    {
                        FileName = f.FileName,
                        TaskItem = task
                    });
                }
            }
            task.GithubLink = model.GithubLink;
            task.SubmissionDescription = model.SubmissionDescription;
            task.Status = "Submitted";

            _context.Update(task);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Task submitted successfully!";
            return RedirectToAction("Dashboard", "Home");
        }
    }
}