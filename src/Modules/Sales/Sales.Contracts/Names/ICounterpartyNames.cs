namespace Sales.Contracts.Names;

/// <summary>Client (1C counterparty) codes and names, for modules that match buyer names from outside reports (spec reports/001).</summary>
public interface ICounterpartyNames
{
    /// <summary>Every client, also the ones 1C no longer sends.</summary>
    Task<IReadOnlyList<CounterpartyName>> ListAsync(CancellationToken cancellationToken);

    /// <summary>Clients whose code or name has every word of <paramref name="search"/>; at most <paramref name="limit"/>.</summary>
    Task<IReadOnlyList<CounterpartyName>> SearchAsync(string search, int limit, CancellationToken cancellationToken);

    /// <summary>The client with this 1C code, or null.</summary>
    Task<CounterpartyName?> FindAsync(string counterpartyId, CancellationToken cancellationToken);
}

/// <param name="Id">The client's 1C code, such as «000001588».</param>
public sealed record CounterpartyName(string Id, string Name);
