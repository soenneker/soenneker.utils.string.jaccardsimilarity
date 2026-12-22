namespace Soenneker.Utils.String.JaccardSimilarity;

internal struct TokenEntry
{
    internal int Hash;
    internal int Start;
    // The sign bit marks an unmatched token from the first input, including the empty token.
    internal int LengthAndPending;
}
