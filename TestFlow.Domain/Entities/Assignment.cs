using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TestFlow.Domain.Enums;

namespace TestFlow.Domain.Entities
{
    public class Assignment
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public ProgrammingLanguage Language { get; set; }
        public DateTime Deadline { get; set; }

        public ICollection<Submission> Submissions { get; set; } = new List<Submission>();
        public AssignmentTest? AssignmentTest { get; set; }

        public int? TeacherUserId { get; set; }
        public User? TeacherUser { get; set; }
        public string? TeacherName { get; set; }

        public Department? TargetDepartment { get; set; }
        public GradeLevel? TargetGradeLevel { get; set; }
    }
}
