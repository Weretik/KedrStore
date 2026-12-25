using Catalog.Domain.Groups;
using Catalog.Domain.Groups.Documents;

namespace Catalog.Application.Features.SiteModelDocuments.Commands.SetSiteModelDocuments;

/// <summary>Loads and saves a model's document list as one aggregate.</summary>
public interface IProductGroupDocumentListStore
{
    /// <summary>The tracked list with its documents, or <c>null</c> while the model has never had any.</summary>
    Task<ProductGroupDocumentList?> FindAsync(ProductGroupId modelId, CancellationToken cancellationToken);

    /// <summary>
    /// One save; <c>false</c> when a racing request created the model's list or took one of the files first.
    /// </summary>
    Task<bool> TrySaveAsync(ProductGroupDocumentList list, CancellationToken cancellationToken);
}
