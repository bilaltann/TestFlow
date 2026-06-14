using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TestFlow.Domain.Entities
{
    public class AssignmentTest
    {
        public int Id { get; set; }
        public int AssignmentId { get; set; }
        public string TestCode { get; set; } = string.Empty;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        public Assignment? Assignment { get; set; }
    }
}

