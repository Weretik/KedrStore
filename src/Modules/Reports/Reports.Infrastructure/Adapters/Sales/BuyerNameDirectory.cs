using Reports.Application.Abstractions.Directory;
using Sales.Contracts.Names;

namespace Reports.Infrastructure.Adapters.Sales;

/// <summary>The Admin clients, through the Sales contract, as names a report buyer can be linked with.</summary>
internal sealed class BuyerNameDirectory(ICounterpartyNames clients) : INameDirectory
{
    public NameLinkKind Kind => NameLinkKind.Buyer;

    public async Task<IReadOnlyList<DirectoryEntry>> ListAllAsync(CancellationToken cancellationToken) =>
        (await clients.ListAsync(cancellationToken)).Select(Entry).ToList();

    public async Task<IReadOnlyList<DirectoryEntry>> SearchAsync(string search, int limit,
        CancellationToken cancellationToken) =>
        (await clients.SearchAsync(search, limit, cancellationToken)).Select(Entry).ToList();

    public async Task<DirectoryEntry?> FindAsync(string code, CancellationToken cancellationToken)
    {
        var client = await clients.FindAsync(code, cancellationToken);
        return client is null ? null : Entry(client);
    }

    private static DirectoryEntry Entry(CounterpartyName client) => new(client.Id, client.Name);
}
