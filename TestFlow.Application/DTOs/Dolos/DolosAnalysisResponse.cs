namespace TestFlow.Application.DTOs.Dolos;

public class DolosAnalysisResponse
{
    public bool Success { get; set; }
    public string? Error { get; set; }
    public List<SimilarityPairDto> Pairs { get; set; } = new();
    public double AnalysisDurationMs { get; set; }
}

public class SimilarityPairDto
{
    public string LeftStudent { get; set; } = string.Empty;
    public string RightStudent { get; set; } = string.Empty;
    public string LeftFile { get; set; } = string.Empty;
    public string RightFile { get; set; } = string.Empty;
    public double Similarity { get; set; }           // 0.0 - 1.0
    public int SimilarityPercent { get; set; }        // 0 - 100
    public int LongestFragment { get; set; }
    public int TotalOverlap { get; set; }
    public string SeverityLevel { get; set; } = "low"; // low, medium, high, critical
}
