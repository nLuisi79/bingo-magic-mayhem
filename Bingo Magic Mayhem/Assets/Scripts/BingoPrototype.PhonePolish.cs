using BingoMagicMayhem.Infrastructure;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Phone behaviour for the closed beta (Docs/22_BETA_TESTER_READINESS.md): 60 fps, save when the app is backgrounded,
// Android back button, frame-rate stats for the Tester Report, and one-time first-player tips.
public partial class BingoPrototype
{
    private const int TargetFrameRate = 60;
    private const string QuitConfirmModalName = "QuitConfirmModal";
    private const string FirstTimeTipModalName = "FirstTimeTipModal";

    private PrototypeScreen currentScreen = PrototypeScreen.None;
    private bool tipCheckPending;
    private bool prototypeStateLoaded;
    private readonly FrameStats roundFrameStats = new FrameStats();
    private readonly FrameStats sessionFrameStats = new FrameStats();

    private static void ApplyPhoneFrameRate()
    {
        // Android defaults to 30 fps unless asked; daubing and animations feel much smoother at 60.
        QualitySettings.vSyncCount = 0;
        // In a browser the page's own refresh loop sets the pace; -1 is Unity's recommended web setting.
        Application.targetFrameRate = WebBridge.IsWeb ? -1 : TargetFrameRate;
    }

    // Each top-level screen builder calls this first.
    private void EnterScreen(PrototypeScreen screen)
    {
        currentScreen = screen;
        tipCheckPending = true;
    }

