using System.Text.RegularExpressions;
using ArchitectureTests.TestSupport;

namespace ArchitectureTests.Hosts;

/// <summary>
/// Spec identity/003 R-5: every staff area is checked by a permission the administrator can edit, never by a fixed
/// role. A group under <c>api/admin</c>, <c>api/work</c> or <c>api/mobile</c> names a section, a special action, or
/// the <c>Staff</c> policy; no module checks the built-in Seo or Manager roles by name.
/// </summary>
public sealed class PermissionCoverageTests
{
    private static readonly Regex StaffGroup = new("MapGroup\\(\"api/(admin|work|mobile)[^\"]*\"\\)[^;]*;", RegexOptions.Singleline);

    private static readonly string[] Checks =
        ["RequirePermission(", "RequireAnyPermission(", "RequireAuthorization(PolicyNames.Staff)"];

    [Fact]
    public void EveryStaffGroup_NamesAPermission()
    {
        var violations = EndpointFiles()
            .SelectMany(path => StaffGroup.Matches(File.ReadAllText(path))
                .Where(match => !Checks.Any(check => match.Value.Contains(check, StringComparison.Ordinal)))
                .Select(match => $"{Path.GetFileName(path)}: {match.Value.Split('"')[1]}"))
            .Order()
            .ToArray();

        Assert.Empty(violations);
    }

    [Fact]
    public void NoModule_ChecksABuiltInStaffRoleByName()
    {
        var violations = Directory
            .EnumerateFiles(Path.Combine(RepositoryRoot.Find(), "src", "Modules"), "*.cs", SearchOption.AllDirectories)
            .Where(path => !path.Split(Path.DirectorySeparatorChar).Any(s => s is "bin" or "obj" or "Migrations"))
            .Where(path => Regex.IsMatch(File.ReadAllText(path),
                "IsInRole\\(RoleNames\\.(Seo|Manager)\\)|RequireRole\\(|PolicyNames\\.(?!RequireAdminRole|Staff)\\w+"))
            .Select(Path.GetFileName)
            .Order()
            .ToArray();

        Assert.Empty(violations);
    }

    private static IEnumerable<string> EndpointFiles() =>
        Directory.EnumerateFiles(Path.Combine(RepositoryRoot.Find(), "src", "Modules"), "*.cs", SearchOption.AllDirectories)
            .Where(path => path.Split(Path.DirectorySeparatorChar).Contains("Endpoints"))
            .Where(path => !path.Split(Path.DirectorySeparatorChar).Any(s => s is "bin" or "obj"));
}
