using Soenneker.Tests.HostedUnit;

using AwesomeAssertions;

namespace Soenneker.Utils.String.JaccardSimilarity.Tests;

[ClassDataSource<Host>(Shared = SharedType.PerTestSession)]
public class JaccardSimilarityStringUtilTests : HostedUnitTest
{
    public JaccardSimilarityStringUtilTests(Host host) : base(host)
    {
    }

    [Test]
    public void Empty_token_counts_once_across_shared_sections()
    {
        string words = string.Join(" ", System.Linq.Enumerable.Range(0, 300));
        string left = $" {words} alpha  beta {words} ";
        string right = $" {words} alphabet beta  {words} ";
        JaccardSimilarityStringUtil.CalculateSimilarity(left, right).Should().Be(302d / 304d);
    }

    [Test]
    public void Repeated_matches_and_empty_tokens_count_once_across_growth()
    {
        string left = " x x " + string.Join(" ", System.Linq.Enumerable.Range(0, 300));
        string right = "x  x " + string.Join(" ", System.Linq.Enumerable.Range(200, 300)) + "  x ";
        double expected = 102d / 502d;
        JaccardSimilarityStringUtil.CalculateSimilarity(left, right).Should().Be(expected);
        JaccardSimilarityStringUtil.CalculateSimilarity(right, left).Should().Be(expected);
    }

    [Test]
    public void Shared_suffix_keeps_partial_words_and_repeated_tokens()
    {
        string tail = string.Join(" ", System.Linq.Enumerable.Range(0, 500));
        string left = "apple 1 2 " + tail;
        string right = "pineapple 2 1 " + tail;
        double expected = 500d / 502d;
        JaccardSimilarityStringUtil.CalculateSimilarity(left, right).Should().Be(expected);
        JaccardSimilarityStringUtil.CalculateSimilarity(right, left).Should().Be(expected);
    }

    [Test]
    [Arguments(256)]
    [Arguments(1024)]
    [Arguments(4096)]
    public void Large_vocabularies_keep_shared_entries_after_growth(int length)
    {
        string left = string.Join(" ", System.Linq.Enumerable.Range(0, length));
        string right = string.Join(" ", System.Linq.Enumerable.Range(length / 2, length));
        double expected = 1d / 3d;

        JaccardSimilarityStringUtil.CalculateSimilarity(left, right).Should().Be(expected);
        JaccardSimilarityStringUtil.CalculateSimilarity(right, left).Should().Be(expected);
    }

    [Test]
    [Arguments(64)]
    [Arguments(65)]
    [Arguments(513)]
    public void Shared_words_also_appearing_after_the_split_count_correctly(int length)
    {
        string prefix = string.Join(" ", System.Linq.Enumerable.Range(0, length));
        string first = prefix + "  0 0 apple";
        string second = prefix + "  1 1 apricot";
        double expected = (length + 1d) / (length + 3d);

        JaccardSimilarityStringUtil.CalculateSimilarity(first, second).Should().Be(expected);
        JaccardSimilarityStringUtil.CalculateSimilarity(second, first).Should().Be(expected);
    }

    [Test]
    public void A_partial_word_at_the_split_remains_distinct()
    {
        string word = new string('x', 130);
        string first = word + " repeat repeat item";
        string second = word + " repeat repeat items";
        double expected = 0.5d;

        JaccardSimilarityStringUtil.CalculateSimilarity(first, second).Should().Be(expected);
    }

    [Test]
    [Arguments(24)]
    [Arguments(25)]
    [Arguments(513)]
    public void Counts_survive_table_growth_and_reuse(int size)
    {
        var words = new string[size];
        for (int i = 0; i < size; i++)
            words[i] = "w" + i;

        string first = string.Join(" ", words);
        string second = string.Join(" ", words, 1, size - 1) + " extra";
        double expected = (size - 1d) / (size + 1);
        for (int i = 0; i < 3; i++)
        {
            JaccardSimilarityStringUtil.CalculateSimilarity(first, second).Should().BeApproximately(expected, 1e-12);
            JaccardSimilarityStringUtil.CalculateSimilarity(second, first).Should().BeApproximately(expected, 1e-12);
        }
    }

    [Test]
    public void Repeated_separators_keep_one_empty_token_and_preserve_tabs()
    {
        string input = "  a a aa" + new string(' ', 500) + "a\tb ";
        JaccardSimilarityStringUtil.CalculateSimilarity(input, "a  a a\tb").Should().BeApproximately(0.75, 1e-12);
    }

    [Test]
    public void Counts_duplicate_and_empty_tokens_only_once()
    {
        JaccardSimilarityStringUtil.CalculateSimilarity("a  a b", "a a  c").Should().BeApproximately(0.5, 1e-12);
        JaccardSimilarityStringUtil.CalculateSimilarity("", " ").Should().Be(1);
    }

    [Test]
    [Arguments("", "", 1)]
    [Arguments("abc", "", 0)]
    [Arguments("", "xyz", 0)]
    [Arguments("kitten", "sitting", 0)]
    [Arguments("kitten", "kitten", 1)]
    [Arguments("abc", "def", 0)]
    [Arguments("abcdef", "abc", 0)]
    [Arguments("abc", "abcd", 0)]
    [Arguments("this is sitting on a porch", "this is sitting", .50)]
    [Arguments("the cat sat on a hat", "sad on a hat", .4285)]
    [Arguments("this is a test", "this is another test", .6)]
    public void CalculateSimilarity_Returns_Correct_Similarity_Score(string str1, string str2, double expectedScore)
    {
        double similarityScore = JaccardSimilarityStringUtil.CalculateSimilarity(str1, str2);

        similarityScore.Should().BeApproximately(expectedScore, 0.001);
    }

    [Test]
    [Arguments("", "", 100.0)]
    [Arguments("abc", "", 0.0)]
    [Arguments("", "xyz", 0.0)]
    [Arguments("kitten", "sitting", 0)]
    [Arguments("kitten", "kitten", 100.0)]
    [Arguments("abc", "def", 0.0)]
    [Arguments("abcdef", "abc", 0.0)]
    [Arguments("this is sitting on a porch", "this is sitting", 50)]
    public void CalculateSimilarityPercentage_Returns_Correct_Percentage(string str1, string str2, double expectedPercentage)
    {
        double similarityPercentage = JaccardSimilarityStringUtil.CalculateSimilarityPercentage(str1, str2);

        similarityPercentage.Should().BeApproximately(expectedPercentage, 0.001);
    }

    [Test]
    public void Repeated_words_stop_at_partial_matches_and_repeated_spaces()
    {
        string run = string.Concat(System.Linq.Enumerable.Repeat("abc ", 64));
        double score = JaccardSimilarityStringUtil.CalculateSimilarity(run + "abcd  abc", "abc abcd");
        score.Should().BeApproximately(2d / 3, 1e-12);
    }
}