    private void TickPhonePolish()
    {
        WebBridge.FlushIfDirty();
        float delta = Time.unscaledDeltaTime;
        sessionFrameStats.Add(delta);
        if (roundFlow != null && roundFlow.IsActive)
        {
            roundFrameStats.Add(delta);
        }

        if (!prototypeStateLoaded || contentRoot == null)
        {
            return;
        }

        if (tipCheckPending)
        {
            tipCheckPending = false;
            ShowFirstTimeTipIfAny();
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            HandleBackButton();
        }
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused)
        {
            SaveForBackground();
        }
    }

    private void OnApplicationQuit()
    {
        SaveForBackground();
    }

    // Browsers never send a pause; switching tabs or windows shows up as focus loss instead.
    private void OnApplicationFocus(bool focused)
    {
        if (!focused && WebBridge.IsWeb)
        {
            SaveForBackground();
        }
    }

    // Android may close a backgrounded app without warning; flush what is in memory first.
    private void SaveForBackground()
    {
        if (!prototypeStateLoaded)
        {
            return; // never write defaults over a save that has not loaded yet
        }

        try
        {
            inventory?.Save();
            rewards?.Save();
            DurablePrefs.Save();
            TesterReportLog.RecordEvent(sessionFrameStats.Summary("session so far"));
            WebBridge.FlushIfDirty(force: true);
        }
        catch (System.Exception exception)
        {
            Debug.LogWarning("Background save failed: " + exception.Message);
        }
    }

    private void TrackTesterRoundPerformance(string eventName)
    {
        if (eventName == PrototypeAnalyticsEvents.RoundStarted)
        {
            roundFrameStats.Reset();
        }
        else if (eventName == PrototypeAnalyticsEvents.RoundCompleted)
        {
            TesterReportLog.RecordEvent(roundFrameStats.Summary($"{selectedCardCount}-card round"));
        }
    }

    private string TesterDeviceSummary()
    {
        return TesterReportLog.DeviceSummary() + "\n" + sessionFrameStats.Summary("this session");
    }

    // ---- Back button ----

    private void HandleBackButton()
    {
        Transform modal = FindTopModal();
        bool roundEndOpen = currentScreen == PrototypeScreen.Gameplay && IsRoundEndScreenOpen();
        switch (PhoneNavigation.Resolve(currentScreen, modal != null, roundFlow != null && roundFlow.IsActive, roundEndOpen))
        {
            case BackAction.CloseModal:
                DismissModal(modal);
                break;
            case BackAction.ConfirmQuit:
                BuildQuitConfirmUi();
                break;
            case BackAction.GoToWorldMap:
                BuildWorldMapUi();
                break;
            case BackAction.GoToRealmMap:
                BuildRealmMapUi();
                break;
            case BackAction.GoToRoomEntry:
                BuildLobbyUi();
                break;
            case BackAction.GoToDen:
                BuildPlayerDenUi();
                break;
        }
    }

    private Transform FindTopModal()
    {
        for (int index = contentRoot.childCount - 1; index >= 0; index--)
        {
            Transform child = contentRoot.GetChild(index);
            if (child.gameObject.activeInHierarchy && child.name.Contains("Modal"))
            {
                return child;
            }
        }

        return null;
    }

    // Presses the pop-up's own Close/Back/OK button so it closes exactly as a tap would.
    private void DismissModal(Transform modal)
    {
        Button best = null;
        int bestRank = int.MaxValue;
        foreach (Button button in modal.GetComponentsInChildren<Button>())
        {
            if (!button.interactable || !button.gameObject.activeInHierarchy)
            {
                continue;
            }

            Text label = button.GetComponentInChildren<Text>();
            int rank = PhoneNavigation.DismissRank(label != null ? label.text : button.name);
            if (rank >= 0 && rank < bestRank)
            {
                best = button;
                bestRank = rank;
            }
        }

        if (best != null)
        {
            best.onClick.Invoke();
            return;
        }

        if (modal.name == TesterModalName || modal.name == QuitConfirmModalName || modal.name == FirstTimeTipModalName)
        {
            Destroy(modal.gameObject);
        }
    }

    private void BuildQuitConfirmUi()
    {
        GameObject panel = CreateModalShell(QuitConfirmModalName, 620, 300, new Color(0.08f, 0.04f, 0.14f, 0.98f));
        CreateAnchoredText(panel.transform, "Leave Bingo Magic Mayhem?", 30, FontStyle.Bold, new Color(1f, 0.9f, 0.32f), 560, 44, 0f, 80f);
        CreateAnchoredText(panel.transform, "Your progress is saved on this phone.", 18, FontStyle.Bold, new Color(0.86f, 0.82f, 0.95f), 560, 30, 0f, 30f);
        Button quit = CreateAnchoredButton(panel.transform, "Quit", 22, 180, 50, new Color(0.45f, 0.08f, 0.12f), -110f, -70f);
        quit.onClick.AddListener(() =>
        {
            SaveForBackground();
            Application.Quit();
        });

        Button stay = CreateAnchoredButton(panel.transform, "Stay", 22, 180, 50, new Color(0.12f, 0.55f, 0.08f), 110f, -70f);
        stay.onClick.AddListener(() => Destroy(panel));
    }

    // ---- First-time tips ----

    // A new player reads the card screen's tip before any number is called. The pending check matters because the
    // caller ticks before the tip opens, and the first call is due at once.
    private bool AreCallsPausedForTip()
    {
        return currentScreen == PrototypeScreen.Gameplay
            && (tipCheckPending || (contentRoot != null && contentRoot.Find(FirstTimeTipModalName) != null));
    }

    // A tip left open through the whole round has been seen; take it away so it cannot cover Collect.
    private void CloseFirstTimeTipForRoundEnd()
    {
        Transform tip = contentRoot != null ? contentRoot.Find(FirstTimeTipModalName) : null;
        if (tip == null)
        {
            return;
        }

        FirstTimeTips.MarkSeen(FirstTimeTips.NextFor(currentScreen));
        tip.gameObject.SetActive(false); // stops taking taps this frame; Destroy waits until the end of it
        Destroy(tip.gameObject);
    }

    private void ShowFirstTimeTipIfAny()
    {
        if (currentScreen == PrototypeScreen.Gameplay && IsRoundEndScreenOpen())
        {
            return; // nothing may cover Collect
        }

        if (contentRoot.Find(FirstTimeTipModalName) != null || FindTopModal() != null)
        {
            return; // never stack a tip on another pop-up; it shows next time the screen opens
        }

        FirstTimeTips.Tip tip = FirstTimeTips.NextFor(currentScreen);
        if (tip == null)
        {
            return;
        }

        GameObject panel = CreateModalShell(FirstTimeTipModalName, 820, 250, new Color(0.1f, 0.05f, 0.18f, 0.97f));
        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.anchoredPosition = new Vector2(0f, -250f);
        Outline outline = panel.AddComponent<Outline>();
        outline.effectColor = new Color(1f, 0.85f, 0.35f, 0.9f);
        outline.effectDistance = new Vector2(3f, -3f);

        CreateAnchoredText(panel.transform, tip.Title, 26, FontStyle.Bold, new Color(1f, 0.9f, 0.32f), 760, 36, 0f, 82f);
        Text body = CreateAnchoredText(panel.transform, tip.Body, 19, FontStyle.Bold, Color.white, 760, 90, 0f, 20f);
        body.alignment = TextAnchor.MiddleCenter;

        Button gotIt = CreateAnchoredButton(panel.transform, "Got it", 20, 180, 46, new Color(0.12f, 0.55f, 0.08f), 110f, -76f);
        gotIt.onClick.AddListener(() =>
        {
            FirstTimeTips.MarkSeen(tip);
            Destroy(panel);
        });

        Button skip = CreateAnchoredButton(panel.transform, "Skip all tips", 17, 200, 46, new Color(0.25f, 0.22f, 0.3f), -120f, -76f);
        skip.onClick.AddListener(() =>
        {
            FirstTimeTips.SkipAll();
            Destroy(panel);
        });
    }
}
