using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TestFlow.Domain.Entities;

namespace TestFlow.Application.Services
{
    public interface IAssignmentRepository
    {
        Task<int> AddAsync(Assignment assignment);
        Task<IReadOnlyList<Assignment>> GetAllAsync();
        Task<Assignment?> GetByIdAsync(int id);


    }
}
