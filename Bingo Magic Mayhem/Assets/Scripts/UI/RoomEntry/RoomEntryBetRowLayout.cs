using UnityEngine;

namespace BingoMagicMayhem.UI.RoomEntry
{
    // Bet row on the room entry screen, in 1600x900 stage units (centre-anchored). Shared by
    // BingoPrototype.RoomEntry and RoomEntryBetRowLayoutTests, which checks the row on every supported device.
    public static class RoomEntryBetRowLayout
    {
        public static readonly Vector2 RowSize = new Vector2(700f, 78f);
        public static readonly Vector2 RowPosition = new Vector2(0f, -405f);

        public static readonly Vector2 StepButtonSize = new Vector2(72f, 58f);
        public const float StepButtonX = 230f;

        public static readonly Vector2 BetTextSize = new Vector2(300f, 56f);

        // "xN / POTION" label to the right of the + button.
        public static readonly Vector2 MultiplierSize = new Vector2(80f, 62f);
        public const float MultiplierX = 308f;
        public const int MultiplierValueFontSize = 28;
        public const int MultiplierCaptionFontSize = 17;
        public const float MultiplierLineSpacing = 0.8f;

        public static string FormatMultiplier(int multiplier)
        {
            return $"<size={MultiplierValueFontSize}>x{multiplier}</size>\n<size={MultiplierCaptionFontSize}>POTION</size>";
        }

        public static Rect RectAt(float x, Vector2 size)
        {
            return new Rect(x - size.x * 0.5f, -size.y * 0.5f, size.x, size.y);
        }
    }
}
