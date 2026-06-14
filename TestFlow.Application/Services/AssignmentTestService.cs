using System.Threading.Tasks;

namespace TestFlow.Application.Services
{
    public class AssignmentTestService : IAssignmentTestService
    {
        private readonly IAssignmentTestRepository _assignmentTestRepository;

        public AssignmentTestService(IAssignmentTestRepository assignmentTestRepository)
        {
            _assignmentTestRepository = assignmentTestRepository;
        }

        public async Task<string?> GetTestCodeByAssignmentIdAsync(int assignmentId)
        {
            return await _assignmentTestRepository.GetTestCodeByAssignmentIdAsync(assignmentId);
        }

        public async Task UpdateTestCodeAsync(int assignmentId, string testCode)
        {
            await _assignmentTestRepository.UpsertTestCodeAsync(assignmentId, testCode);
        }
    }
}
