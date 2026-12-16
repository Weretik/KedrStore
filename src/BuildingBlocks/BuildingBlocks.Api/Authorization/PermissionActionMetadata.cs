using Microsoft.AspNetCore.Http;

namespace BuildingBlocks.Api.Authorization;

/// <summary>
/// Endpoint metadata that names the action instead of the HTTP method: a <c>DELETE</c> that only undoes an edit
/// (spec identity/003 R-5) states <see cref="Edit"/>.
/// </summary>
public sealed record PermissionActionMetadata(string Action)
{
    public const string View = "view";
    public const string Edit = "edit";
    public const string Delete = "delete";

    /// <summary>The action of an HTTP method: reads view, deletes delete, every other method edits.</summary>
    public static string OfMethod(string method) =>
        HttpMethods.IsGet(method) || HttpMethods.IsHead(method) ? View
        : HttpMethods.IsDelete(method) ? Delete
        : Edit;
}
