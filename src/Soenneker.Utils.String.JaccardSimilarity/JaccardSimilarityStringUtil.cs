using System.Diagnostics.Contracts;
using System;
using System.Runtime.CompilerServices;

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

        var tokens = new TokenMap(first, second, stackalloc TokenEntry[32]);
        try
        {
            int start = 0;
            if (first.Length >= 128 && second.Length >= 128 && first[0] == second[0])
            {
                int prefix = first.CommonPrefixLength(second);
                if (prefix >= 128)
                {
                    // Exclude one separator so empty tokens on either side are preserved.
                    start = first[..prefix].LastIndexOf(' ') + 1;
                    if (start > 0)
                        AddTokens(ref tokens, first[..(start - 1)], 3, 0);
                }
            }

            if (first.Length - start >= 128 && second.Length - start >= 128 && first[^1] == second[^1])
            {
                int suffix = SharedSuffix(first[start..], second[start..]);
                if (suffix > 0)
                {
                    AddTokens(ref tokens, first, 3, first.Length - suffix);
                    first = first[..^(suffix + 1)];
                    second = second[..^(suffix + 1)];
                }
            }

            int intersection = tokens.Count;
            AddTokens(ref tokens, first, 1, start);
            intersection += AddTokens(ref tokens, second, 2, start);
            return (double)intersection / tokens.Count;
        }
        finally
        {
            tokens.Release();
        }
    }

    // Compare whole blocks from the end, then split at a shared separator so partial words stay in the middle.
    private static int SharedSuffix(ReadOnlySpan<char> first, ReadOnlySpan<char> second)
    {
        const int block = 128;
        int limit = Math.Min(first.Length, second.Length);
        int length = 0;
        while (limit - length >= block &&
               first.Slice(first.Length - length - block, block).SequenceEqual(second.Slice(second.Length - length - block, block)))
            length += block;

        if (length == 0)
            return 0;

        int separator = first[^length..].IndexOf(' ');
        return separator < 0 ? 0 : length - separator - 1;
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private static int AddTokens(ref TokenMap tokens, ReadOnlySpan<char> span, byte side, int start)
    {
        int intersection = 0;
        // One empty token covers every leading, trailing or repeated separator.
        bool hasEmpty = false;
        while (true)
        {
            int length = span[start..].IndexOf(' ');
            if (length == 0)
            {
                hasEmpty = true;
                int next = span[start..].IndexOfAnyExcept(' ');
                if (next < 0)
                    break;

                start += next;
                continue;
            }

            int end = length < 0 ? span.Length : start + length;
            if (start == end)
            {
                hasEmpty = true;
                break;
            }

            ReadOnlySpan<char> word = span[start..end];
            ref byte mask = ref tokens.GetOrAdd(word, start, side == 2);
            if (side == 2 && mask == 1)
                intersection++;
            mask |= side;

            // An adjacent duplicate adds nothing to either set.
            while (span.Length - end > word.Length && span[end + word.Length] == word[^1])
            {
                int next = end + 1 + word.Length;
                if ((next < span.Length && span[next] != ' ') || !span.Slice(end + 1, word.Length).SequenceEqual(word))
                    break;

                end = next;
                // Wait for a third copy before scanning the rest of the run.
                if (end - start > 2 * word.Length + 1 && span.Length - end >= 32)
                {
                    // Shift by one token and skip only complete word + separator pairs.
                    int stride = word.Length + 1;
                    ReadOnlySpan<char> tail = span[(end + 1)..];
                    int repeats = tail.CommonPrefixLength(span[(end + 1 - stride)..]) / stride;
                    end += repeats * stride;
                }
            }

            if (end == span.Length)
                break;

            start = end + 1;
        }

        if (hasEmpty)
        {
            ref byte mask = ref tokens.GetOrAdd(default, 0, side == 2);
            if (side == 2 && mask == 1)
                intersection++;
            mask |= side;
        }

        return intersection;
    }
}
