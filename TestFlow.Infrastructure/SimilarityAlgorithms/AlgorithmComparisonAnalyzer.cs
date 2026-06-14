using System.Diagnostics;
using TestFlow.Application.DTOs;
using TestFlow.Application.DTOs.Dolos;
using TestFlow.Application.Services;

namespace TestFlow.Infrastructure.SimilarityAlgorithms;

public class AlgorithmComparisonAnalyzer : IAlgorithmComparisonAnalyzer
{
    private readonly IDolosSimilarityService _dolosService;
    private readonly IEnumerable<ISimilarityAlgorithm> _algorithms;

    public AlgorithmComparisonAnalyzer(IDolosSimilarityService dolosService, IEnumerable<ISimilarityAlgorithm> algorithms)
    {
        _dolosService = dolosService;
        _algorithms = algorithms;
    }

    public async Task<AlgorithmComparisonResponse> CompareAlgorithmsAsync(DolosAnalysisRequest request, CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        var response = new AlgorithmComparisonResponse();
        var localPairs = new List<AlgorithmPairResult>();

        // 1. Run Dolos Analysis
        var dolosResult = await _dolosService.AnalyzeAsync(request, cancellationToken);
        
        if (!dolosResult.Success)
        {
            response.Success = false;
            response.Error = $"Dolos Analysis failed: {dolosResult.Error}";
            return response;
        }

        // 2. Compute local algorithms
        // We need to read the contents of the files in the request
        var fileContents = new Dictionary<string, string>();
        foreach (var file in request.Files)
        {
            if (File.Exists(file.FilePath))
            {
                fileContents[file.StudentId] = await File.ReadAllTextAsync(file.FilePath, cancellationToken);
            }
        }

        // Formulate all pairs
        var fileList = request.Files;
        for (int i = 0; i < fileList.Count; i++)
        {
            for (int j = i + 1; j < fileList.Count; j++)
            {
                var left = fileList[i];
                var right = fileList[j];

                string textLeft = fileContents.ContainsKey(left.StudentId) ? fileContents[left.StudentId] : "";
                string textRight = fileContents.ContainsKey(right.StudentId) ? fileContents[right.StudentId] : "";

                var pairResult = new AlgorithmPairResult
                {
                    LeftStudent = left.StudentId,
                    RightStudent = right.StudentId,
                    LeftFile = left.FileName,
                    RightFile = right.FileName
                };

                // Get Dolos score (Dolos might have returned it in the other order)
                var dolosPair = dolosResult.Pairs.FirstOrDefault(p => 
                    (p.LeftStudent == left.StudentId && p.RightStudent == right.StudentId) ||
                    (p.LeftStudent == right.StudentId && p.RightStudent == left.StudentId));

                pairResult.DolosScore = dolosPair?.SimilarityPercent ?? 0;

                // Run local algorithms
                foreach (var algo in _algorithms)
                {
                    double score = algo.CalculateSimilarity(textLeft, textRight);
                    int scorePercent = (int)Math.Round(score * 100);

                    switch (algo.Name)
                    {
                        case "Jaccard": pairResult.JaccardScore = scorePercent; break;
                        case "LCS": pairResult.LcsScore = scorePercent; break;
                        case "Cosine": pairResult.CosineScore = scorePercent; break;
                        case "GST": pairResult.GstScore = scorePercent; break;
                    }
                }

                localPairs.Add(pairResult);
            }
        }

        stopwatch.Stop();
        
        response.Success = true;
        response.Pairs = localPairs;
        response.AnalysisDurationMs = stopwatch.ElapsedMilliseconds;

        return response;
    }
}
