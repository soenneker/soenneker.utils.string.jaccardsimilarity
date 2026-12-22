namespace Soenneker.Utils.String.JaccardSimilarity;

internal struct TokenEntry
{
    // The sign bit marks an unmatched token from the first input.
    internal int Hash;
    internal int Start;
}
