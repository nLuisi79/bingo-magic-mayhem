using BingoMagicMayhem.Rounds;
using NUnit.Framework;

public sealed class FreeDaubRulesTests
{
    [Test]
    public void FreeDaubsOnlyLandOnOpenUncalledSquaresWithoutASigil()
    {
        Assert.IsTrue(FreeDaubRules.CanLandOn(true, false, false));
        Assert.IsFalse(FreeDaubRules.CanLandOn(true, true, false));
        Assert.IsFalse(FreeDaubRules.CanLandOn(true, false, true));
        Assert.IsFalse(FreeDaubRules.CanLandOn(false, false, false));
    }

    [Test]
    public void TappingACalledSquareKeepsTheWildDaub()
    {
        Assert.IsTrue(FreeDaubRules.SpendsWildDaub(true, false));
        Assert.IsFalse(FreeDaubRules.SpendsWildDaub(true, true));
        Assert.IsFalse(FreeDaubRules.SpendsWildDaub(false, false));
    }
}