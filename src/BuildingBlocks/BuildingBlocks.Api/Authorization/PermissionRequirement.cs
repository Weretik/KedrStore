using Microsoft.AspNetCore.Authorization;

namespace BuildingBlocks.Api.Authorization;

/// <summary>
/// What an endpoint needs (spec identity/003 R-5): a section, checked with the action of the HTTP method (or of
/// <see cref="PermissionActionMetadata"/>), whose <c>view</c> the reader sections may also give; or any one of
/// fixed codes. A requirement with neither asks only for a staff role. The Identity module checks it.
/// </summary>
public sealed class PermissionRequirement : IAuthorizationRequirement
{
    private PermissionRequirement(string? section, IReadOnlyList<string> readers, IReadOnlyList<string> anyOf)
    {
        Section = section;
        Readers = readers;
        AnyOf = anyOf;
    }

    public string? Section { get; }
    public IReadOnlyList<string> Readers { get; }
    public IReadOnlyList<string> AnyOf { get; }

    public static PermissionRequirement ForSection(string section, IReadOnlyList<string> readers) =>
        new(section, readers, []);

    public static PermissionRequirement ForAnyOf(IReadOnlyList<string> codes) => new(null, [], codes);

    public static PermissionRequirement ForStaff() => new(null, [], []);
}
