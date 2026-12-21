using System.Diagnostics.Contracts;
using System;

namespace Soenneker.Utils.String.JaccardSimilarity;

/// <summary>
/// A utility library for comparing strings via the Jaccard similarity algorithm
/// </summary>
public static class JaccardSimilarityStringUtil
{
    /// <summary>
    /// Calculates the similarity percentage between two strings using the Jaccard similarity algorithm.
    /// </summary>
    /// <param name="s1">The first string.</param>
    /// <param name="s2">The second string.</param>
    /// <returns>The similarity percentage between the two strings.</returns>
    [Pure]
    public static double CalculateSimilarityPercentage(string s1, string s2)
    {
        double similarity = CalculateSimilarity(s1, s2);
        double percentageMatch = similarity * 100;

        return percentageMatch;
    }

    /// <summary>
    /// Calculates the similarity score between two strings using the Jaccard similarity algorithm
    /// </summary>
    /// <param name="s1">The first string.</param>
    /// <param name="s2">The second string.</param>
    /// <returns>The similarity score between the two strings.</returns>
    [Pure]
    public static double CalculateSimilarity(string s1, string s2)
    {
        if (s1 == s2)
            return 1.0;

        ReadOnlySpan<char> first = s1;
        ReadOnlySpan<char> second = s2;
        bool singleFirst = !first.Contains(' ');
        bool singleSecond = !second.Contains(' ');
        if (singleFirst && singleSecond)
            return first.IsEmpty && second.IsEmpty ? 1.0 : 0.0;

        // A missing substring rules out a shared token. Hits still need boundary and union checks.
        if (singleFirst && !second.Contains(first, StringComparison.Ordinal) ||
            singleSecond && !first.Contains(second, StringComparison.Ordinal))
            return 0.0;

        var tokens = new TokenMap((long)s1.AsSpan().Length + s2.AsSpan().Length);
        try
        {
            AddTokens(ref tokens, s1.AsMemory(), 1);
            int intersection = AddTokens(ref tokens, s2.AsMemory(), 2);
            return (double)intersection / tokens.Count;
        }
        finally
        {
            tokens.Release();
        }
    }

    private static int AddTokens(ref TokenMap tokens, ReadOnlyMemory<char> text, byte side)
    {
        ReadOnlySpan<char> span = text.Span;
        int intersection = 0;
        // Empty tokens are significant, matching Split(' ') semantics.
        foreach (Range range in span.Split(' '))
        {
            ref byte mask = ref tokens.GetOrAdd(text[range]);
            if (side == 2 && mask == 1)
                intersection++;
            mask |= side;
        }

        return intersection;
    }
}
