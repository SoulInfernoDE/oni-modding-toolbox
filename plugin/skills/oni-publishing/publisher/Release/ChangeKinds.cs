namespace OniPublish.Release;

/// <summary>The kinds a change note may have, and the headings they are listed under.</summary>
internal static class ChangeKinds
{
    /// <summary>A default that changed: listed under Changed, and marked for the mod (<see cref="ChangeNote.Mark"/>).</summary>
    public const string Default = "default";

    /// <summary>The headings in the order they are listed, each with the kinds under it.</summary>
    public static readonly IReadOnlyList<(string Heading, IReadOnlyList<string> Kinds)> Headings =
    [
        ("New", ["new"]),
        ("Changed", ["changed", Default]),
        ("Removed", ["removed"]),
        ("Fixed", ["fixed"]),
    ];

    public static bool IsKnown(string kind) => Headings.Any(h => h.Kinds.Contains(kind));

    public static string Names => string.Join(", ", Headings.SelectMany(h => h.Kinds));
}
