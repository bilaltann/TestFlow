using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TestFlow.Application.DTOs.Submission;

namespace TestFlow.Application.Services
{
    public interface ISubmissionService
    {
        // Öğrenci kodu gönderdiğinde tetiklenir
        Task<int> SubmitCodeAsync(int assignmentId, string studentName, string code, int? studentUserId = null);

        // Testin durumunu ve saklanan sonucu kontrol etmek için
        Task<SubmissionStatusDto> GetStatusAsync(int submissionId);
        Task<IReadOnlyList<SubmissionListItemDto>> GetAllSubmissionsAsync();
        // ISubmissionService.cs içine ekle
        Task<string> RunCodeWithoutSavingAsync(int assignmentId, string code);
        Task<string> RunManualTestAsync(int submissionId);
        Task StartTestProcess(int submissionId);
    }
}
