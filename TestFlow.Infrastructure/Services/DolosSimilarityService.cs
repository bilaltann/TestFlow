using System.Diagnostics;
using System.Globalization;
using System.IO.Compression;
using System.Text.RegularExpressions;
using CsvHelper;
using CsvHelper.Configuration;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using TestFlow.Application.DTOs.Dolos;
using TestFlow.Application.Services;

namespace TestFlow.Infrastructure.Services;

public class DolosSimilarityService : IDolosSimilarityService
{
    private readonly ILogger<DolosSimilarityService> _logger;
    private readonly string _baseTempPath;
    private readonly string _dockerImage;
    private readonly int _timeoutSeconds;

    public DolosSimilarityService(
        ILogger<DolosSimilarityService> logger,
        IConfiguration configuration)
    {
        _logger = logger;
        _baseTempPath = configuration.GetValue<string>("Dolos:TempPath") ?? Path.Combine(Path.GetTempPath(), "TestFlowDolos");
        _dockerImage = configuration.GetValue<string>("Dolos:DockerImage") ?? "ghcr.io/dodona-edu/dolos-cli:latest";
        _timeoutSeconds = configuration.GetValue<int>("Dolos:TimeoutSeconds") != 0 ? configuration.GetValue<int>("Dolos:TimeoutSeconds") : 120;
    }

    public async Task<DolosAnalysisResponse> AnalyzeAsync(
        DolosAnalysisRequest request,
        CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        var sessionId = Guid.NewGuid().ToString("N").Substring(0, 8);
        var inputDir = Path.Combine(_baseTempPath, sessionId, "input");
        var outputDir = Path.Combine(_baseTempPath, sessionId, "output");

        try
        {
            // 1. Preparation
            Directory.CreateDirectory(inputDir);
            Directory.CreateDirectory(outputDir);

            _logger.LogInformation("Starting Dolos analysis. Session: {Session}, Files: {Count}, Language: {Lang}",
                sessionId, request.Files.Count, request.Language);

            var fileMapping = new Dictionary<string, string>(); // safeName -> studentId
            foreach (var file in request.Files)
            {
                var safeName = SanitizeFileName(Path.GetFileName(file.FileName));
                var destPath = Path.Combine(inputDir, safeName);
                
                // Ensure unique name if collision occurs
                int counter = 1;
                while (fileMapping.ContainsKey(safeName))
                {
                    var extension = Path.GetExtension(safeName);
                    var nameWithoutExt = Path.GetFileNameWithoutExtension(safeName);
                    safeName = SanitizeFileName($"{nameWithoutExt}_{counter}{extension}");
                    destPath = Path.Combine(inputDir, safeName);
                    counter++;
                }

                File.Copy(file.FilePath, destPath, overwrite: true);
                fileMapping[safeName] = file.StudentId;
                
                _logger.LogDebug("File copied: {Source} -> {Dest}", file.FilePath, safeName);
            }

            // 2. Run Docker
            // Windows path adjustment for Docker volumes
            // 2. Prepare ZIP and Run Docker
            var zipPath = Path.Combine(_baseTempPath, sessionId, "submissions.zip");
            if (File.Exists(zipPath)) File.Delete(zipPath);
            ZipFile.CreateFromDirectory(inputDir, zipPath);

            // Clean output directory as Dolos fails if it already exists
            if (Directory.Exists(outputDir)) Directory.Delete(outputDir, true);
            // DO NOT CreateDirectory here, let Dolos create it inside the mount

            // Map the session root to /data
            var sessionRoot = Path.GetFullPath(Path.Combine(_baseTempPath, sessionId)).Replace("\\", "/");
            
            var arguments = $"run --rm " +
                $"-v \"{sessionRoot}:/data\" " +
                $"{_dockerImage} " +
                $"run -l {request.Language} " +
                $"-f csv " +
                $"-o /data/output " +
                $"/data/submissions.zip";

            _logger.LogDebug("Docker command: docker {Args}", arguments);

            var (exitCode, stdout, stderr) = await RunDockerAsync(arguments, cancellationToken);

            if (exitCode != 0)
            {
                _logger.LogError("Dolos failed! ExitCode: {Code}, Stderr: {Err}", exitCode, stderr);
                return new DolosAnalysisResponse
                {
                    Success = false,
                    Error = $"Dolos analysis failed (exit code: {exitCode}): {stderr}",
                    AnalysisDurationMs = stopwatch.ElapsedMilliseconds
                };
            }

            // 3. Parse Results
            var pairsCsvPath = Path.Combine(outputDir, "report", "pairs.csv");
            
            if (!File.Exists(pairsCsvPath))
            {
                // Dolos CLI inside Docker might put it directly in output if specified
                pairsCsvPath = Path.Combine(outputDir, "pairs.csv");
            }

            if (!File.Exists(pairsCsvPath))
            {
                var altPath = Directory.GetFiles(outputDir, "pairs.csv", SearchOption.AllDirectories).FirstOrDefault();
                if (altPath == null)
                {
                    _logger.LogWarning("pairs.csv not found in {Dir}", outputDir);
                    return new DolosAnalysisResponse
                    {
                        Success = false,
                        Error = "Dolos output file (pairs.csv) not found.",
                        AnalysisDurationMs = stopwatch.ElapsedMilliseconds
                    };
                }
                pairsCsvPath = altPath;
            }

            var rawPairs = ParsePairsCsv(pairsCsvPath);
            var pairs = rawPairs.Select(p => new SimilarityPairDto
            {
                LeftStudent = ExtractStudentId(p.LeftFilePath, fileMapping),
                RightStudent = ExtractStudentId(p.RightFilePath, fileMapping),
                LeftFile = p.LeftFilePath,
                RightFile = p.RightFilePath,
                Similarity = Math.Round(p.Similarity, 4),
                SimilarityPercent = (int)(p.Similarity * 100),
                LongestFragment = p.LongestFragment,
                TotalOverlap = p.TotalOverlap,
                SeverityLevel = ClassifySeverity(p.Similarity)
            })
            .OrderByDescending(p => p.Similarity)
            .ToList();

            stopwatch.Stop();
            _logger.LogInformation("Dolos analysis completed. {Count} pairs analyzed. Duration: {Duration}ms", 
                pairs.Count, stopwatch.ElapsedMilliseconds);

            return new DolosAnalysisResponse
            {
                Success = true,
                Pairs = pairs,
                AnalysisDurationMs = stopwatch.ElapsedMilliseconds
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during Dolos analysis");
            return new DolosAnalysisResponse
            {
                Success = false,
                Error = ex.Message,
                AnalysisDurationMs = stopwatch.ElapsedMilliseconds
            };
        }
        finally
        {
            CleanupSession(sessionId);
        }
    }

    public async Task<(bool IsAvailable, string Message)> CheckDockerAsync()
    {
        try
        {
            var (exitCode, stdout, _) = await RunDockerAsync("--version", CancellationToken.None);
            if (exitCode == 0)
            {
                return (true, $"Docker available: {stdout.Trim()}");
            }
            return (false, "Docker command failed.");
        }
        catch (Exception ex)
        {
            return (false, $"Docker not found: {ex.Message}");
        }
    }

    public async Task<(bool IsAvailable, string Message)> CheckDolosImageAsync()
    {
        try
        {
            var (exitCode, stdout, _) = await RunDockerAsync($"images {_dockerImage} --format \"{{{{.Repository}}}}:{{{{.Tag}}}}\"", CancellationToken.None);
            if (exitCode == 0 && !string.IsNullOrWhiteSpace(stdout))
            {
                return (true, $"Dolos image available: {stdout.Trim()}");
            }
            return (false, $"Dolos image not found. Try: docker pull {_dockerImage}");
        }
        catch (Exception ex)
        {
            return (false, $"Image check failed: {ex.Message}");
        }
    }

    private async Task<(int ExitCode, string Stdout, string Stderr)> RunDockerAsync(string arguments, CancellationToken cancellationToken)
    {
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = "docker",
                Arguments = arguments,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            }
        };

