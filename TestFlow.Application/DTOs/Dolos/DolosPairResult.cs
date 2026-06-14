namespace TestFlow.Application.DTOs.Dolos;

public class DolosPairResult
{
    public int LeftFileId { get; set; }
    public int RightFileId { get; set; }
    public string LeftFilePath { get; set; } = string.Empty;
    public string RightFilePath { get; set; } = string.Empty;
    public double Similarity { get; set; }
    public int LongestFragment { get; set; }
    public int TotalOverlap { get; set; }
}
