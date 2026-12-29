using System;
using System.Collections.Generic;
using BingoMagicMayhem.Audio;
using NUnit.Framework;
using UnityEngine;

public sealed class GameAudioTests
{
    [Test]
    public void EverySoundHasAnAudiblePlaceholderWithoutClicksOrClipping()
    {
        foreach (GameSound sound in Enum.GetValues(typeof(GameSound)))
        {
            float[] samples = PlaceholderTones.Render(sound);
            Assert.Greater(samples.Length, 0, sound.ToString());
            Assert.Less(samples.Length, PlaceholderTones.SampleRate * 2, $"{sound} is too long");
            float peak = 0f;
            foreach (float sample in samples)
            {
                peak = Mathf.Max(peak, Mathf.Abs(sample));
            }

            Assert.AreEqual(0.5f, peak, 0.001f, sound.ToString());
            Assert.Less(Mathf.Abs(samples[0]), 0.05f, $"{sound} starts with a click");
            Assert.Less(Mathf.Abs(samples[samples.Length - 1]), 0.05f, $"{sound} ends with a click");
        }
    }

    [Test]
    public void SoundFileNamesAreUniqueAndLowerCase()
    {
        Assert.AreEqual("button_tap", GameAudio.GetFileName(GameSound.ButtonTap));
        HashSet<string> names = new HashSet<string>();
        foreach (GameSound sound in Enum.GetValues(typeof(GameSound)))
        {
            Assert.IsTrue(names.Add(GameAudio.GetFileName(sound)), sound.ToString());
        }
    }

    [Test]
    public void VolumeStaysBetweenZeroAndOneHundred()
    {
        Assert.AreEqual(90, GameAudio.StepVolume(80, 1));
        Assert.AreEqual(100, GameAudio.StepVolume(100, 1));
        Assert.AreEqual(0, GameAudio.StepVolume(0, -1));
        Assert.AreEqual(0f, GameAudio.ToGain(0));
        Assert.AreEqual(1f, GameAudio.ToGain(100));
    }
}