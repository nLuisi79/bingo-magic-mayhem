using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

// Local tester report: recent errors, recent game events (names only, no payloads) and tester feedback notes.
// Kept on the device in tester_report.txt under Application.persistentDataPath. Nothing is uploaded; a tester copies
// the report from Prototype Settings > Tester Report and sends it to the team themselves.
// Privacy: no display names, friend names, free-form payloads or identifiers are recorded, only what the tester types
// into the feedback note.
public static class TesterReportLog
{
    public const string FileName = "tester_report.txt";
    public const int MaxErrors = 20;
    public const int MaxEvents = 40;
    public const int MaxNotes = 30;
    public const int MaxFileBytes = 256 * 1024;

    private static readonly object Gate = new object();
    private static readonly List<string> Errors = new List<string>();
    private static readonly List<string> Events = new List<string>();
    private static readonly List<string> Notes = new List<string>();
    private static string filePath;
    private static string lastErrorBody;
    private static bool installed;
    private static Func<DateTime> clock = () => DateTime.Now;

    public static string FilePath => filePath ?? string.Empty;
    public static int ErrorCount { get { lock (Gate) { return Errors.Count; } } }
    public static int NoteCount { get { lock (Gate) { return Notes.Count; } } }

    public static void Install(string directory)
    {
        lock (Gate)
        {
            filePath = Path.Combine(directory, FileName);
            TrimFileIfLarge();
            LoadNotes();
            if (!installed)
            {
                Application.logMessageReceivedThreaded += OnLog;
                installed = true;
            }
        }
    }

    // Tests only: detaches from Unity's log and clears memory.
    public static void ResetForTests(string directory, Func<DateTime> testClock = null)
    {
        lock (Gate)
        {
            if (installed)
            {
                Application.logMessageReceivedThreaded -= OnLog;
                installed = false;
            }

            Errors.Clear();
            Events.Clear();
            Notes.Clear();
            lastErrorBody = null;
            clock = testClock ?? (() => DateTime.Now);
            filePath = directory == null ? null : Path.Combine(directory, FileName);
        }
    }

    public static void RecordError(string message, string stackTrace)
    {
        string firstStackLine = FirstLine(stackTrace);
        string body = Clip(message ?? "", 300) + (firstStackLine.Length > 0 ? $"\n    at {Clip(firstStackLine, 200)}" : "");
        lock (Gate)
        {
            if (body == lastErrorBody)
            {
                return; // same error repeating every frame
            }

            lastErrorBody = body;
            string entry = $"{Stamp()} {body}";
            AddCapped(Errors, entry, MaxErrors);
            Append("ERROR " + entry);
        }
    }

    // Event names only (e.g. "round_started"); callers must never pass player-entered text here.
    public static void RecordEvent(string eventName)
    {
        if (string.IsNullOrWhiteSpace(eventName))
        {
            return;
        }

        lock (Gate)
        {
            AddCapped(Events, $"{Stamp()} {Clip(eventName.Trim(), 120)}", MaxEvents);
        }
    }

    public static bool AddNote(string text, string context)
    {
        string trimmed = (text ?? string.Empty).Trim();
        if (trimmed.Length == 0)
        {
            return false;
        }

        string entry = $"{Stamp()} [{Clip(context ?? "", 80)}] {Clip(trimmed.Replace("\r", " ").Replace("\n", " "), 500)}";
        lock (Gate)
        {
            AddCapped(Notes, entry, MaxNotes);
            Append("NOTE " + entry);
        }

        return true;
    }

    public static string BuildReport(string deviceSummary)
    {
        StringBuilder builder = new StringBuilder();
        builder.Append("Bingo Magic Mayhem tester report\n");
        builder.Append(TesterBuild.VersionLabel()).Append('\n');
        builder.Append(deviceSummary ?? "").Append('\n');
        builder.Append("Created ").Append(Stamp()).Append("\n\n");
        lock (Gate)
        {
            AppendSection(builder, "Feedback notes", Notes);
            AppendSection(builder, "Recent errors", Errors);
            AppendSection(builder, "Recent game events", Events);
        }

        return builder.ToString();
    }

    public static string DeviceSummary()
    {
        return $"{SystemInfo.deviceModel} | {SystemInfo.operatingSystem} | {Screen.width}x{Screen.height} | {SystemInfo.systemMemorySize} MB RAM";
    }

    private static void OnLog(string condition, string stackTrace, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
        {
            RecordError(condition, stackTrace);
        }
    }

    private static void AppendSection(StringBuilder builder, string title, List<string> lines)
    {
        builder.Append("== ").Append(title).Append(" (").Append(lines.Count).Append(")\n");
        if (lines.Count == 0)
        {
            builder.Append("none\n");
        }

        foreach (string line in lines)
        {
            builder.Append(line).Append('\n');
        }

        builder.Append('\n');
    }

    private static void AddCapped(List<string> list, string entry, int max)
    {
        list.Add(entry);
        if (list.Count > max)
        {
            list.RemoveAt(0);
        }
    }

    private static void Append(string line)
    {
        if (string.IsNullOrEmpty(filePath))
        {
            return;
        }

        try
        {
            File.AppendAllText(filePath, line + "\n", new UTF8Encoding(false));
            WebBridge.MarkStorageDirty();
        }
        catch (Exception)
        {
            // Never let the report break the game (and never log here: that would recurse into OnLog).
        }
    }

    private static void LoadNotes()
    {
        Notes.Clear();
        if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
        {
            return;
        }

        try
        {
            foreach (string line in File.ReadAllLines(filePath, new UTF8Encoding(false)))
            {
                if (line.StartsWith("NOTE ", StringComparison.Ordinal))
                {
                    AddCapped(Notes, line.Substring(5), MaxNotes);
                }
            }
        }
        catch (Exception)
        {
        }
    }

    private static void TrimFileIfLarge()
    {
        try
        {
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath) || new FileInfo(filePath).Length <= MaxFileBytes)
            {
                return;
            }

            string[] lines = File.ReadAllLines(filePath, new UTF8Encoding(false));
            List<string> kept = new List<string>();
            int bytes = 0;
            for (int index = lines.Length - 1; index >= 0 && bytes < MaxFileBytes / 2; index--)
            {
                kept.Insert(0, lines[index]);
                bytes += lines[index].Length + 1;
            }

            File.WriteAllLines(filePath, kept.ToArray(), new UTF8Encoding(false));
            WebBridge.MarkStorageDirty();
        }
        catch (Exception)
        {
        }
    }

    private static string Stamp()
    {
        return clock().ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
    }

    private static string FirstLine(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        int newline = text.IndexOf('\n');
        return (newline >= 0 ? text.Substring(0, newline) : text).Trim();
    }

    private static string Clip(string text, int max)
    {
        return text.Length <= max ? text : text.Substring(0, max) + "...";
    }
}
