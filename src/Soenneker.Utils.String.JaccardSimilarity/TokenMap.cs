using System;
using System.Buffers;
using System.Numerics;

namespace Soenneker.Utils.String.JaccardSimilarity;

internal ref struct TokenMap
{
    private readonly ReadOnlySpan<char> _first;
    private readonly ReadOnlySpan<char> _second;
    private Span<TokenEntry> _entries;
    private TokenEntry[]? _rented;
    private int _count;

    internal TokenMap(ReadOnlySpan<char> first, ReadOnlySpan<char> second, Span<TokenEntry> entries)
    {
        _first = first;
        _second = second;
        _entries = entries;
        entries.Clear();
    }

    internal readonly int Count => _count;

    internal readonly void Release()
    {
        if (_rented is not null)
            ArrayPool<TokenEntry>.Shared.Return(_rented);
    }

    internal int Add(ReadOnlySpan<char> word, int start, byte side)
    {
        // Zero marks an empty slot. Complemented offsets distinguish the second input, including offset zero.
        int hash = string.GetHashCode(word, StringComparison.Ordinal) | int.MinValue;
        int mask = _entries.Length - 1;
        int slot = hash & mask;
        while (true)
        {
            ref TokenEntry entry = ref _entries[slot];
            if (entry.Hash == 0)
            {
                if (_count >= _entries.Length - (_entries.Length >> 2))
                {
                    Grow();
                    mask = _entries.Length - 1;
                    slot = hash & mask;
                    continue;
                }

                entry.Hash = hash;
                entry.Start = side == 2 ? ~start : start;
                // Shared tokens are inserted first and already counted. Only first-only tokens can add a match.
                entry.LengthAndPending = side == 1 ? word.Length | int.MinValue : word.Length;
                _count++;
                return 0;
            }

            if (entry.Hash == hash && (entry.LengthAndPending & int.MaxValue) == word.Length)
            {
                int offset = entry.Start;
                ReadOnlySpan<char> key = offset < 0 ? _second.Slice(~offset, word.Length) : _first.Slice(offset, word.Length);
                if (key.Equals(word, StringComparison.Ordinal))
                {
                    if (side != 2 || entry.LengthAndPending >= 0)
                        return 0;

                    entry.LengthAndPending = word.Length;
                    return 1;
                }
            }

            slot = (slot + 1) & mask;
        }
    }

    private static int EstimateWords(ReadOnlySpan<char> sample)
    {
        int spaces = sample.Count(' ');
        if (spaces < 192)
            return spaces + 1;

        // Repeating passages can have many separators but few distinct words.
        // Limit the estimate to the first passage when its opening block repeats.
        const int block = 64;
        int repeat = sample[block..].IndexOf(sample[..block]);
        return repeat < 0 ? spaces + 1 : sample[..(block + repeat)].Count(' ') + 1;
    }

    private void Grow()
    {
        int size = _entries.Length == 32 && (long)_first.Length + _second.Length >= 512
            ? 256
            : checked(_entries.Length * 2);
        // Wait for 192 distinct tokens before estimating demand. Bound the scan and the speculative rental.
        if (_entries.Length == 256)
        {
            ReadOnlySpan<char> first = _first[..Math.Min(_first.Length, 4096)];
            ReadOnlySpan<char> second = _second[..Math.Min(_second.Length, 4096)];
            int common = first.CommonPrefixLength(second);
            int words = EstimateWords(first) + EstimateWords(second[common..]);
            // The map grows at 75% occupancy. Space counts only guide capacity, never tokenization.
            size = Math.Clamp((int)BitOperations.RoundUpToPowerOf2((uint)(words * 4 + 2) / 3), 512, 2048);
        }

        TokenEntry[] next = ArrayPool<TokenEntry>.Shared.Rent(size);
        Span<TokenEntry> entries = next.AsSpan(0, size);
        entries.Clear();
        int mask = size - 1;
        foreach (ref readonly TokenEntry entry in _entries)
        {
            if (entry.Hash == 0)
                continue;

            int slot = entry.Hash & mask;
            while (entries[slot].Hash != 0)
                slot = (slot + 1) & mask;

            entries[slot] = entry;
        }

        Release();
        _entries = entries;
        _rented = next;
    }
}
