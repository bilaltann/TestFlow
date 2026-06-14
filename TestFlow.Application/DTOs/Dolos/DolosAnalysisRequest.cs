namespace TestFlow.Application.DTOs.Dolos;

public class DolosAnalysisRequest
{
    public List<StudentFileDto> Files { get; set; } = new();
    public string Language { get; set; } = "python";
}

public class StudentFileDto
{
    public string StudentId { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;  // Disk path
}
