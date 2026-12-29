namespace BingoMagicMayhem.Rounds
{
    // Where a power-up's random free daub may land. See Docs/LOCKED_DECISIONS.md, Power-Up System.
    public static class FreeDaubRules
    {
        // Called squares are excluded because the player can already daub them. Squares holding a dropped
        // sigil are excluded because a free daub would remove the sigil without triggering it.
        public static bool CanLandOn(bool isOpenSquare, bool isNumberCalled, bool holdsDroppedSigil)
        {
            return isOpenSquare && !isNumberCalled && !holdsDroppedSigil;
        }

        // A wild daub is only spent on an uncalled square. Tapping a called square is a normal daub.
        public static bool SpendsWildDaub(bool wildReady, bool isNumberCalled)
        {
            return wildReady && !isNumberCalled;
        }
    }
}