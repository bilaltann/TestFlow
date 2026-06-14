using TestFlow.Application.DTOs;
using TestFlow.Application.DTOs.Dolos;

namespace TestFlow.Application.Services;

public interface IAlgorithmComparisonAnalyzer
{
    Task<AlgorithmComparisonResponse> CompareAlgorithmsAsync(DolosAnalysisRequest request, CancellationToken cancellationToken = default);
}
