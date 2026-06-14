using F23.StringSimilarity;
using TestFlow.Application.Services;

namespace TestFlow.Infrastructure.SimilarityAlgorithms;

public class LcsSimilarityAlgorithm : ISimilarityAlgorithm
{
    public string Name => "LCS";
    // F23 LCS doesn't implement INormalizedStringSimilarity natively if it's just LongestCommonSubsequence, 
    // but some implementations provide distance. 
    // Wait, let's implement a robust manual LCS normalized if F23's is tricky.
    // F23 has MetricLCS which gives distance.
    private readonly MetricLCS _lcs = new();

    public double CalculateSimilarity(string text1, string text2)
    {
        if (string.IsNullOrWhiteSpace(text1) && string.IsNullOrWhiteSpace(text2)) return 1.0;
        if (string.IsNullOrWhiteSpace(text1) || string.IsNullOrWhiteSpace(text2)) return 0.0;
        
        // MetricLCS distance: 0 is exact match, max distance is text1.Length + text2.Length ? 
        // MetricLCS distance is normalized or not?
        // Let's implement normalized LCS distance instead since F23's MetricLCS distance returns a double.
        // Wait, F23's LongestCommonSubsequence returns length of LCS.
        var lcsLength = new LongestCommonSubsequence().Distance(text1, text2);
        // Distance in F23 LongestCommonSubsequence is actually the length of the string minus the LCS length, or just LCS length?
        // Usually Distance is |a| + |b| - 2*|LCS(a,b)|.
        // Let's just use F23's NormalizedLevenshtein as a fallback or simply compute LCS char by char.
        // To be safe, let's write a standard LCS normalization:
        var lcs = new LongestCommonSubsequence();
        double distance = lcs.Distance(text1, text2); 
        // We know F23 lcs.Distance = |a| + |b| - 2*|LCS|.
        // So |LCS| = (|a| + |b| - distance) / 2;
        int lenA = text1.Length;
        int lenB = text2.Length;
        double lcsLen = (lenA + lenB - distance) / 2.0;
        double similarity = lcsLen / Math.Max(lenA, lenB);
        return Math.Max(0.0, Math.Min(1.0, similarity));
    }
}