        process.Start();

        var stdoutTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var stderrTask = process.StandardError.ReadToEndAsync(cancellationToken);

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(_timeoutSeconds));

        try
        {
            await process.WaitForExitAsync(timeoutCts.Token);
        }
        catch (OperationCanceledException)
        {
            try { process.Kill(true); } catch { }
            throw new TimeoutException($"Docker command timed out after {_timeoutSeconds}s.");
        }

        var stdout = await stdoutTask;
        var stderr = await stderrTask;

        return (process.ExitCode, stdout, stderr);
    }

    private List<DolosPairResult> ParsePairsCsv(string csvPath)
    {
        var config = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            HasHeaderRecord = true,
            MissingFieldFound = null,
            HeaderValidated = null,
            PrepareHeaderForMatch = args => args.Header.ToLowerInvariant().Replace("_", "")
        };

        using var reader = new StreamReader(csvPath);
        using var csv = new CsvReader(reader, config);
        return csv.GetRecords<DolosPairResult>().ToList();
    }

    private static string SanitizeFileName(string fileName)
    {
        var sanitized = Regex.Replace(fileName, @"[^\w\.\-]", "_");
        sanitized = Regex.Replace(sanitized, @"_{2,}", "_");
        return sanitized.Length > 60 ? sanitized.Substring(0, 60) : sanitized;
    }

    private static string ExtractStudentId(string filePath, Dictionary<string, string> mapping)
    {
        var fileName = Path.GetFileName(filePath);

        // Önce mapping'de ara
        if (mapping.TryGetValue(fileName, out var studentId))
            return studentId;

        // Bulamazsa dosya adýndan uzantýyý çýkar
        return Path.GetFileNameWithoutExtension(fileName);
    }
    private static string ClassifySeverity(double similarity)
    {
        return similarity switch
        {
            >= 0.90 => "critical",
            >= 0.75 => "high",
            >= 0.50 => "medium",
            _ => "low"
        };
    }

    private void CleanupSession(string sessionId)
    {
        try
        {
            var sessionDir = Path.Combine(_baseTempPath, sessionId);
            if (Directory.Exists(sessionDir))
            {
                Directory.Delete(sessionDir, true);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to cleanup session {Session}", sessionId);
        }
    }
}
