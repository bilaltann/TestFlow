namespace TestFlow.Application.DTOs;

public class AlgorithmComparisonResponse
{
    public bool Success { get; set; }
    public string? Error { get; set; }
    public List<AlgorithmPairResult> Pairs { get; set; } = new();
    public double AnalysisDurationMs { get; set; }
}

public class AlgorithmPairResult
{
    public string LeftStudent { get; set; } = string.Empty;
    public string RightStudent { get; set; } = string.Empty;
    public string LeftFile { get; set; } = string.Empty;
    public string RightFile { get; set; } = string.Empty;
    
    // Scores from 0 to 100 for percentage
    public int DolosScore { get; set; }
    public int JaccardScore { get; set; }
    public int LcsScore { get; set; }
    public int CosineScore { get; set; }
    public int GstScore { get; set; }
}
