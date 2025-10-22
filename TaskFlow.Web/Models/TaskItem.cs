using System.ComponentModel.DataAnnotations;

namespace TaskFlow.Web.Models
{
    public class TaskItem
    {
        public int Id { get; set; }
        [Required] public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        [Required] public string Status { get; set; } = "Pending";
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public string? AssignedToId { get; set; }
        public AppUser? AssignedTo { get; set; }
        public int ProjectId { get; set; }
        public Project? Project { get; set; }
        public string? GithubLink { get; set; }
        public string? SubmissionDescription { get; set; }
        public string? ModeratorComment { get; set; }
        public string? ReviewedById { get; set; }
        public AppUser? ReviewedBy { get; set; }
        public string? SubmittedById { get; set; }
        public AppUser? SubmittedBy { get; set; }
        public string? ReferenceLink { get; set; }
        public string? AttachmentPath { get; set; }
        public ICollection<SubmissionFile> SubmissionFiles { get; set; } = new List<SubmissionFile>();

    }
    public class SubmissionFile
    {
        public int Id { get; set; }
        public string FileName { get; set; } = string.Empty;
        public int TaskItemId { get; set; }
        public TaskItem TaskItem { get; set; } = null!;
    }
}