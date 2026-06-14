using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Text.RegularExpressions;
using TestFlow.Domain.Entities;
using TestFlow.Domain.Enums;
using TestFlow.Application.DTOs.Submission;

namespace TestFlow.Application.Services
{
    public class SubmissionService : ISubmissionService
    {
        private readonly ISubmissionRepository _repository;
        private readonly ICodeExecutionService _codeExecutionService;
        private readonly IAssignmentTestRepository _assignmentTestRepository;

        public SubmissionService(
            ISubmissionRepository repository,
            ICodeExecutionService codeExecutionService,
            IAssignmentTestRepository assignmentTestRepository)
        {
            _repository = repository;
            _codeExecutionService = codeExecutionService;
            _assignmentTestRepository = assignmentTestRepository;
        }

        public async Task<int> SubmitCodeAsync(int assignmentId, string studentName, string code, int? studentUserId = null)
        {
            var submission = new Submission
            {
                AssignmentId = assignmentId,
                StudentName = studentName,
                CodeContent = code,
                StudentUserId = studentUserId,
                Status = SubmissionStatus.Pending,
                UploadedAt = DateTime.UtcNow
            };

            var id = await _repository.AddAsync(submission);
            await StartTestProcess(id);
            return id;
        }

        public async Task<SubmissionStatusDto> GetStatusAsync(int submissionId)
        {
            var submission = await _repository.GetByIdAsync(submissionId);

            if (submission == null)
            {
                return new SubmissionStatusDto
                {
                    SubmissionId = submissionId,
                    Status = "Not Found",
                    ResultJson = null
                };
            }

            return new SubmissionStatusDto
            {
                SubmissionId = submissionId,
                Status = submission.Status.ToString(),
                ResultJson = submission.ResultJson
            };
        }

        public async Task<IReadOnlyList<SubmissionListItemDto>> GetAllSubmissionsAsync()
        {
            var items = await _repository.GetAllAsync();

            return items
                .Select(s => new SubmissionListItemDto
                {
                    Id = s.Id,
                    AssignmentId = s.AssignmentId,
                    StudentName = s.StudentName,
                    Status = s.Status.ToString(),
                    UploadedAt = s.UploadedAt,
                    ResultJson = s.ResultJson
                })
                .ToList();
        }

        // ★ Merkezi parse metodu — hem StartTestProcess hem RunManualTestAsync kullanır
        private (int total, int failures, int errors, string combinedOutput) ParsePistonOutput(string pistonRawResponse)
        {
            using var doc = JsonDocument.Parse(pistonRawResponse);
            var runElement = doc.RootElement.GetProperty("run");

            var stdout = runElement.GetProperty("stdout").GetString() ?? string.Empty;
            var stderr = runElement.GetProperty("stderr").GetString() ?? string.Empty;
            var output = runElement.GetProperty("output").GetString() ?? string.Empty;

            // unittest sonuçları Piston'da stderr'e yazılır!
            // Tüm çıktıyı birleştirip arama yapıyoruz
            var combined = DeduplicateOutput(output + "\n" + stderr + "\n" + stdout);
            

            int totalTests = 0;
            int failures = 0;
            int errors = 0;

            // "Ran 6 tests in 0.001s"
            var ranMatch = Regex.Match(combined, @"Ran\s+(\d+)\s+tests?");
            if (ranMatch.Success && int.TryParse(ranMatch.Groups[1].Value, out var parsedTotal))
                totalTests = parsedTotal;

            // "FAILED (failures=2, errors=1)" veya "FAILED (failures=2)"
            var failMatch = Regex.Match(combined, @"failures=(\d+)");
            if (failMatch.Success && int.TryParse(failMatch.Groups[1].Value, out var parsedFailures))
                failures = parsedFailures;

            var errMatch = Regex.Match(combined, @"errors=(\d+)");
            if (errMatch.Success && int.TryParse(errMatch.Groups[1].Value, out var parsedErrors))
                errors = parsedErrors;

            return (totalTests, failures, errors, combined);
        }

        private string BuildResultJson(int total, int failures, int errors, string combinedOutput)
        {
            int passed = total - failures - errors;
            var result = new
            {
                Total = total,
                Passed = passed,
                Failed = failures,
                Errors = errors,
                Message = $"{total} testten {passed} tanesi geçti, {failures} tanesinden kaldı, {errors} hata oluştu.",
                FullOutput = combinedOutput
            };
            return JsonSerializer.Serialize(result);
        }

