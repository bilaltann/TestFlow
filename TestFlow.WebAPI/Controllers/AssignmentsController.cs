using Microsoft.AspNetCore.Mvc;
using TestFlow.Application.Services;
using TestFlow.Application.DTOs;
using TestFlow.Domain.Entities;
using TestFlow.Infrastructure.Persistence;
using TestFlow.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using TestFlow.Application.DTOs.Dolos;
using TestFlow.Domain.Enums;

namespace TestFlow.WebAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AssignmentsController : ControllerBase
    {
        private readonly IAssignmentTestService _assignmentTestService;
        private readonly IAssignmentRepository _assignmentRepository;
        private readonly ISubmissionRepository _submissionRepository;
        private readonly IDolosSimilarityService _dolosSimilarityService;
        private readonly IAlgorithmComparisonAnalyzer _algorithmComparisonAnalyzer;
        private readonly TestFlowDbContext _dbContext;
        private readonly ILogger<AssignmentsController> _logger;

        public AssignmentsController(IAssignmentTestService assignmentTestService, IAssignmentRepository assignmentRepository,
            ISubmissionRepository submissionRepository, IDolosSimilarityService dolosSimilarityService, 
            IAlgorithmComparisonAnalyzer algorithmComparisonAnalyzer, TestFlowDbContext dbContext, ILogger<AssignmentsController> logger)
        {
            _assignmentTestService = assignmentTestService;
            _assignmentRepository = assignmentRepository;
            _submissionRepository = submissionRepository;
            _dolosSimilarityService = dolosSimilarityService;
            _algorithmComparisonAnalyzer = algorithmComparisonAnalyzer;
            _dbContext = dbContext;
            _logger = logger;
        }

        [HttpGet]
        [Authorize]
        public async Task<ActionResult<IEnumerable<AssignmentListItemDto>>> GetAll()
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            int userId = int.Parse(userIdStr!);
            
            var user = await _dbContext.Users.FindAsync(userId);
            if (user == null) return Unauthorized();

            var assignments = await _assignmentRepository.GetAllAsync();

            if (user.Status == UserStatus.Student)
            {
                assignments = assignments.Where(a => 
                    (a.TargetDepartment == null || a.TargetDepartment == user.Department) &&
                    a.TargetGradeLevel == user.GradeLevel
                ).ToList();
            }
            else if (user.Status == UserStatus.Teacher)
            {
                assignments = assignments.Where(a => a.TeacherUserId == userId).ToList();
            }

            var dto = assignments
                .Select(a => new AssignmentListItemDto
                {
                    Id = a.Id,
                    Title = a.Title,
                    Description = a.Description,
                    Language = a.Language,
                    Deadline = a.Deadline,
                    TestCode = a.AssignmentTest?.TestCode,
                    TargetDepartment = a.TargetDepartment,
                    TargetGradeLevel = a.TargetGradeLevel,
                    TeacherName = a.TeacherName
                })
                .ToList();

            return Ok(dto);
        }

        [HttpGet("{id}/test")]
        public async Task<IActionResult> GetTest(int id)
        {
            var testCode = await _assignmentTestService.GetTestCodeByAssignmentIdAsync(id);
            return Ok(new { assignmentId = id, testCode });
        }

        public record UpsertTestRequest(string TestCode);

        [HttpPut("{id}/test")]
        public async Task<IActionResult> UpsertTest(int id, [FromBody] UpsertTestRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.TestCode))
                return BadRequest(new { message = "TestCode boş olamaz." });

            await _assignmentTestService.UpdateTestCodeAsync(id, request.TestCode);
            return Ok(new { assignmentId = id, message = "Test kodu kaydedildi." });
        }

        [HttpPost]
        [Authorize(Roles = "Teacher,Admin")]
        public async Task<IActionResult> Create([FromBody] CreateAssignmentRequest request)
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            int userId = int.Parse(userIdStr!);
            
            var user = await _dbContext.Users.FindAsync(userId);
            if (user == null) return Unauthorized();

            if (user.Status == UserStatus.Teacher && user.Department == null)
                return BadRequest(new { message = "Teacher department is required." });

            if (!Enum.IsDefined(typeof(GradeLevel), request.TargetGradeLevel))
                return BadRequest(new { message = "Target grade level is required and must be valid." });

            var newAssignment = new Assignment
            {
                Title = request.Title,
                Description = request.Description,
                Language = request.Language,
                Deadline = request.Deadline,
                TeacherUserId = user.Id,
                TeacherName = user.Name,
                TargetDepartment = user.Status == UserStatus.Teacher ? user.Department : null,
                TargetGradeLevel = request.TargetGradeLevel
            };

            var id = await _assignmentRepository.AddAsync(newAssignment);

            if (!string.IsNullOrWhiteSpace(request.TestCode))
            {
                await _assignmentTestService.UpdateTestCodeAsync(id, request.TestCode);
            }

            return Ok(new { id, message = "Ödev başarıyla eklendi." });
        }

        [HttpPost("{id}/check-similarity")]
        [Authorize(Roles = "Teacher,Admin")]
        public async Task<IActionResult> CheckSimilarity(int id, CancellationToken cancellationToken)
        {
            // 1. Assignment'ı bul
            var assignment = await _assignmentRepository.GetByIdAsync(id);
            if (assignment == null)
                return NotFound(new { message = "Ödev bulunamadı." });

            // 2. Teslimatları çek
            var submissions = (await _submissionRepository.GetSubmissionsByAssignmentId(id)).ToList();
            _logger.LogInformation($"Assignment {id} için {submissions.Count} teslimat bulundu.");

            if (submissions.Count < 2)
            {
                return BadRequest(new { message = $"Analiz için en az 2 teslimat gereklidir. (Bulunan: {submissions.Count})" });
            }

            // 3. Geçici klasör oluştur ve dosyaları yaz
            var tempDir = Path.Combine(Path.GetTempPath(), $"dolos_assignment_{id}_{Guid.NewGuid():N}");
            Directory.CreateDirectory(tempDir);

            try
            {
                var studentFiles = new List<StudentFileDto>();

                foreach (var sub in submissions)
                {
                    if (string.IsNullOrWhiteSpace(sub.CodeContent))
                        continue;

                    // Öğrenci ID'sini submission'dan al (UserId veya StudentNumber varsa onu kullan)
                    // Yoksa submission Id'sini kullan
                    var studentId = sub.Id.ToString() ?? sub.Id.ToString();
                    var fileName = $"{studentId}.py"; // veya assignment.Language'a göre uzantı belirle

                    var filePath = Path.Combine(tempDir, fileName);
                    await System.IO.File.WriteAllTextAsync(filePath, sub.CodeContent, cancellationToken);

                    studentFiles.Add(new StudentFileDto
                    {
                        StudentId = studentId,
                        FileName = fileName,
                        FilePath = filePath
                    });
                }

                // 4. Dolos analiz isteği oluştur
                var request = new DolosAnalysisRequest
                {
                    Files = studentFiles,
                    Language = "python"// "python", "java", "c" vs.
                };

                // 5. Dolos'u çalıştır
                var result = await _dolosSimilarityService.AnalyzeAsync(request, cancellationToken);

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Benzerlik analizi sırasında hata oluştu");
                return StatusCode(500, new { message = $"Analiz sırasında hata oluştu: {ex.Message}" });
            }
            finally
            {
                // Temizlik (debug için şimdilik kapalı tutabilirsin)
                try
                {
                    if (Directory.Exists(tempDir))
                        Directory.Delete(tempDir, true);
                }
                catch { }
            }
        }
        [HttpPost("{id}/compare-algorithms")]
        [Authorize(Roles = "Teacher,Admin")]
        public async Task<IActionResult> CompareAlgorithms(int id, CancellationToken cancellationToken)
        {
            var assignment = await _assignmentRepository.GetByIdAsync(id);
            if (assignment == null)
                return NotFound(new { message = "Ödev bulunamadı." });

            var submissions = (await _submissionRepository.GetSubmissionsByAssignmentId(id)).ToList();
            _logger.LogInformation($"Assignment {id} için {submissions.Count} teslimat bulundu (Algoritma Karşılaştırması).");

            if (submissions.Count < 2)
            {
                return BadRequest(new { message = $"Analiz için en az 2 teslimat gereklidir. (Bulunan: {submissions.Count})" });
            }

            var tempDir = Path.Combine(Path.GetTempPath(), $"dolos_assignment_comp_{id}_{Guid.NewGuid():N}");
            Directory.CreateDirectory(tempDir);

            try
            {
                var studentFiles = new List<StudentFileDto>();

                foreach (var sub in submissions)
                {
                    if (string.IsNullOrWhiteSpace(sub.CodeContent))
                        continue;

                    var studentId = sub.Id.ToString() ?? sub.Id.ToString();
                    var fileName = $"{studentId}.py";

                    var filePath = Path.Combine(tempDir, fileName);
                    await System.IO.File.WriteAllTextAsync(filePath, sub.CodeContent, cancellationToken);

                    studentFiles.Add(new StudentFileDto
                    {
                        StudentId = studentId,
                        FileName = fileName,
                        FilePath = filePath
                    });
                }

                var request = new DolosAnalysisRequest
                {
                    Files = studentFiles,
                    Language = "python"
                };

                var result = await _algorithmComparisonAnalyzer.CompareAlgorithmsAsync(request, cancellationToken);

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Algoritma karşılaştırma analizi sırasında hata oluştu");
                return StatusCode(500, new { message = $"Analiz sırasında hata oluştu: {ex.Message}" });
            }
            finally
            {
                try
                {
                    if (Directory.Exists(tempDir))
                        Directory.Delete(tempDir, true);
                }
                catch { }
            }
        }
    }
}
