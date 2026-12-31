using Xunit;

namespace Runestone.Tests;

public sealed class DiceTests
{
    [Theory]
    [InlineData("d20+5+1d4","adv",20,28,20)]
    [InlineData("D20 + 5 + d4","dis",20,9,1)]
    [InlineData("d20 + 5 + d4","adv",1,9,1)]
    public void AdvantageOnlyAffectsTheFirstDie(string text, string mode, int first, int sum, int natural)
    {
        Queue<int> values = new([first, 1, 3]);
        List<int> requested = [];
        var result = new Roller(s => { requested.Add(s); return new(values.Dequeue()); }).Evaluate(text, mode);
        Assert.Equal([20, 20, 4], requested);
        Assert.Equal(sum, result.Total);
        Assert.Equal(natural, result.Natural);
        Assert.Contains("~~", result.Details);
    }

    [Theory]
    [InlineData("4d6kh3", 15)]
    [InlineData("4D6kl3", 10)]
    [InlineData("d6 + 2d6 - d6 +  3", 9)]
    [InlineData("2d6+3-2", 8)]
    [InlineData("-1+d6", 5)]
    public void ArithmeticAndTies(string text, int sum)
    {
        Queue<int> values = new([6, 1, 4, 5]);
        var result = new Roller(_ => new(values.Dequeue())).Evaluate(text);
        Assert.Equal(sum, result.Total);
    }

    [Fact]
    public void DropOnlyOneOfEqualFaces()
    {
        var result = new Roller(_ => new(4)).Evaluate("4d6kh3");
        Assert.Equal(12, result.Total);
        Assert.Equal("4d6kh3 [4, 4, 4, ~~4~~]", result.Details);
    }

    [Theory]
    [InlineData("")] [InlineData("0d6")] [InlineData("d1")] [InlineData("d1001")]
    [InlineData("3d6kh4")] [InlineData("d6kl0")] [InlineData("d20 + 3 2")]
    [InlineData("2d6;1")] [InlineData("d8 + -2")] [InlineData("1d20+")]
    [InlineData("d6+d6x")] [InlineData("1d6d4")] [InlineData("100d20+d4")]
    [InlineData("d6+99999999999999999")] [InlineData("1+2")] [InlineData("1 2d6")]
    [InlineData("d6+1+1+1+1+1+1+1+1+1+1+1+1")]
    public void RejectBeforeRolling(string text)
    {
        var roller = new Roller(_ => throw new Exception("Drew a die before validation"));
        Assert.Throws<FormatException>(() => roller.Evaluate(text));
    }

    [Theory]
    [InlineData("d6")] [InlineData("2d20")] [InlineData("1+d20")] [InlineData("d20+d20")]
    [InlineData("2d20kh1")] [InlineData("-d20")]
    public void AmbiguousAdvantageIsRejected(string text) =>
        Assert.Throws<FormatException>(() => new Roller(_ => new(1)).Evaluate(text, "adv"));

    [Fact]
    public void EveryHybridFaceHasExactlyAsManyPreimagesForEverySupportedDie()
    {
        for (int sides = 2; sides <= 1000; sides++)
        {
            int[] frequencies = new int[sides];
            int rejected = 0;
            for (int sample = 0; sample < 65536; sample++)
            {
                if (SecureDice.Map(sample, sides) is int face) frequencies[face - 1]++;
                else rejected++;
            }
            Assert.Equal(65536 % sides, rejected);
            Assert.True(frequencies.All(n => n == 65536 / sides));
        }
    }

    [Fact]
    public void ActualCryptoRollsRespectBounds()
    {
        var dice = new SecureDice();
        for (int sides = 2; sides <= 1000; sides++)
            for (int i = 0; i < 10; i++)
                Assert.InRange(dice.Roll(sides).Value, 1, sides);
    }
}
