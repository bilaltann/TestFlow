using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TestFlow.Application.Services
{
    public interface ICodeExecutionService
    {
        // Öğrenci kodunu ve hoca testini alıp Piston'dan dönen JSON sonucunu döner
        Task<string> ExecutePythonAsync(string studentCode, string testCode);
    }
}
