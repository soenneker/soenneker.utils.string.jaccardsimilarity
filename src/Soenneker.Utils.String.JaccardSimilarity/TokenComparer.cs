using System;
using System.Collections.Generic;

namespace Soenneker.Utils.String.JaccardSimilarity;

internal sealed class TokenComparer : IEqualityComparer<ReadOnlyMemory<char>>
{
    internal static readonly TokenComparer Instance = new();

    public bool Equals(ReadOnlyMemory<char> x, ReadOnlyMemory<char> y) =>
        x.Span.Equals(y.Span, StringComparison.Ordinal);

    public int GetHashCode(ReadOnlyMemory<char> token) =>
        string.GetHashCode(token.Span, StringComparison.Ordinal);
}
