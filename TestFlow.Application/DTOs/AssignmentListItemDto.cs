using System;
using TestFlow.Domain.Enums;

namespace TestFlow.Application.DTOs
{
    public class AssignmentListItemDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public ProgrammingLanguage Language { get; set; }
        public DateTime Deadline { get; set; }
        public string? TestCode { get; set; }
        public Department? TargetDepartment { get; set; }
        public GradeLevel? TargetGradeLevel { get; set; }
        public string? TeacherName { get; set; }
    }
}

