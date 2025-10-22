using Microsoft.AspNetCore.Http;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace TaskFlow.Web.Models
{
    public class TaskSubmissionViewModel
    {
        public int TaskId { get; set; }

        [Display(Name = "Submission Description")]
        public string? SubmissionDescription { get; set; }

        [Display(Name = "Upload Files")]
        public List<IFormFile>? Files { get; set; }

        [Display(Name = "GitHub Repository URL")]
        [Url(ErrorMessage = "Please enter a valid URL.")]
        public string? GithubLink { get; set; }
    }
}