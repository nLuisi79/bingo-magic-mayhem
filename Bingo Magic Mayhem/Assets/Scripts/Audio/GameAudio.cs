using System;
using System.Collections.Generic;
using BingoMagicMayhem.Infrastructure;
using UnityEngine;

namespace BingoMagicMayhem.Audio
{
    public enum MusicTrack
    {
        None,
        Map,
        Bingo
    }

    // Plays sound effects and looping music. A missing effect uses a placeholder chime; missing music is silent.
    public sealed class GameAudio : MonoBehaviour
    {
        public const string SfxFolder = "audio/sfx/";
        public const string MusicFolder = "audio/music/";
        public const int VolumeStep = 10;

        // TODO(product): default volumes are first guesses; retune once the real audio files are in.
        private const int DefaultEffectsVolume = 80;
        private const int DefaultMusicVolume = 50;
        private const string EffectsVolumeKey = "BMM_Audio_EffectsVolume";
        private const string MusicVolumeKey = "BMM_Audio_MusicVolume";
        private const float MusicFadePerSecond = 1.5f;
        private const float RepeatGuardSeconds = 0.04f;

        private static GameAudio instance;
        private static bool soundEnabled = true;
        private static MusicTrack wantedTrack = MusicTrack.None;

        private readonly Dictionary<GameSound, AudioClip> clips = new Dictionary<GameSound, AudioClip>();
        private readonly Dictionary<GameSound, float> lastPlayed = new Dictionary<GameSound, float>();
        private AudioSource effects;
        private AudioSource music;
        private MusicTrack playingTrack = MusicTrack.None;
        private float musicFade;

        public static int EffectsVolume => Mathf.Clamp(DurablePrefs.GetInt(EffectsVolumeKey, DefaultEffectsVolume), 0, 100);
        public static int MusicVolume => Mathf.Clamp(DurablePrefs.GetInt(MusicVolumeKey, DefaultMusicVolume), 0, 100);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            soundEnabled = true;
            wantedTrack = MusicTrack.None;
        }

        public static void Play(GameSound sound)
        {
            if (!soundEnabled || !Application.isPlaying || EffectsVolume <= 0)
            {
                return;
            }

            GetInstance().PlayEffect(sound);
        }

        public static void SetEnabled(bool enabled)
        {
            soundEnabled = enabled;
            if (!enabled && instance != null)
            {
                instance.effects.Stop();
            }
        }

        public static void SetMusic(MusicTrack track)
        {
            wantedTrack = track;
            if (Application.isPlaying && track != MusicTrack.None)
            {
                GetInstance();
            }
        }

        public static void StepEffectsVolume(int direction)
        {
            SaveVolume(EffectsVolumeKey, StepVolume(EffectsVolume, direction));
        }

        public static void StepMusicVolume(int direction)
        {
            SaveVolume(MusicVolumeKey, StepVolume(MusicVolume, direction));
        }

        public static int StepVolume(int current, int direction)
        {
            return Mathf.Clamp(current + Math.Sign(direction) * VolumeStep, 0, 100);
        }

        // Quieter settings use a curve because hearing is not linear.
        public static float ToGain(int volumePercent)
        {
            float volume = Mathf.Clamp01(volumePercent / 100f);
            return volume * volume;
        }

        // ButtonTap -> button_tap
        public static string GetFileName(Enum value)
        {
            string name = value.ToString();
            System.Text.StringBuilder builder = new System.Text.StringBuilder();
            for (int index = 0; index < name.Length; index++)
            {
                if (index > 0 && char.IsUpper(name[index]))
                {
                    builder.Append('_');
                }

                builder.Append(char.ToLowerInvariant(name[index]));
            }

            return builder.ToString();
        }

        private static void SaveVolume(string key, int volume)
        {
            DurablePrefs.SetInt(key, volume);
            DurablePrefs.Save();
        }

        private static GameAudio GetInstance()
        {
            if (instance == null)
            {
                GameObject host = new GameObject("GameAudio");
                DontDestroyOnLoad(host);
                instance = host.AddComponent<GameAudio>();
                instance.effects = CreateSource(host, false);
                instance.music = CreateSource(host, true);
            }

            return instance;
        }

        private static AudioSource CreateSource(GameObject host, bool loop)
        {
            AudioSource source = host.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.loop = loop;
            return source;
        }

        private void PlayEffect(GameSound sound)
        {
            // Several squares can change in one frame; one copy of the sound is enough.
            float now = Time.unscaledTime;
            if (lastPlayed.TryGetValue(sound, out float previous) && now - previous < RepeatGuardSeconds)
            {
                return;
            }

            lastPlayed[sound] = now;
            effects.PlayOneShot(GetClip(sound), ToGain(EffectsVolume));
        }

        private AudioClip GetClip(GameSound sound)
        {
            if (clips.TryGetValue(sound, out AudioClip clip) && clip != null)
            {
                return clip;
            }

            clip = Resources.Load<AudioClip>(SfxFolder + GetFileName(sound));
            if (clip == null)
            {
                float[] samples = PlaceholderTones.Render(sound);
                clip = AudioClip.Create("placeholder_" + GetFileName(sound), samples.Length, 1, PlaceholderTones.SampleRate, false);
                clip.SetData(samples, 0);
            }

            clips[sound] = clip;
            return clip;
        }

        private void Update()
        {
            if (playingTrack != wantedTrack)
            {
                musicFade = Mathf.MoveTowards(musicFade, 0f, MusicFadePerSecond * Time.unscaledDeltaTime);
                if (musicFade <= 0f)
                {
                    playingTrack = wantedTrack;
                    music.Stop();
                    music.clip = playingTrack == MusicTrack.None
                        ? null
                        : Resources.Load<AudioClip>(MusicFolder + GetFileName(playingTrack));
                    if (music.clip != null)
                    {
                        music.Play();
                    }
                }
            }
            else
            {
                musicFade = Mathf.MoveTowards(musicFade, 1f, MusicFadePerSecond * Time.unscaledDeltaTime);
            }

            music.volume = soundEnabled ? musicFade * ToGain(MusicVolume) : 0f;
        }
    }
}