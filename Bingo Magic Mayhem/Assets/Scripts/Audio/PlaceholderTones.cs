using System.Collections.Generic;
using UnityEngine;

namespace BingoMagicMayhem.Audio
{
    // Simple generated chimes used until a real file exists for a sound, so every event can be heard and tested now.
    public static class PlaceholderTones
    {
        public const int SampleRate = 22050;

        private readonly struct Note
        {
            public readonly float Frequency;
            public readonly float Start;
            public readonly float Length;

            public Note(float frequency, float start, float length)
            {
                Frequency = frequency;
                Start = start;
                Length = length;
            }
        }

        public static float[] Render(GameSound sound)
        {
            List<Note> notes = GetNotes(sound);
            float duration = 0f;
            foreach (Note note in notes)
            {
                duration = Mathf.Max(duration, note.Start + note.Length);
            }

            float[] samples = new float[Mathf.CeilToInt(duration * SampleRate)];
            foreach (Note note in notes)
            {
                AddNote(samples, note);
            }

            float peak = 0f;
            foreach (float sample in samples)
            {
                peak = Mathf.Max(peak, Mathf.Abs(sample));
            }

            float gain = peak > 0f ? 0.5f / peak : 0f;
            for (int index = 0; index < samples.Length; index++)
            {
                samples[index] *= gain;
            }

            return samples;
        }

        // A soft bell: a sine with a quiet octave, a short fade in, and a decay that reaches silence.
        private static void AddNote(float[] samples, Note note)
        {
            int first = Mathf.RoundToInt(note.Start * SampleRate);
            int count = Mathf.RoundToInt(note.Length * SampleRate);
            for (int index = 0; index < count && first + index < samples.Length; index++)
            {
                float time = (float)index / SampleRate;
                float progress = (float)index / count;
                float envelope = Mathf.Min(1f, time / 0.005f) * (1f - progress) * (1f - progress);
                float phase = 2f * Mathf.PI * note.Frequency * time;
                samples[first + index] += (Mathf.Sin(phase) + 0.3f * Mathf.Sin(phase * 2f)) * envelope;
            }
        }

        private static List<Note> GetNotes(GameSound sound)
        {
            const float c5 = 523.25f, e5 = 659.25f, g5 = 783.99f, a5 = 880f, c6 = 1046.5f, e6 = 1318.5f, g6 = 1568f;
            switch (sound)
            {
                case GameSound.ButtonTap: return Sequence(0f, 0.07f, a5);
                case GameSound.Portal: return Sequence(0.07f, 0.4f, c5, e5, g5, c6);
                case GameSound.BallCalled: return Sequence(0.09f, 0.25f, g5, c6);
                case GameSound.Daub: return Sequence(0f, 0.14f, e6);
                case GameSound.WrongDaub: return Sequence(0.1f, 0.16f, 233f, 196f);
                case GameSound.FreeDaub: return Sequence(0.06f, 0.25f, e6, g6, e6, g6);
                case GameSound.PowerUpReady: return Sequence(0.08f, 0.3f, e5, a5);
                case GameSound.PowerUpUsed: return Sequence(0.05f, 0.3f, c5, g5, c6, g6);
                case GameSound.SigilTriggered: return Sequence(0.07f, 0.35f, a5, c6, e6);
                case GameSound.Bingo: return Sequence(0.11f, 0.5f, c5, e5, g5, c6, e6);
                case GameSound.Jackpot: return Sequence(0.1f, 0.7f, c5, e5, g5, c6, g5, c6, e6, g6);
                case GameSound.CountdownTick: return Sequence(0f, 0.1f, g5);
                case GameSound.RoundComplete: return Sequence(0.15f, 0.6f, g5, e5, g5, c6);
                case GameSound.RewardCollect: return Sequence(0.05f, 0.3f, g5, a5, c6, e6);
                case GameSound.CardReveal: return Sequence(0.12f, 0.4f, e5, g5, c6);
                case GameSound.WheelWin: return Sequence(0.09f, 0.6f, g5, c6, e6, g6);
                case GameSound.RoomRestored: return Sequence(0.14f, 0.9f, c5, g5, e5, c6, g5, e6);
                case GameSound.WheelSpin: return WheelTicks();
                default: return Sequence(0f, 0.1f, c5);
            }
        }

        private static List<Note> Sequence(float gap, float length, params float[] frequencies)
        {
            List<Note> notes = new List<Note>();
            for (int index = 0; index < frequencies.Length; index++)
            {
                notes.Add(new Note(frequencies[index], index * gap, length));
            }

            return notes;
        }

        // Ticks that slow down as the wheel does.
        private static List<Note> WheelTicks()
        {
            List<Note> notes = new List<Note>();
            float gap = 0.05f;
            for (float time = 0f; time < 1.25f; time += gap)
            {
                notes.Add(new Note(1200f, time, 0.04f));
                gap *= 1.1f;
            }

            return notes;
        }
    }
}