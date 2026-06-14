using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using TestFlow.Application.Services;
using TestFlow.Infrastructure.Persistence;
using TestFlow.Domain.Entities;

namespace TestFlow.WebAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class SubmissionsController : ControllerBase
    {
        private readonly ISubmissionService _submissionService;
        private readonly IHybridAIDetectionService _hybridAIDetectionService;
        private readonly ISubmissionRepository _submissionRepository;
        private readonly IAssignmentRepository _assignmentRepository;
        private readonly TestFlowDbContext _dbContext;

        public SubmissionsController(
            ISubmissionService submissionService, 
            IHybridAIDetectionService hybridAIDetectionService,
            ISubmissionRepository submissionRepository,
            IAssignmentRepository assignmentRepository,
            TestFlowDbContext dbContext)
        {
            _submissionService = submissionService;
            _hybridAIDetectionService = hybridAIDetectionService;
            _submissionRepository = submissionRepository;
            _assignmentRepository = assignmentRepository;
            _dbContext = dbContext;
        }

        private bool IsStudentAllowedForAssignment(Assignment assignment, User user)
        {
            return (assignment.TargetDepartment == null || assignment.TargetDepartment == user.Department) &&
                   (assignment.TargetGradeLevel == null || assignment.TargetGradeLevel == user.GradeLevel);
        }

        [HttpPost("run")]
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> Run([FromBody] SubmissionRequest request)
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            int userId = int.Parse(userIdStr!);
            
            var user = await _dbContext.Users.FindAsync(userId);
            if (user == null) return Unauthorized();

            var assignment = await _assignmentRepository.GetByIdAsync(request.AssignmentId);
            if (assignment == null) return NotFound(new { success = false, message = "Ödev bulunamadı." });

            if (!IsStudentAllowedForAssignment(assignment, user))
            {
                return StatusCode(403, new { success = false, message = "Bu ödev sizin bölüm/sınıf grubunuza atanmadı." });
            }

            try
            {
                var resultJson = await _submissionService.RunCodeWithoutSavingAsync(request.AssignmentId, request.Code);
                return Ok(new { success = true, resultJson = resultJson, message = "Kod çalıştırıldı, ancak teslim edilmedi." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Test çalıştırılırken hata oluştu.", error = ex.Message });
            }
        }

        [HttpPost]
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> Submit([FromBody] SubmissionRequest request)
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            int userId = int.Parse(userIdStr!);
            
            var user = await _dbContext.Users.FindAsync(userId);
            if (user == null) return Unauthorized();

            var assignment = await _assignmentRepository.GetByIdAsync(request.AssignmentId);
            if (assignment == null) return NotFound(new { message = "Ödev bulunamadı." });

            if (!IsStudentAllowedForAssignment(assignment, user))
            {
                return StatusCode(403, new { message = "Bu ödev sizin bölüm/sınıf grubunuza atanmadı." });
            }

            // Daha önce gönderilip gönderilmediğini kontrol et
            var hasSubmitted = await _submissionRepository.HasUserSubmittedAsync(request.AssignmentId, userId);
            if (hasSubmitted)
            {
                return BadRequest(new { message = "Bu ödevi daha önce teslim ettiniz. Tekrar gönderim yapamazsınız." });
            }

            // Son teslim tarihi kontrolü
            if (DateTime.UtcNow > assignment.Deadline)
            {
                return BadRequest(new { message = "Bu ödevin son teslim tarihi geçmiştir. Gönderim yapamazsınız." });
            }

            var studentName = User.FindFirstValue(ClaimTypes.Name) ?? request.StudentName; // Fallback for backward compatibility if needed, but token takes precedence

            // Ödevi sisteme dahil et ve işlem sürecini başlat
            var submissionId = await _submissionService.SubmitCodeAsync(
                request.AssignmentId,
                studentName,
                request.Code,
                userId);

            return Ok(new { SubmissionId = submissionId, Message = "Kod başarıyla alındı, test süreci başladı." });
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var list = await _submissionService.GetAllSubmissionsAsync();
            return Ok(list);
        }

        [HttpGet("{id}/status")]
        public async Task<IActionResult> GetStatus(int id)
        {
            // Notlarında belirttiğin "durum kontrolü" burası
            var dto = await _submissionService.GetStatusAsync(id);
            return Ok(dto);
        }

        // SubmissionsController.cs içine ekle
        [HttpPost("{id}/retest")]
        public async Task<IActionResult> Retest(int id)
        {
            var result = await _submissionService.RunManualTestAsync(id);

            if (result.Contains("Teslimat bulunamadı"))
                return NotFound(result);

            return Ok(new { submissionId = id, details = result });
        }

        [HttpPost("{id}/detect-ai")]
        [Authorize(Roles = "Teacher,Admin")]
        public async Task<IActionResult> DetectAi(int id, CancellationToken cancellationToken)
        {
            try
            {
                var submission = await _submissionRepository.GetByIdAsync(id);
                if (submission == null)
                    return NotFound(new { message = "Teslimat bulunamadı." });

                if (string.IsNullOrWhiteSpace(submission.CodeContent))
                    return BadRequest(new { message = "Kod içeriği boş." });

                var result = await _hybridAIDetectionService.DetectAsync(submission.CodeContent);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = $"AI tespiti sırasında hata oluştu: {ex.Message}" });
            }
        }

        public record SubmissionRequest(int AssignmentId, string StudentName, string Code);
    }
}
