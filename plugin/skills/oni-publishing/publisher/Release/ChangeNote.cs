using System.Text;
using System.Text.RegularExpressions;

namespace OniPublish.Release;

/// <summary>
/// A change waiting for the next release: changes/&lt;topic&gt;.&lt;kind&gt;.md, holding one line or more for players (a
/// leading "- " is optional). One file per change, so agents working in parallel never conflict over them. A release
/// gathers them into CHANGELOG.md and the Workshop change note, and deletes them. A name may start with the options the
/// change is about, &lt;Option&gt;[+&lt;Option&gt;].&lt;topic&gt;.&lt;kind&gt;.md: CHANGELOG.md keeps them in a comment
/// (<see cref="Mark"/>), for a mod that shows its changes beside its options.
/// </summary>
/// <param name="File">The note's full path, or its path in the repository when read from a commit.</param>
/// <param name="Kind">One of <see cref="ChangeKinds"/>.</param>
/// <param name="Options">The options the change is about, joined with "+" as in the name; empty when the name has none.</param>
/// <param name="Lines">The lines for players, without list markers.</param>
internal sealed partial record ChangeNote(string File, string Kind, string Options, IReadOnlyList<string> Lines)
{
    /// <summary>The notes waiting in the working tree's changes folder, by file name. Refuses a file not named or filled as a note.</summary>
    public static IReadOnlyList<ChangeNote> InWorkingTree(string repo)
    {
        string folder = Path.Combine(repo, "changes");
        if (!Directory.Exists(folder))
        {
            return [];
        }
        List<ChangeNote> notes = [];
        IEnumerable<string> files = Directory.EnumerateFiles(folder, "*.md")
            .Where(f => !Path.GetFileName(f).Equals("README.md", StringComparison.OrdinalIgnoreCase))
            .Order(StringComparer.Ordinal);
        foreach (string file in files)
        {
            string name = Path.GetFileName(file);
            Match match = NoteFileName().Match(name);
            string kind = KindOf(match);
            if (!ChangeKinds.IsKnown(kind))
            {
                throw new PublishException($"changes/{name}: name it <topic>.<kind>.md or <Option>[+<Option>].<topic>.<kind>.md, kind one of: {ChangeKinds.Names}.");
            }
            List<string> lines = PlayerLines(System.IO.File.ReadAllLines(file, Encoding.UTF8));
            if (lines.Count == 0)
            {
                throw new PublishException($"changes/{name} is empty.");
            }
            notes.Add(new ChangeNote(file, kind, match.Groups["options"].Value, lines));
        }
        return notes;
    }

    /// <summary>The notes as they are in the tree of <paramref name="reference"/> (a note added in a commit is in that commit's tree).</summary>
    public static IReadOnlyList<ChangeNote> AtCommit(Git git, string reference)
    {
        List<ChangeNote> notes = [];
        IEnumerable<string> paths = git.Run("ls-tree", "-r", "--name-only", reference, "--", "changes/")
            .Where(p => p.EndsWith(".md", StringComparison.OrdinalIgnoreCase) && !p.EndsWith("README.md", StringComparison.OrdinalIgnoreCase));
        foreach (string path in paths)
        {
            Match match = NoteFileName().Match(Path.GetFileName(path));
            if (match.Success)
            {
                notes.Add(new ChangeNote(path, KindOf(match), match.Groups["options"].Value, PlayerLines(git.Run("show", $"{reference}:{path}"))));
            }
        }
        return notes;
    }

    /// <summary>The lines of <paramref name="notes"/> under one heading, each with its note, in order.</summary>
    public static IEnumerable<(ChangeNote Note, string Line)> Under(IEnumerable<ChangeNote> notes, IReadOnlyList<string> kinds) =>
        notes.Where(n => kinds.Contains(n.Kind)).SelectMany(n => n.Lines.Select(line => (n, line)));

    /// <summary>What follows each line in CHANGELOG.md, a comment no reader sees: the options, then the word "default"
    /// when a default changed. Empty when the note names no option.</summary>
    public string Mark => Options.Length == 0 ? "" : $" <!-- {Options}{(Kind == ChangeKinds.Default ? " " + ChangeKinds.Default : "")} -->";

    private static string KindOf(Match name) => name.Groups["kind"].Value.ToLowerInvariant();

    private static List<string> PlayerLines(IEnumerable<string> lines) =>
        [.. lines.Select(l => ListMarker().Replace(l, "").Trim()).Where(l => l.Length > 0)];

    /// <summary>Options are C# property names in capitals (PcHud+SteamDeck), so a topic with a dot in it stays a topic.</summary>
    [GeneratedRegex(@"^(?:(?<options>[A-Z][A-Za-z0-9]*(?:\+[A-Z][A-Za-z0-9]*)*)\.)?.+\.(?<kind>\w+)\.(?i:md)$", RegexOptions.ExplicitCapture)]
    private static partial Regex NoteFileName();

    [GeneratedRegex(@"^\s*[-*]\s+")]
    private static partial Regex ListMarker();
}
