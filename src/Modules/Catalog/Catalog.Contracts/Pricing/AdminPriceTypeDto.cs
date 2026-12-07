namespace Catalog.Contracts.Pricing;

/// <summary>A price type in the admin «Типи цін» (spec sales/010): its 1C code, name, and currency, UAH or USD.</summary>
public sealed record AdminPriceTypeDto(int Id, string Name, string Currency);
