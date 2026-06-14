using F23.StringSimilarity;
using TestFlow.Application.Services;

namespace TestFlow.Infrastructure.SimilarityAlgorithms;

public class CosineSimilarityAlgorithm : ISimilarityAlgorithm
{
    public string Name => "Cosine";
    private readonly Cosine _cosine = new();

    public double CalculateSimilarity(string text1, string text2)
    {
        if (string.IsNullOrWhiteSpace(text1) && string.IsNullOrWhiteSpace(text2)) return 1.0;
        if (string.IsNullOrWhiteSpace(text1) || string.IsNullOrWhiteSpace(text2)) return 0.0;
        
        // F23 Cosine calculates similarity based on k-shingling (default k=3).
        // It implements INormalizedStringSimilarity so it returns 0.0 - 1.0.
        return _cosine.Similarity(text1, text2);
    }
}
