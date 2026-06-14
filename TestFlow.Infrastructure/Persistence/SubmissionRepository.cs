using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TestFlow.Application.Services;
using TestFlow.Domain.Entities;

namespace TestFlow.Infrastructure.Persistence
{
    public class SubmissionRepository : ISubmissionRepository
    {
        private readonly TestFlowDbContext _context;
        public SubmissionRepository(TestFlowDbContext context)
        {
            _context = context;
        }

        public async Task<int> AddAsync(Submission submission)
        {
            _context.Submissions.Add(submission);
            await _context.SaveChangesAsync();
            return submission.Id;
        }

        public async Task<Submission?> GetByIdAsync(int id)
        {
            return await _context.Submissions.FindAsync(id);
            
        }

        public async Task UpdateAsync(Submission submission)
        {
            _context.Submissions.Update(submission);
            await _context.SaveChangesAsync();
        }

        public async Task<List<Submission>> GetAllAsync()
        {
            return await _context.Submissions
                .OrderByDescending(s => s.UploadedAt)
                .ToListAsync();
        }

        public async Task<List<Submission>> GetSubmissionsByAssignmentId(int assignmentId)
        {
            return await _context.Submissions
                .Where(s => s.AssignmentId == assignmentId)
                .ToListAsync();
        }

        public async Task<bool> HasUserSubmittedAsync(int assignmentId, int userId)
        {
            return await _context.Submissions
                .AnyAsync(s => s.AssignmentId == assignmentId && s.StudentUserId == userId);
        }
    }
}
