namespace Reports.Domain.NameLinks;

/// <summary>The Admin product or client a name stands for: its 1C code and its name when it was linked.</summary>
public readonly record struct LinkTarget
{
    public const int CodeMaxLength = 50;
    public const int NameMaxLength = 300;

    private LinkTarget(string code, string name)
    {
        Code = code;
        Name = name;
    }

    public string Code { get; }
    public string Name { get; }

    public static DomainResult<LinkTarget> Create(string? code, string? name)
    {
        var trimmedCode = code?.Trim() ?? string.Empty;
        if (trimmedCode.Length is 0 or > CodeMaxLength)
            return NameLinkErrors.TargetCodeInvalid();
        var trimmedName = name?.Trim() ?? string.Empty;
        if (trimmedName.Length > NameMaxLength)
            trimmedName = trimmedName[..NameMaxLength];
        return new LinkTarget(trimmedCode, trimmedName);
    }

    public static LinkTarget FromStorage(string code, string name) => new(code, name);
}
