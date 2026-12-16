namespace Reports.Application.Abstractions.Persistence;

public interface IReportsRepository<T> : IRepositoryBase<T>
    where T : class, BuildingBlocks.Domain.Abstractions.IAggregateRoot { }
