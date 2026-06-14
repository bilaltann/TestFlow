using TestFlow.Application.Services;

namespace TestFlow.Infrastructure.SimilarityAlgorithms;

public class GstSimilarityAlgorithm : ISimilarityAlgorithm
{
    public string Name => "GST";
    private readonly int _minimumMatchLength;

    public GstSimilarityAlgorithm(int minimumMatchLength = 5)
    {
        // 5 characters is a reasonable MML for code/text string tiling.
        _minimumMatchLength = minimumMatchLength;
    }

    public double CalculateSimilarity(string text1, string text2)
    {
        if (string.IsNullOrWhiteSpace(text1) && string.IsNullOrWhiteSpace(text2)) return 1.0;
        if (string.IsNullOrWhiteSpace(text1) || string.IsNullOrWhiteSpace(text2)) return 0.0;

        char[] t1 = text1.ToCharArray();
        char[] t2 = text2.ToCharArray();

        bool[] markText1 = new bool[t1.Length];
        bool[] markText2 = new bool[t2.Length];

        int totalCoverage = 0;

        while (true)
        {
            int maxMatch = 0;
            var matches = new List<(int p, int t, int length)>();

            for (int p = 0; p < t1.Length; p++)
            {
                if (markText1[p]) continue;

                for (int t = 0; t < t2.Length; t++)
                {
                    if (markText2[t]) continue;

                    int j = 0;
                    while (p + j < t1.Length && t + j < t2.Length &&
                           t1[p + j] == t2[t + j] &&
                           !markText1[p + j] && !markText2[t + j])
                    {
                        j++;
                    }

                    if (j == maxMatch && j > 0)
                    {
                        matches.Add((p, t, j));
                    }
                    else if (j > maxMatch)
                    {
                        matches.Clear();
                        matches.Add((p, t, j));
                        maxMatch = j;
                    }
                }
            }

            if (maxMatch < _minimumMatchLength) break;

            foreach (var match in matches)
            {
                bool overlap = false;
                for (int k = 0; k < maxMatch; k++)
                {
                    if (markText1[match.p + k] || markText2[match.t + k])
                    {
                        overlap = true; break;
                    }
                }

                if (!overlap)
                {
                    for (int k = 0; k < maxMatch; k++)
                    {
                        markText1[match.p + k] = true;
                        markText2[match.t + k] = true;
                    }
                    totalCoverage += maxMatch;
                }
            }
        }

        double sim = (2.0 * totalCoverage) / (t1.Length + t2.Length);
        return Math.Min(1.0, Math.Max(0.0, sim));
    }
}
