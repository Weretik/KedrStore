namespace Sales.Application.Abstractions.Catalog;

/// <summary>The currency of the prices the site shows (its retail price type), from Catalog.</summary>
public interface ISitePriceCurrency
{
    /// <summary>«UAH» or «USD»; null while Catalog has not got the retail price type from 1C.</summary>
    Task<string?> GetAsync(CancellationToken cancellationToken);
}
