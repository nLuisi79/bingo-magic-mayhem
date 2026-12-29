using System.Collections.Generic;
using BingoMagicMayhem.Audio;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Connects the game to GameAudio: tap sounds for every button, music by screen, and the volume rows in Profile settings.
public partial class BingoPrototype
{
    private readonly List<RaycastResult> tapSoundHits = new List<RaycastResult>();
    private bool tapSoundArmed;
    private Vector2 tapSoundStart;

    private void TickSound()
    {
        GameAudio.SetEnabled(prototypeSoundEnabled);
        GameAudio.SetMusic(currentScreen == PrototypeScreen.None
            ? MusicTrack.None
            : currentScreen == PrototypeScreen.Gameplay ? MusicTrack.Bingo : MusicTrack.Map);
        TickButtonTapSound();
    }

    // Watches taps in one place so new buttons get the sound without extra code. The button is found on press because
    // the tap itself often rebuilds the screen; a swipe is ignored.
    private void TickButtonTapSound()
    {
        Pointer pointer = Pointer.current;
        EventSystem eventSystem = EventSystem.current;
        if (pointer == null || eventSystem == null)
        {
            return;
        }

        Vector2 position = pointer.position.ReadValue();
        if (pointer.press.wasPressedThisFrame)
        {
            tapSoundStart = position;
            tapSoundArmed = IsTapSoundButton(eventSystem, position);
        }

        if (tapSoundArmed && pointer.press.wasReleasedThisFrame)
        {
            tapSoundArmed = false;
            if ((position - tapSoundStart).magnitude < Screen.height * 0.03f)
            {
                GameAudio.Play(GameSound.ButtonTap);
            }
        }
    }

    private bool IsTapSoundButton(EventSystem eventSystem, Vector2 position)
    {
        tapSoundHits.Clear();
        eventSystem.RaycastAll(new PointerEventData(eventSystem) { position = position }, tapSoundHits);
        if (tapSoundHits.Count == 0)
        {
            return false;
        }

        // Bingo squares have their own daub sounds.
        Button button = tapSoundHits[0].gameObject.GetComponentInParent<Button>();
        return button != null && button.interactable && !visibleCardCells.ContainsValue(button);
    }

    private void CreateVolumeRow(Transform parent, string label, float y, System.Func<int> getVolume, System.Action<int> step)
    {
        GameObject row = CreateProfileOptionRowPanel(parent, $"Preference_{label}", 360f, 48f, 0f, y);
        CreateProfileOptionRowLabel(row.transform, label, 18, Color.white, 170, 24, -84f);
        Text value = CreateProfileOptionRowValue(row.transform, $"{getVolume()}%", 17, Color.white, 62, 24, 91f);
        Color buttonColor = new Color(0.35f, 0.12f, 0.62f);
        Button down = CreateAnchoredButton(row.transform, "-", 24, 44, 38, buttonColor, 36f, 0f);
        Button up = CreateAnchoredButton(row.transform, "+", 24, 44, 38, buttonColor, 146f, 0f);
        down.onClick.AddListener(() =>
        {
            step(-1);
            value.text = $"{getVolume()}%";
        });
        up.onClick.AddListener(() =>
        {
            step(1);
            value.text = $"{getVolume()}%";
        });
    }
}