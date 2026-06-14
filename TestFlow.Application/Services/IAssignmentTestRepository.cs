using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TestFlow.Application.Services
{
    public interface IAssignmentTestRepository
    {
        Task<string?> GetTestCodeByAssignmentIdAsync(int assignmentId);
        Task UpsertTestCodeAsync(int assignmentId, string testCode);

    }
}

