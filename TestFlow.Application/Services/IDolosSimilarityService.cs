using TestFlow.Application.DTOs.Dolos;

namespace TestFlow.Application.Services;

public interface IDolosSimilarityService
{
    Task<DolosAnalysisResponse> AnalyzeAsync(DolosAnalysisRequest request, CancellationToken cancellationToken = default);
    Task<(bool IsAvailable, string Message)> CheckDockerAsync();
    Task<(bool IsAvailable, string Message)> CheckDolosImageAsync();
}
