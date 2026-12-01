using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Closed-beta tester tools (Docs/22_BETA_TESTER_READINESS.md): version label + feedback entry on every screen,
// "Coming soon" cards for unfinished features, and the local Tester Report page in Prototype Settings.
public partial class BingoPrototype
{
    private const string TesterOverlayName = "TesterOverlayCanvas";
    private const string TesterModalName = "TesterModal";
    private Text testerVersionText;

    private void InstallTesterTools()
    {
        TesterReportLog.Install(BingoMagicMayhem.Infrastructure.SaveLocation.Root);
        EnsureTesterOverlay();
    }

    // Separate top-most canvas so the label survives every screen rebuild. Tapping it opens the feedback note.
    private void EnsureTesterOverlay()
    {
        if (testerVersionText == null)
        {
            GameObject canvasObject = new GameObject(TesterOverlayName, typeof(RectTransform));
            DontDestroyOnLoad(canvasObject);
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            ConfigureCanvasScaler(canvasObject.AddComponent<CanvasScaler>());
            canvasObject.AddComponent<GraphicRaycaster>();

            GameObject labelObject = new GameObject("TesterVersionLabel", typeof(RectTransform));
            labelObject.transform.SetParent(canvasObject.transform, false);
            RectTransform rect = labelObject.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
            rect.anchoredPosition = new Vector2(36f, 14f);
            rect.sizeDelta = new Vector2(520f, 40f);

            testerVersionText = labelObject.AddComponent<Text>();
            testerVersionText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            testerVersionText.fontSize = 20;
            testerVersionText.fontStyle = FontStyle.Bold;
            testerVersionText.alignment = TextAnchor.LowerLeft;
            testerVersionText.color = new Color(1f, 1f, 1f, 0.7f);
            Outline outline = labelObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.6f);

            Button button = labelObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() =>
            {
                if (TesterBuild.IsActive)
                {
                    BuildTesterFeedbackUi();
                }
            });
        }

        RefreshTesterOverlay();
    }

    private void RefreshTesterOverlay()
    {
        if (testerVersionText == null)
        {
            return;
        }

        testerVersionText.text = TesterBuild.IsActive ? TesterBuild.VersionLabel() + "  |  tap for feedback" : TesterBuild.VersionLabel();
        testerVersionText.raycastTarget = TesterBuild.IsActive;
    }

    // Opens the feature, or a "Coming soon" card if it is held back in tester builds.
    private System.Action TesterGated(TesterFeature feature, System.Action open)
    {
        return () =>
        {
            if (TesterBuild.IsComingSoon(feature))
            {
                TesterReportLog.RecordEvent("coming_soon_opened:" + feature);
                BuildComingSoonUi(feature);
                return;
            }

            open?.Invoke();
        };
    }

    private string TesterGatedSubtitle(TesterFeature feature, string subtitle)
    {
        return TesterBuild.IsComingSoon(feature) ? "Coming soon" : subtitle;
    }

    private void BuildComingSoonUi(TesterFeature feature)
    {
        RemoveTesterModal();
        GameObject panel = CreateModalShell(TesterModalName, 720, 380, new Color(0.08f, 0.04f, 0.14f, 0.98f));
        CreateAnchoredText(panel.transform, TesterBuild.DisplayName(feature).ToUpperInvariant(), 34, FontStyle.Bold, new Color(1f, 0.9f, 0.32f), 640, 48, 0f, 120f);
        CreateAnchoredText(panel.transform, "Coming soon", 26, FontStyle.Bold, Color.white, 640, 40, 0f, 62f);
        CreateAnchoredText(panel.transform, "This part of the game isn't ready for testing yet. Thanks for checking it out! Tap the version label in the corner if you have ideas for it.", 18, FontStyle.Bold, new Color(0.86f, 0.82f, 0.95f), 620, 90, 0f, -14f);
        Button close = CreateAnchoredButton(panel.transform, "OK", 22, 200, 50, new Color(0.35f, 0.12f, 0.62f), 0f, -130f);
        close.onClick.AddListener(RemoveTesterModal);
    }

    private void BuildTesterFeedbackUi()
    {
        if (contentRoot == null)
        {
            return;
        }

        RemoveTesterModal();
        string context = GetTesterContext();
        GameObject panel = CreateModalShell(TesterModalName, 820, 520, new Color(0.08f, 0.04f, 0.14f, 0.985f));
        CreateAnchoredText(panel.transform, "TESTER FEEDBACK", 32, FontStyle.Bold, new Color(1f, 0.9f, 0.32f), 740, 44, 0f, 206f);
        CreateAnchoredText(panel.transform, "What felt confusing, broken or fun? Notes stay on this device until you send the Tester Report (Settings > Tester Report).", 17, FontStyle.Bold, new Color(0.86f, 0.82f, 0.95f), 740, 50, 0f, 156f);
        CreateAnchoredText(panel.transform, "Where: " + context, 15, FontStyle.Bold, new Color(0.7f, 0.85f, 1f), 740, 24, 0f, 116f);

        InputField input = CreateAnchoredInputField(panel.transform, "TesterFeedbackInput", "Type your note...", 720, 200, 0f, -8f);
        input.characterLimit = 500;
        input.lineType = InputField.LineType.MultiLineNewline;

        Text status = CreateAnchoredText(panel.transform, "", 16, FontStyle.Bold, new Color(0.55f, 0.95f, 0.6f), 740, 24, 0f, -132f);
        Button save = CreateAnchoredButton(panel.transform, "Save Note", 20, 220, 50, new Color(0.12f, 0.55f, 0.08f), -130f, -196f);
        save.onClick.AddListener(() =>
        {
            if (TesterReportLog.AddNote(input.text, context))
            {
                input.text = string.Empty;
                status.text = $"Saved. {TesterReportLog.NoteCount} note(s) on this device.";
            }
            else
            {
                status.text = "Type a note first.";
            }
        });

        Button close = CreateAnchoredButton(panel.transform, "Close", 20, 180, 50, new Color(0.18f, 0.16f, 0.22f), 130f, -196f);
        close.onClick.AddListener(RemoveTesterModal);
        EventSystem.current?.SetSelectedGameObject(input.gameObject);
    }

    private void BuildTesterReportUi(bool returnToMap)
    {
        RemoveDevSettingsModal();
        GameObject panel = CreateAnchoredPanel(contentRoot, "DevSettingsModal", new Color(0.08f, 0.03f, 0.13f, 0.98f), 940, 700, 0f, -18f);
        Color gold = new Color(1f, 0.9f, 0.32f);
        Color muted = new Color(0.86f, 0.82f, 0.95f);
        CreateAnchoredText(panel.transform, "TESTER REPORT", 32, FontStyle.Bold, gold, 820, 44, 0f, 302f);
        CreateAnchoredText(panel.transform, $"{TesterReportLog.NoteCount} feedback note(s)  |  {TesterReportLog.ErrorCount} recent error(s). Copy the report and paste it into a message to the team.", 16, FontStyle.Bold, muted, 840, 44, 0f, 258f);

        string report = TesterReportLog.BuildReport(TesterDeviceSummary());
        Text preview = CreateAnchoredText(panel.transform, Head(report, 1800), 13, FontStyle.Normal, Color.white, 840, 440, 0f, 20f);
        preview.alignment = TextAnchor.UpperLeft;
        preview.verticalOverflow = VerticalWrapMode.Truncate;

        bool web = WebBridge.IsWeb;
        string where = web ? "Saved in this browser (clearing site data erases it)." : "Saved on this phone at: " + TesterReportLog.FilePath;
        Text status = CreateAnchoredText(panel.transform, where, 12, FontStyle.Bold, muted, 840, 36, 0f, -226f);

        // Web adds a "Save as File" button, so the row is laid out tighter there.
        float[] x = web ? new[] { -350f, -170f, 5f, 190f, 355f } : new[] { -330f, 0f, -120f, 100f, 310f };
        Button copy = CreateAnchoredButton(panel.transform, "Copy Report", 18, web ? 170 : 200, 46, new Color(0.12f, 0.55f, 0.08f), x[0], -290f);
        copy.onClick.AddListener(() =>
        {
            bool copied = WebBridge.CopyToClipboard(TesterReportLog.BuildReport(TesterDeviceSummary()));
            status.text = copied
                ? "Copied. Paste it into a text or email to the team."
                : "Couldn't reach the clipboard. Use Save as File and attach the file instead.";
        });

        if (web)
        {
            Button download = CreateAnchoredButton(panel.transform, "Save as File", 18, 170, 46, new Color(0.1f, 0.4f, 0.55f), x[1], -290f);
            download.onClick.AddListener(() =>
            {
                WebBridge.DownloadText("bmm-tester-report.txt", TesterReportLog.BuildReport(TesterDeviceSummary()));
                status.text = "Downloading bmm-tester-report.txt. Attach it to an email to the team.";
            });
        }

        Button note = CreateAnchoredButton(panel.transform, "Write Note", 18, web ? 160 : 180, 46, new Color(0.2f, 0.16f, 0.42f), x[2], -290f);
        note.onClick.AddListener(() =>
        {
            RemoveDevSettingsModal();
            BuildTesterFeedbackUi();
        });

        Button back = CreateAnchoredButton(panel.transform, "Back to Settings", 18, web ? 190 : 220, 46, new Color(0.35f, 0.12f, 0.62f), x[3], -290f);
        back.onClick.AddListener(() => BuildDevSettingsUi(returnToMap, devSettingsReturnToDen));
        Button close = CreateAnchoredButton(panel.transform, "Close", 18, web ? 120 : 150, 46, new Color(0.18f, 0.16f, 0.22f), x[4], -290f);
        close.onClick.AddListener(() => ReturnFromDevSettings(returnToMap));
    }

    private void ToggleTesterPreview(bool returnToMap)
    {
        TesterBuild.SetPreview(!TesterBuild.IsPreviewEnabled);
        RefreshTesterOverlay();
        BuildDevSettingsUi(returnToMap, devSettingsReturnToDen);
    }

    private string GetTesterContext()
    {
        RoomDefinition room = RealmContentCatalog.ActivePrototypeRoom;
        string realm = RealmContentCatalog.AllRealms[RealmContentCatalog.ActivePrototypeRealmIndex].Name;
        string screen = roundFlow != null && roundFlow.IsActive ? "in a round" : "menus";
        return $"{realm} / {room.Name} ({screen})";
    }

    private void RemoveTesterModal()
    {
        if (contentRoot == null)
        {
            return;
        }

        Transform existing = contentRoot.Find(TesterModalName);
        if (existing != null)
        {
            Destroy(existing.gameObject);
        }
    }

    private static string Head(string text, int maxChars)
    {
        return text.Length <= maxChars ? text : text.Substring(0, maxChars) + "\n... (Copy Report includes everything)";
    }
}
