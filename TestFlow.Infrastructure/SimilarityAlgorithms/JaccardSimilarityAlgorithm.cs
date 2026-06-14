using F23.StringSimilarity;
using TestFlow.Application.Services;

namespace TestFlow.Infrastructure.SimilarityAlgorithms;

public class JaccardSimilarityAlgorithm : ISimilarityAlgorithm
{
    public string Name => "Jaccard";
    private readonly Jaccard _jaccard = new();

    public double CalculateSimilarity(string text1, string text2)
    {
        if (string.IsNullOrWhiteSpace(text1) && string.IsNullOrWhiteSpace(text2)) return 1.0;
        if (string.IsNullOrWhiteSpace(text1) || string.IsNullOrWhiteSpace(text2)) return 0.0;
        
        return _jaccard.Similarity(text1, text2);
    }
}
