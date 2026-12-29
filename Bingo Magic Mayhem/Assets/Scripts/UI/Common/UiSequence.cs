using System;
using System.Collections.Generic;
using UnityEngine;

namespace BingoMagicMayhem.UI.Common
{
    // Plays timed steps on the panel it is attached to, and disappears with that panel. Every step always finishes
    // on progress 1, so nothing can be left half shown.
    [DisallowMultipleComponent]
    public sealed class UiSequence : MonoBehaviour
    {
        // Building a screen can take a long frame; counting it in full would skip the start of the animation.
        private const float MaxFrameSeconds = 0.05f;

        private sealed class Step
        {
            public float Delay;
            public float Duration;
            public Action<float> Apply;
        }

        private readonly List<Step> steps = new List<Step>();
        private float elapsed;

        public bool IsFinished => steps.Count == 0;

        // Applies progress 0 straight away, so the starting look is in place before the first frame.
        public void Add(float delay, float duration, Action<float> apply)
        {
            apply(0f);
            steps.Add(new Step { Delay = elapsed + delay, Duration = duration, Apply = apply });
        }

        public void AddCue(float delay, Action action)
        {
            steps.Add(new Step { Delay = elapsed + delay, Duration = 0f, Apply = _ => action() });
        }

        public void Advance(float seconds)
        {
            elapsed += seconds;
            for (int index = 0; index < steps.Count; index++)
            {
                Step step = steps[index];
                if (elapsed < step.Delay)
                {
                    continue;
                }

                float progress = step.Duration <= 0f ? 1f : Mathf.Clamp01((elapsed - step.Delay) / step.Duration);
                if (progress >= 1f)
                {
                    steps.RemoveAt(index);
                    index--;
                }

                step.Apply(progress);
            }
        }

        private void Update()
        {
            if (steps.Count > 0)
            {
                Advance(Mathf.Min(Time.unscaledDeltaTime, MaxFrameSeconds));
            }
        }
    }

    public static class UiMotion
    {
        // Slows into the final number, and lands on it exactly.
        public static int CountUp(int target, float progress)
        {
            if (progress >= 1f)
            {
                return target;
            }

            float remaining = 1f - Mathf.Clamp01(progress);
            return Mathf.FloorToInt(target * (1f - remaining * remaining * remaining));
        }

        // 0 to 1 with a small overshoot near the end.
        public static float Pop(float progress)
        {
            if (progress <= 0f)
            {
                return 0f;
            }

            if (progress >= 1f)
            {
                return 1f;
            }

            const float overshoot = 1.7f;
            float shifted = progress - 1f;
            return 1f + (overshoot + 1f) * shifted * shifted * shifted + overshoot * shifted * shifted;
        }

        // Width of a card while it turns over: full, edge-on at the halfway point, full.
        public static float FlipWidth(float progress)
        {
            return Mathf.Abs(Mathf.Cos(Mathf.Clamp01(progress) * Mathf.PI));
        }
    }
}