namespace Catalog.Application.Abstractions.Files;

/// <summary>One product of the Excel export; <paramref name="OnSite"/> is the result after the manual choice.</summary>
public sealed record ProductExportRow(int Id, string Name, bool OnSite, bool IsNew, bool IsSale);
