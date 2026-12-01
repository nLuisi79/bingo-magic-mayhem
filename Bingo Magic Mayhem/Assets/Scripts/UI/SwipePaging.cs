using System;
using UnityEngine;

// Horizontal swipe for paged strips such as the world-map portals (phones have no arrows to aim at comfortably).
// SwipeArea reports finger movement in the strip's own units. SwipePaging holds the pure rules, so they can be tested.
public static class SwipePaging
{
    // Content displacement (stage units) that counts as a deliberate swipe of one page even if the finger
    // hasn't passed halfway to the next page.
    public const float SwipeThreshold = 60f;

    // How far past either end the strip stretches as a fraction of the finger's travel (a soft edge, not a wall).
    public const float EdgeResistance = 0.35f;

    // pagePositions: content x for each page, in order (decreasing as you move right through the pages).
    // Returns the page to settle on after a drag that started on startIndex and moved the content by dragDistance.
    public static int ChooseIndex(float[] pagePositions, float currentPosition, int startIndex, float dragDistance)
    {
        if (pagePositions == null || pagePositions.Length == 0)
        {
            return 0;
        }

        int nearest = 0;
        for (int index = 1; index < pagePositions.Length; index++)
        {
            if (Mathf.Abs(pagePositions[index] - currentPosition) < Mathf.Abs(pagePositions[nearest] - currentPosition))
            {
                nearest = index;
            }
        }

        if (nearest == startIndex && Mathf.Abs(dragDistance) >= SwipeThreshold)
        {
            // Finger moved left (content moved left, negative) means "next".
            nearest = startIndex + (dragDistance < 0f ? 1 : -1);
        }

        return Mathf.Clamp(nearest, 0, pagePositions.Length - 1);
    }

    // Where the content sits while the finger is down: follows the finger, with resistance past the ends.
    public static float DragPosition(float rawPosition, float firstPagePosition, float lastPagePosition)
    {
        float max = Mathf.Max(firstPagePosition, lastPagePosition);
        float min = Mathf.Min(firstPagePosition, lastPagePosition);
        if (rawPosition > max)
        {
            return max + (rawPosition - max) * EdgeResistance;
        }

        if (rawPosition < min)
        {
            return min + (rawPosition - min) * EdgeResistance;
        }

        return rawPosition;
    }
}
