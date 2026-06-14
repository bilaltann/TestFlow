using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TestFlow.Domain.Entities;

namespace TestFlow.Application.Services
{
    public interface ISubmissionRepository
    {
        Task<int> AddAsync(Submission submission);
        Task<Submission?> GetByIdAsync(int id);
        Task UpdateAsync(Submission submission);
        Task<List<Submission>> GetAllAsync();
        Task<List<Submission>> GetSubmissionsByAssignmentId(int assignmentId);
        Task<bool> HasUserSubmittedAsync(int assignmentId, int userId);
    }
}
