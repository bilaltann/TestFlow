using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using TestFlow.Application.Services;
using TestFlow.Domain.Entities;

namespace TestFlow.Infrastructure.Persistence
{
    public class AssignmentRepository:IAssignmentRepository
    {
        private readonly TestFlowDbContext _context; // Context ismin farklı olabilir
        public AssignmentRepository(TestFlowDbContext context)
        {
            _context = context;
        }

        public async Task<int> AddAsync(Assignment assignment)
        {
            _context.Assignments.Add(assignment);
            await _context.SaveChangesAsync();
            return assignment.Id;
        }

        public async Task<IReadOnlyList<Assignment>> GetAllAsync()
        {
            return await _context.Assignments
                .Include(a => a.AssignmentTest)
                .OrderBy(a => a.Id)
                .ToListAsync();
        }

        // ✅ EKLENDİ
        public async Task<Assignment?> GetByIdAsync(int id)
        {
            return await _context.Assignments
                .Include(a => a.AssignmentTest)
                .FirstOrDefaultAsync(a => a.Id == id);
        }
    }
}
