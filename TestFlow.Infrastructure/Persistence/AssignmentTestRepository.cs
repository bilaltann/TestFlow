using Microsoft.EntityFrameworkCore;
using TestFlow.Application.Services;
using TestFlow.Domain.Entities;

namespace TestFlow.Infrastructure.Persistence
{
    public class AssignmentTestRepository : IAssignmentTestRepository
    {
        private readonly TestFlowDbContext _context;

        public AssignmentTestRepository(TestFlowDbContext context)
        {
            _context = context;
        }

        public async Task<string?> GetTestCodeByAssignmentIdAsync(int assignmentId)
        {
            return await _context.AssignmentTests
                .Where(x => x.AssignmentId == assignmentId)
                .Select(x => x.TestCode)
                .SingleOrDefaultAsync();
        }

        public async Task UpsertTestCodeAsync(int assignmentId, string testCode)
        {
            var existing = await _context.AssignmentTests.SingleOrDefaultAsync(x => x.AssignmentId == assignmentId);

            if (existing == null)
            {
                _context.AssignmentTests.Add(new AssignmentTest
                {
                    AssignmentId = assignmentId,
                    TestCode = testCode,
                    UpdatedAt = DateTime.UtcNow
                });
            }
            else
            {
                existing.TestCode = testCode;
                existing.UpdatedAt = DateTime.UtcNow;
                _context.AssignmentTests.Update(existing);
            }

            await _context.SaveChangesAsync();
        }
    }
}

