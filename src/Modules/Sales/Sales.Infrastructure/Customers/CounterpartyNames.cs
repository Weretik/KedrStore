using BuildingBlocks.Application.Text;
using Sales.Contracts.Names;

namespace Sales.Infrastructure.Customers;

/// <summary>Codes and names of clients, also removed ones, for matching sales report buyers (spec reports/001).</summary>
internal sealed class CounterpartyNames(SalesDbContext dbContext) : ICounterpartyNames
{
    public async Task<IReadOnlyList<CounterpartyName>> ListAsync(CancellationToken cancellationToken)
    {
        var clients = await dbContext.Counterparties.AsNoTracking().IgnoreQueryFilters()
            .Select(counterparty => new { counterparty.Id, counterparty.Name })
            .ToListAsync(cancellationToken);
        return clients.Select(client => new CounterpartyName(client.Id.Value, client.Name)).ToList();
    }

    public async Task<IReadOnlyList<CounterpartyName>> SearchAsync(string search, int limit,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Counterparties.AsNoTracking().IgnoreQueryFilters();
        // Database rules 2.1: every word must match; trigram indexes serve ILIKE on the code and the name.
        foreach (var pattern in SearchWords.Patterns(search))
            query = query.Where(counterparty =>
                EF.Functions.ILike((string)(object)counterparty.Id, pattern, SearchWords.EscapeCharacter) ||
                EF.Functions.ILike(counterparty.Name, pattern, SearchWords.EscapeCharacter));

        var clients = await query.OrderBy(counterparty => counterparty.Name).ThenBy(counterparty => counterparty.Id)
            .Take(limit)
            .Select(counterparty => new { counterparty.Id, counterparty.Name })
            .ToListAsync(cancellationToken);
        return clients.Select(client => new CounterpartyName(client.Id.Value, client.Name)).ToList();
    }

    public async Task<CounterpartyName?> FindAsync(string counterpartyId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(counterpartyId))
            return null;
        var id = CounterpartyId.Create(counterpartyId);
        var client = await dbContext.Counterparties.AsNoTracking().IgnoreQueryFilters()
            .Where(counterparty => counterparty.Id == id)
            .Select(counterparty => new { counterparty.Id, counterparty.Name })
            .FirstOrDefaultAsync(cancellationToken);
        return client is null ? null : new CounterpartyName(client.Id.Value, client.Name);
    }
}
