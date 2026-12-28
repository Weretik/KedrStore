using Catalog.Domain.Categories;
using Catalog.Domain.Categories.Content;
using Catalog.Domain.PriceTypes;
using Catalog.Domain.Products;
using Catalog.Domain.Products.Media;
using Catalog.Domain.Products.Prices;
using Catalog.Domain.Slugs;
using BuildingBlocks.Infrastructure.Persistence;
using BuildingBlocks.Domain.Abstractions;
using Catalog.Application.Abstractions.Persistence;
using Catalog.Application.Abstractions.Integrations;
using Catalog.Application.Features.OneCSync.Source;
using Catalog.Application.Features.OneCSync.Jobs;
using Catalog.Application.Features.OneCSync.Mapping;
using Catalog.Application.Features.OneCSync.Sync;
using Catalog.Application.Features.Slugs.Shared;
using Catalog.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Catalog.Application.Features.OneCSync.Source.Prices;
using Catalog.Application.Features.OneCSync.Source.Warehouses;
using Catalog.Application.Features.OneCSync.Sync.Translations;

namespace IntegrationTests.Catalog.Import;

/// <summary>In-memory catalog and fakes for running the 1C import jobs without 1C or PostgreSQL.</summary>
internal static class CatalogImportTestSupport
{
    public const string Root = "000005513";

    public static CatalogDbContext CreateContext()
        => new(new DbContextOptionsBuilder<CatalogDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    public static SyncOneCProductDetailsJob ProductJob(CatalogDbContext db, FakeOneC oneC)
        => new(
            oneC,
            new TestRepository<Product>(db),
            new TestRepository<ProductCategory>(db),
            new SlugService(db),
            new ProductTranslationImporter(new TestRepository<Product>(db), NullLogger<ProductTranslationImporter>.Instance),
            new OptionsSnapshot<RootCategoryId>(Options()),
            new NoopProjectionRebuilder(),
            NullLogger<SyncOneCProductDetailsJob>.Instance);

    public static SyncOneCPricesJob PricesJob(CatalogDbContext db, FakeOneC oneC)
        => new(oneC, new TestRepository<ProductPrice>(db), db, new NoopProjectionRebuilder(),
            NullLogger<SyncOneCPricesJob>.Instance);

    public static SyncOneCCategoryJob CategoryJob(CatalogDbContext db, FakeOneC oneC)
        => new(
            oneC,
            new TestRepository<ProductCategory>(db),
            new SlugService(db),
            new OptionsSnapshot<RootCategoryId>(Options()),
            new OptionsSnapshot<CategoryPresentationOptions>(new CategoryPresentationOptions()),
            NullLogger<SyncOneCCategoryJob>.Instance);

    private static RootCategoryId Options() => new()
    {
        DoorsRootCategoryId = "000007226",
        HardwareRootCategoryId = Root,
        CosmosRootCategoryId = "Космос",
        CosmosCategoryId = 920000
    };

    public sealed class TestRepository<T>(CatalogDbContext db) : UnitOfWorkRepositoryBase<T>(db), ICatalogRepository<T>
        where T : class, IAggregateRoot;

    public sealed class FakeOneC : IOneCClient
    {
        public List<OneCCategoryDto> Categories { get; set; } = [];
        public List<OneCProductDto> Products { get; set; } = [];
        public List<OneCPriceDto> Prices { get; set; } = [];
        public List<OneCWarehouseDto> Warehouses { get; set; } = [];
        public List<OneCWarehouseStockDto> WarehouseStocks { get; set; } = [];

        public Task<IReadOnlyList<OneCCategoryDto>> GetCategoriesAsync(string rootCategoryId, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<OneCCategoryDto>>(Categories);

        public Task<IReadOnlyList<OneCProductDto>> GetProductDetailsAsync(string rootCategoryId, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<OneCProductDto>>(Products);

        public Task<IReadOnlyList<OneCStockDto>> GetProductStocksAsync(string rootCategoryId, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<IReadOnlyList<OneCPriceDto>> GetProductPricesAsync(string rootCategoryId, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<OneCPriceDto>>(Prices);

        public Task<IReadOnlyList<OneCWarehouseDto>> GetWarehousesAsync(CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<OneCWarehouseDto>>(Warehouses);

        public Task<IReadOnlyList<OneCWarehouseStockDto>> GetProductStocksByWarehouseAsync(string rootCategoryId,
            CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<OneCWarehouseStockDto>>(WarehouseStocks);

        public Task<IReadOnlyList<OneCPriceTypeDto>> GetPriceTypesAsync(CancellationToken cancellationToken)
            => throw new NotSupportedException();
    }

    private sealed class OptionsSnapshot<T>(T value) : IOptionsSnapshot<T> where T : class
    {
        public T Value => value;
        public T Get(string? name) => value;
    }

    private sealed class NoopProjectionRebuilder : IProductListProjectionRebuilder
    {
        public Task RebuildAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task<int> RefreshPhotosAsync(CancellationToken cancellationToken = default) => Task.FromResult(0);
    }
}
