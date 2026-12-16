using BuildingBlocks.Infrastructure.Persistence;

namespace Reports.Infrastructure.Persistence;

internal sealed class ReportsEfRepository<T>(ReportsDbContext dbContext)
    : UnitOfWorkRepositoryBase<T>(dbContext), IReportsRepository<T>
    where T : class, IAggregateRoot { }
