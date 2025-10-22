using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;


namespace TaskFlow.Web.Models
{
    public class Project
    {
        public int Id { get; set; }
        [Required] public string Name { get; set; }
        public string Description { get; set; }
        public ICollection<TaskItem> Task { get; set; } = new List<TaskItem>();
    }
}