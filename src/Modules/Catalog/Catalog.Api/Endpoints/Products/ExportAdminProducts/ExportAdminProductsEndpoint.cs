using Catalog.Application.Features.Products.Queries.ExportAdminProducts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;
namespace Catalog.Api.Endpoints.Products.ExportAdminProducts;

internal static class ExportAdminProductsEndpoint
{
    private const string XlsxContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("export", Handle)
            .WithName("exportAdminProducts").RequireRateLimiting("HeavyOperation")
            .WithSummary("Download products as an Excel file")
            .WithDescription("An .xlsx workbook with the ID, the Ukrainian name and the marks «На сайті» (the result, a manual choice wins over 1C), «Новинка» and «Акція». Repeat `categoryIds` for several categories, each with its subcategories; without it every product is exported. 400 when a category does not exist.")
            .Produces<FileContentResult>(StatusCodes.Status200OK, XlsxContentType)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden);

    private static async Task<IResult> Handle(
        [FromQuery] int[]? categoryIds, ISender sender, HttpContext http, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new ExportAdminProductsQuery(categoryIds ?? []), cancellationToken);

        return result.IsSuccess
            ? TypedResults.File(result.Value, XlsxContentType, "kedr-products.xlsx")
            : result.ToProblem(http);
    }
}
