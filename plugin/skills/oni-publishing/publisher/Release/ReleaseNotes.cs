namespace OniPublish.Release;

/// <summary>A release's notes, as CHANGELOG.md and the Workshop page show them.</summary>
internal static class ReleaseNotes
{
    /// <summary>Markdown for CHANGELOG.md, ending with a blank line. <paramref name="extra"/> is a line of its own after the notes.
    /// <paramref name="marks"/>: with the options each line is about in a comment (off for git's messages, which would show it).</summary>
    public static string ChangelogSection(string version, DateTime day, IReadOnlyList<ChangeNote> notes, string? extra, bool marks)
    {
        List<string> lines = [$"## v{version} - {day:yyyy-MM-dd}", ""];
        foreach ((string heading, IReadOnlyList<string> kinds) in ChangeKinds.Headings)
        {
            List<(ChangeNote Note, string Line)> items = [.. ChangeNote.Under(notes, kinds)];
            if (items.Count > 0)
            {
                lines.Add($"### {heading}");
                lines.AddRange(items.Select(item => $"- {item.Line}{(marks ? item.Note.Mark : "")}"));
                lines.Add("");
            }
        }
        if (!string.IsNullOrEmpty(extra))
        {
            lines.Add(extra);
            lines.Add("");
        }
        return string.Join('\n', lines);
    }

    /// <summary>Steam markup for the Workshop change note.</summary>
    public static string WorkshopNote(string version, IReadOnlyList<ChangeNote> notes, string? extra)
    {
        List<string> lines = [$"[b]v{version}[/b]"];
        foreach ((string heading, IReadOnlyList<string> kinds) in ChangeKinds.Headings)
        {
            List<(ChangeNote Note, string Line)> items = [.. ChangeNote.Under(notes, kinds)];
            if (items.Count > 0)
            {
                lines.Add($"{heading}:");
                lines.Add("[list]");
                lines.AddRange(items.Select(item => $"[*]{item.Line}"));
                lines.Add("[/list]");
            }
        }
        if (!string.IsNullOrEmpty(extra))
        {
            lines.Add(extra);
        }
        return string.Join('\n', lines);
    }
}
