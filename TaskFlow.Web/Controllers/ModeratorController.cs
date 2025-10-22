using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Web.Data;
using TaskFlow.Web.Models;

namespace TaskFlow.Web.Controllers
{
    [Authorize(Roles = "Moderator")]
    public class ModeratorController : Controller
    {
        private readonly AppDbContext _context;

        public ModeratorController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> ReviewSubmissions()
        {
            var submittedTasks = await _context.Items
                .Include(t => t.AssignedTo)
                .Include(t => t.Project)
                .Include(t => t.SubmittedBy)
                .Where(t => t.Status == "Submitted")
                .ToListAsync();
            return View(submittedTasks);
        }

        [HttpGet]
        public async Task<IActionResult> SubmissionDetails(int id)
        {
            var task = await _context.Items
                .Include(t => t.SubmittedBy)
                .Include(t => t.Project)
                .Include(t => t.SubmissionFiles)

                .FirstOrDefaultAsync(t => t.Id == id);

            if (task == null) return NotFound();

            return PartialView("SubmissionDetailsPartial", task);
        }

        [HttpPost]
        public async Task<IActionResult> Review(int id, string actionType, string comment)
        {
            var task = await _context.Items.FindAsync(id);
            if (task == null) return Json(new { success = false });

            if (actionType == "Accept")
            {
                task.Status = "Implemented";
            }
            else if (actionType == "Reject")
            {
                task.Status = "Rejected";
                task.ModeratorComment = comment;
            }
            var moderatorId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            task.ReviewedById = moderatorId;
            await _context.SaveChangesAsync();
            return Json(new { success = true });
        }
    }
}