        public async Task<string> RunCodeWithoutSavingAsync(int assignmentId, string code)
        {
            var testCode = await _assignmentTestRepository.GetTestCodeByAssignmentIdAsync(assignmentId);
            if (string.IsNullOrWhiteSpace(testCode))
            {
                return BuildResultJson(0, 0, 1, "Hata: Bu ödev için test kodu bulunamadı.");
            }

            try
            {
                var pistonRawResponse = await _codeExecutionService.ExecutePythonAsync(code, testCode);
                var (total, failures, errors, combined) = ParsePistonOutput(pistonRawResponse);
                return BuildResultJson(total, failures, errors, combined);
            }
            catch (Exception ex)
            {
                return BuildResultJson(0, 0, 1, $"Test hatası: {ex.Message}");
            }
        }

        public async Task<string> RunManualTestAsync(int submissionId)
        {
            var submission = await _repository.GetByIdAsync(submissionId);
            if (submission == null) return "Teslimat bulunamadı.";

            var testCode = await _assignmentTestRepository.GetTestCodeByAssignmentIdAsync(submission.AssignmentId);
            if (string.IsNullOrWhiteSpace(testCode))
            {
                submission.Status = SubmissionStatus.Failed;
                submission.ResultJson = "Hata: Bu ödev için test kodu bulunamadı.";
                await _repository.UpdateAsync(submission);
                return submission.ResultJson;
            }

            try
            {
                var pistonRawResponse = await _codeExecutionService.ExecutePythonAsync(submission.CodeContent, testCode);

                var (total, failures, errors, combined) = ParsePistonOutput(pistonRawResponse);

                submission.ResultJson = BuildResultJson(total, failures, errors, combined);

                // Başarı: en az 1 test çalıştı, hiç failure/error yok
                submission.Status = (total > 0 && failures == 0 && errors == 0)
                    ? SubmissionStatus.Completed
                    : SubmissionStatus.Failed;

                await _repository.UpdateAsync(submission);
                return submission.ResultJson; // Frontend'e temiz JSON dön
            }
            catch (Exception ex)
            {
                return $"Test hatası: {ex.Message}";
            }
        }

        public async Task StartTestProcess(int submissionId)
        {
            await Task.Delay(500);

            var submission = await _repository.GetByIdAsync(submissionId);
            if (submission == null) return;

            var testCode = await _assignmentTestRepository.GetTestCodeByAssignmentIdAsync(submission.AssignmentId);
            if (string.IsNullOrWhiteSpace(testCode))
            {
                submission.Status = SubmissionStatus.Failed;
                submission.ResultJson = "Hata: Bu ödev için test kodu bulunamadı.";
                await _repository.UpdateAsync(submission);
                return;
            }

            try
            {
                var pistonRawResponse = await _codeExecutionService.ExecutePythonAsync(submission.CodeContent, testCode);

                var (total, failures, errors, combined) = ParsePistonOutput(pistonRawResponse);

                submission.ResultJson = BuildResultJson(total, failures, errors, combined);

                submission.Status = (total > 0 && failures == 0 && errors == 0)
                    ? SubmissionStatus.Completed
                    : SubmissionStatus.Failed;
            }
            catch (Exception ex)
            {
                submission.Status = SubmissionStatus.Failed;
                submission.ResultJson = $"Hata: {ex.Message}";
            }

            await _repository.UpdateAsync(submission);
        }

        private string DeduplicateOutput(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return raw;

            // "Ran X tests" satırından sonra gelen ilk tam bloğu bul
            // Örnek: "Ran 6 tests in 0.000s\n\nFAILED (failures=3)\nTEST_PASSED\n2\n53\n997\n"
            // Piston bunu iki kez yazıyor — ilk bloğun sonunu bulup keseceğiz

            var lines = raw.Split('\n');
            int cutIndex = -1;

            for (int i = 0; i < lines.Length; i++)
            {
                // "Ran X tests" satırını bul
                if (Regex.IsMatch(lines[i], @"Ran\s+\d+\s+tests?"))
                {
                    // Bu satırdan sonra "OK" veya "FAILED..." satırı gelir
                    // Ondan sonra TEST_PASSED ve stdout çıktıları gelir
                    // Bir sonraki "Ran X tests" veya sembol satırına kadar kes
                    for (int j = i + 1; j < lines.Length; j++)
                    {
                        // İkinci bloğun başlangıcı: sembol satırı (FFF... veya ..F. gibi)
                        if (Regex.IsMatch(lines[j].Trim(), @"^[.FEsx]+$") && lines[j].Trim().Length > 0)
                        {
                            cutIndex = j;
                            break;
                        }
                        // Ya da ikinci "Ran X tests" satırı
                        if (Regex.IsMatch(lines[j], @"Ran\s+\d+\s+tests?"))
                        {
                            cutIndex = j;
                            break;
                        }
                    }
                    break;
                }
            }

            if (cutIndex > 0)
            {
                // cutIndex'e kadar olan kısmı al, sondaki boş satırları temizle
                return string.Join("\n", lines.Take(cutIndex)).TrimEnd() + "\n";
            }

            return raw;
        }
    }
}