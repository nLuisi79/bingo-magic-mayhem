using BingoMagicMayhem.UI.Common;
using BingoMagicMayhem.UI.RoomEntry;
using NUnit.Framework;
using UnityEngine;

// The bet row is the tightest strip on the room entry screen. These check the "xN / POTION" label fits beside the +
// button and that its caption stays readable on the smallest supported screens (same device list as StageFitTests).
public sealed class RoomEntryBetRowLayoutTests
{
    private static readonly Vector2 Reference = new Vector2(1080f, 1920f);
    private const float Match = 0.5f;
    private static readonly Vector2 Stage = new Vector2(1600f, 900f);
    private const float SafePadding = 32f;

    // Smallest caption allowed, in physical screen pixels.
    private const float MinCaptionScreenPixels = 12f;

    [Test]
    public void MultiplierLabelSitsInsideTheRowWithoutTouchingThePlusButton()
    {
        Rect row = new Rect(-RoomEntryBetRowLayout.RowSize.x * 0.5f, -RoomEntryBetRowLayout.RowSize.y * 0.5f, RoomEntryBetRowLayout.RowSize.x, RoomEntryBetRowLayout.RowSize.y);
        Rect label = RoomEntryBetRowLayout.RectAt(RoomEntryBetRowLayout.MultiplierX, RoomEntryBetRowLayout.MultiplierSize);
        Rect plus = RoomEntryBetRowLayout.RectAt(RoomEntryBetRowLayout.StepButtonX, RoomEntryBetRowLayout.StepButtonSize);

        Assert.GreaterOrEqual(label.xMin, row.xMin);
        Assert.LessOrEqual(label.xMax, row.xMax, "label runs past the right end of the bet row");
        Assert.LessOrEqual(label.height, row.height);
        Assert.IsFalse(label.Overlaps(plus), "label overlaps the + button");
    }

    [Test]
    public void MultiplierTextFitsTheLabelBox()
    {
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Vector2 box = RoomEntryBetRowLayout.MultiplierSize;
        float valueWidth = PreferredWidth(font, "x4", RoomEntryBetRowLayout.MultiplierValueFontSize);
        float captionWidth = PreferredWidth(font, "POTION", RoomEntryBetRowLayout.MultiplierCaptionFontSize);
        TestContext.WriteLine($"x4 {valueWidth:0.0}, POTION {captionWidth:0.0}, box {box.x}");

        Assert.LessOrEqual(valueWidth, box.x, "x4 is wider than the label box");
        Assert.LessOrEqual(captionWidth, box.x, "POTION is wider than the label box");

        float lines = (RoomEntryBetRowLayout.MultiplierValueFontSize + RoomEntryBetRowLayout.MultiplierCaptionFontSize) * 1.15f * RoomEntryBetRowLayout.MultiplierLineSpacing;
        Assert.LessOrEqual(lines, box.y, "two lines are taller than the label box");
    }

    [TestCaseSource(typeof(StageFitTests), nameof(StageFitTests.Devices))]
    public void PotionCaptionIsReadable(StageFitTests.Device device)
    {
        Vector2 root = StageFit.CanvasSizeFor(device.Screen, Reference, Match);
        StageFit.Result fit = StageFit.Compute(root, device.Screen, device.SafeArea, Stage, SafePadding, fillsViewport: false);
        float screenPixelsPerStageUnit = fit.Scale * (device.Screen.x / root.x);
        float captionPixels = RoomEntryBetRowLayout.MultiplierCaptionFontSize * screenPixelsPerStageUnit;
        TestContext.WriteLine($"{device.Name}: POTION caption {captionPixels:0.0}px");

        Assert.GreaterOrEqual(captionPixels, MinCaptionScreenPixels, $"{device.Name}: caption is {captionPixels:0.0} screen px");
    }

    private static float PreferredWidth(Font font, string text, int size)
    {
        TextGenerationSettings settings = new TextGenerationSettings
        {
            font = font,
            fontSize = size,
            fontStyle = FontStyle.Bold,
            scaleFactor = 1f,
            richText = false,
            horizontalOverflow = HorizontalWrapMode.Overflow,
            verticalOverflow = VerticalWrapMode.Overflow,
            generationExtents = new Vector2(1000f, 200f),
            pivot = new Vector2(0.5f, 0.5f),
            color = Color.white,
            lineSpacing = 1f,
            updateBounds = true,
        };

        return new TextGenerator().GetPreferredWidth(text, settings);
    }
}
