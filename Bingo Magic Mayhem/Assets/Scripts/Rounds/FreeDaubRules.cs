using System.Collections.Generic;
using UnityEngine;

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

        // The squares a wild daub marks, as (card, row, column): the chosen one, plus the same number on every
        // other board when the player upgraded the wild to all boards.
        public static List<Vector3Int> GetWildTargets(PlayerCardSet cards, int cardIndex, int row, int column, bool allBoards)
        {
            List<Vector3Int> targets = new List<Vector3Int> { new Vector3Int(cardIndex, row, column) };
            if (!allBoards)
            {
                return targets;
            }

            int number = cards.GetNumber(cardIndex, row, column);
            for (int card = 0; card < cards.Count; card++)
            {
                for (int r = 0; card != cardIndex && r < BingoRoomRules.BoardSize; r++)
                {
                    for (int c = 0; c < BingoRoomRules.BoardSize; c++)
                    {
                        bool isFreeSpace = r == 2 && c == 2;
                        if (!isFreeSpace && cards.GetNumber(card, r, c) == number && !cards.IsMarked(card, r, c))
                        {
                            targets.Add(new Vector3Int(card, r, c));
                        }
                    }
                }
            }

            return targets;
        }

        // The upgrade is only charged when it does more than the free wild would.
        public static int GetWildCost(int targetCount, int allBoardsCost)
        {
            return targetCount > 1 ? allBoardsCost : 0;
        }
    }
}