using System.Globalization;

namespace Api.Features.Auth;

/// <summary>
/// Who may sign in: a comma-separated list of GitHub user IDs, or everyone when it's empty. IDs, because someone else can
/// take over a login name that was given up. Taking someone off the list also ends their sessions.
/// </summary>
public sealed class AllowedUsers(string? setting)
{
    // A typo stops the app from starting, rather than letting in the wrong people.
    private readonly HashSet<long> _ids =
        [.. (setting ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(id => long.Parse(id, NumberStyles.None, CultureInfo.InvariantCulture))];

    public bool Includes(long gitHubId) => _ids.Count == 0 || _ids.Contains(gitHubId);
}

public sealed class NotAllowedException() : Exception("This GitHub user isn't on the list of people who may sign in.");
