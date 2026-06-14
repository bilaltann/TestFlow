using Microsoft.AspNetCore.Mvc;
using TestFlow.Application.DTOs.Dolos;
using TestFlow.Application.Services;

namespace TestFlow.WebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DolosController : ControllerBase
{
    private readonly IDolosSimilarityService _dolosService;

    public DolosController(IDolosSimilarityService dolosService)
    {
        _dolosService = dolosService;
    }

    /// <summary>
    /// System health check - Docker and Dolos image status
    /// </summary>
    [HttpGet("health")]
    public async Task<IActionResult> HealthCheck()
    {
        var (dockerAvailable, dockerMessage) = await _dolosService.CheckDockerAsync();
        var (imageAvailable, imageMessage) = dockerAvailable 
            ? await _dolosService.CheckDolosImageAsync() 
            : (false, "Docker is not running, image check skipped.");

        return Ok(new
        {
            Docker = new { IsAvailable = dockerAvailable, Message = dockerMessage },
            DolosImage = new { IsAvailable = imageAvailable, Message = imageMessage },
            OverallReady = dockerAvailable && imageAvailable
        });
    }

    /// <summary>
    /// Perform similarity analysis on uploaded files
    /// </summary>
    [HttpPost("analyze")]
    [RequestSizeLimit(50_000_000)]
    public async Task<IActionResult> Analyze(
        [FromForm] List<IFormFile> files,
        [FromForm] string language = "python",
        CancellationToken cancellationToken = default)
    {
        if (files == null || files.Count < 2)
        {
            return BadRequest(new { Error = "At least 2 files are required." });
        }

        var tempDir = Path.Combine(Path.GetTempPath(), $"dolos_upload_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);

        try
        {
            var studentFiles = new List<StudentFileDto>();

            foreach (var file in files)
            {
                var filePath = Path.Combine(tempDir, file.FileName);
                var dirName = Path.GetDirectoryName(filePath);
                if (dirName != null) Directory.CreateDirectory(dirName);

                await using var stream = new FileStream(filePath, FileMode.Create);
                await file.CopyToAsync(stream, cancellationToken);

                var studentId = Path.GetFileNameWithoutExtension(file.FileName);


                studentFiles.Add(new StudentFileDto
                {
                    StudentId = studentId,
                    FileName = file.FileName,
                    FilePath = filePath
                });
            }

            var request = new DolosAnalysisRequest
            {
                Files = studentFiles,
                Language = language
            };

            var result = await _dolosService.AnalyzeAsync(request, cancellationToken);
            return Ok(result);
        }
        finally
        {
            try { if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true); } catch { }
        }
    }
}
