namespace TestFlow.Application.Services;

public interface ISimilarityAlgorithm
{
    string Name { get; }
    
    /// <summary>
    /// Calculates similarity between two strings and returns a score between 0.0 and 1.0.
    /// </summary>
    double CalculateSimilarity(string text1, string text2);
}
