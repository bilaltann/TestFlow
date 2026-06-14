using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TestFlow.Domain.Enums;

namespace TestFlow.Domain.Entities
{
    public class Submission
    {
        public int Id { get; set; }
        public int AssignmentId { get; set; }
        public string StudentName { get; set; } = string.Empty;
        public string? CodePath { get; set; } = string.Empty; // Yüklenen .py dosyasının yolu

        public string CodeContent { get; set; } = string.Empty;
        public SubmissionStatus Status { get; set; } = SubmissionStatus.Pending;
        public DateTime? UploadedAt { get; set; } = DateTime.UtcNow;

        // Notlarındaki "sıralama" için performans verileri
        public long? ExecutionTimeMs { get; set; } // Milisaniye cinsinden
        public double? MemoryUsageMb { get; set; } // MB cinsinden

        public Assignment? Assignment { get; set; }
        public string? ResultJson { get; set; }

        public int? StudentUserId { get; set; }
        public User? StudentUser { get; set; }
    }
}
