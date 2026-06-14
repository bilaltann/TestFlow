using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TestFlow.Application.DTOs
{
    public class Summary
    {
        public int passed { get; set; }
        public int total { get; set; }
        public int failed { get; set; }
    }
}
