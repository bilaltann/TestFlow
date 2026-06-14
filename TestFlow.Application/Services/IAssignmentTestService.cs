using System.Threading.Tasks;

namespace TestFlow.Application.Services
{
    public interface IAssignmentTestService
    {
        Task<string?> GetTestCodeByAssignmentIdAsync(int assignmentId);
        Task UpdateTestCodeAsync(int assignmentId, string testCode);
    }
}
