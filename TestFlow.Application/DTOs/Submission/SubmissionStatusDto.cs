using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TestFlow.Application.DTOs.Submission
{
    public class SubmissionStatusDto
    {
        public int SubmissionId { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? ResultJson { get; set; }
    }
}

