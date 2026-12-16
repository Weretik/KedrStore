namespace Reports.Api.Endpoints.NameLinks.LinkAdminName;

/// <param name="Kind">«product» or «buyer».</param>
/// <param name="Name">The name as the report writes it.</param>
/// <param name="TargetCode">The 1C code of the chosen Admin product or client.</param>
public sealed record LinkAdminNameRequest(string? Kind, string? Name, string? TargetCode);
