using NUnit.Framework;

// World-map portal swipe (SwipePaging.cs). Pages are content positions: 0, -400, -800 ... moving right through them.
public sealed class SwipePagingTests
{
    private static readonly float[] Pages = { 0f, -400f, -800f, -1200f };

    [Test]
    public void ShortFlickMovesOnePortal()
    {
        Assert.AreEqual(1, SwipePaging.ChooseIndex(Pages, -80f, 0, -80f), "finger left = next");
        Assert.AreEqual(1, SwipePaging.ChooseIndex(Pages, -330f, 2, 70f), "finger right = previous");
    }

    [Test]
    public void TinyMovementStaysPut()
    {
        Assert.AreEqual(2, SwipePaging.ChooseIndex(Pages, -830f, 2, -30f));
    }

    [Test]
    public void LongDragLandsOnTheNearestPortal()
    {
        Assert.AreEqual(3, SwipePaging.ChooseIndex(Pages, -1150f, 0, -1150f));
    }

    [Test]
    public void EndsAreClamped()
    {
        Assert.AreEqual(0, SwipePaging.ChooseIndex(Pages, 90f, 0, 200f), "can't go before the first portal");
        Assert.AreEqual(3, SwipePaging.ChooseIndex(Pages, -1300f, 3, -200f), "can't go past the last");
    }

    [Test]
    public void DragFollowsTheFingerWithSoftEdges()
    {
        Assert.AreEqual(-500f, SwipePaging.DragPosition(-500f, 0f, -1200f));
        Assert.AreEqual(100f * SwipePaging.EdgeResistance, SwipePaging.DragPosition(100f, 0f, -1200f), 0.001f);
        Assert.AreEqual(-1200f - 100f * SwipePaging.EdgeResistance, SwipePaging.DragPosition(-1300f, 0f, -1200f), 0.001f);
    }
}
