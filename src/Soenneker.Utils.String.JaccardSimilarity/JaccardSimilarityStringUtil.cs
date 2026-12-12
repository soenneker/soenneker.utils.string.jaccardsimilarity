using System.Collections.Generic;
using System.Runtime.InteropServices;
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

        var tokens = new Dictionary<string, byte>(StringComparer.Ordinal);
        AddTokens(tokens, s1, 1);
        int intersection = AddTokens(tokens, s2, 2);
        return (double)intersection / tokens.Count;
    }

    private static int AddTokens(Dictionary<string, byte> tokens, ReadOnlySpan<char> span, byte side)
    {
        var lookup = tokens.GetAlternateLookup<ReadOnlySpan<char>>();
        int intersection = 0;
        // Empty tokens are significant, matching Split(' ') semantics.
        foreach (Range range in span.Split(' '))
        {
            ref byte mask = ref CollectionsMarshal.GetValueRefOrAddDefault(lookup, span[range], out _);
            if (side == 2 && mask == 1)
                intersection++;
            mask |= side;
        }

        return intersection;
    }
}
