using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TestFlow.Application.DTOs.Submission
{
    public class SubmissionListItemDto
    {
        public int Id { get; set; }
        public int AssignmentId { get; set; }
        public string StudentName { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public DateTime? UploadedAt { get; set; }
        public string? ResultJson { get; set; }
    }
}

