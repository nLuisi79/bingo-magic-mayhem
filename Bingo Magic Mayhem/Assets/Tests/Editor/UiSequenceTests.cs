using System.Collections.Generic;
using BingoMagicMayhem.UI.Common;
using NUnit.Framework;
using UnityEngine;

public sealed class UiSequenceTests
{
    [Test]
    public void StepsStartHiddenWaitForTheirDelayAndFinishExactly()
    {
        GameObject host = new GameObject("sequence");
        try
        {
            UiSequence sequence = host.AddComponent<UiSequence>();
            List<float> seen = new List<float>();
            int cues = 0;
            sequence.Add(1f, 0.5f, seen.Add);
            sequence.AddCue(2f, () => cues++);
            CollectionAssert.AreEqual(new[] { 0f }, seen);

            sequence.Advance(0.9f);
            Assert.AreEqual(1, seen.Count);
            sequence.Advance(0.35f);
            Assert.AreEqual(0.5f, seen[1], 0.001f);
            sequence.Advance(5f);
            Assert.AreEqual(1f, seen[seen.Count - 1]);
            Assert.AreEqual(1, cues);
            Assert.IsTrue(sequence.IsFinished);

            int count = seen.Count;
            sequence.Advance(1f);
            Assert.AreEqual(count, seen.Count);
            Assert.AreEqual(1, cues);
        }
        finally
        {
            Object.DestroyImmediate(host);
        }
    }

    [Test]
    public void CountUpNeverPassesItsTargetAndLandsOnIt()
    {
        int previous = 0;
        for (int step = 0; step <= 100; step++)
        {
            int value = UiMotion.CountUp(3250, step / 100f);
            Assert.GreaterOrEqual(value, previous);
            Assert.LessOrEqual(value, 3250);
            previous = value;
        }

        Assert.AreEqual(0, UiMotion.CountUp(3250, 0f));
        Assert.AreEqual(3250, previous);
    }

    [Test]
    public void PopAndFlipEndAtNormalSize()
    {
        Assert.AreEqual(0f, UiMotion.Pop(0f));
        Assert.AreEqual(1f, UiMotion.Pop(1f));
        Assert.AreEqual(0f, UiMotion.FlipWidth(0.5f), 0.001f);
        Assert.AreEqual(1f, UiMotion.FlipWidth(1f), 0.001f);
    }
}