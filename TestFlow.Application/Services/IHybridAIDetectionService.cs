using System.Threading.Tasks;
using System.Collections.Generic;

namespace TestFlow.Application.Services
{
    public interface IHybridAIDetectionService
    {
        Task<HybridAIResult> DetectAsync(string code);
    }

    public class HybridAIResult
    {
        public double FinalAIPercentage { get; set; }
        public string? Verdict { get; set; }
        public string? CodeBERTLabel { get; set; }
        public string? StylometryLabel { get; set; }

        public string? PatternLabel { get; set; }
        public List<string> Reasons { get; set; } = new();
    }
}
