using Catalog.Contracts.SiteModels;

namespace Catalog.Application.Features.SiteModelDocuments.Commands.SetSiteModelDocuments;

/// <summary>Makes the model's documents exactly the sent list; a repeat changes nothing.</summary>
public sealed record SetSiteModelDocumentsCommand(int ModelId, SetSiteModelDocumentsRequest Request)
    : ICommand<Result<SiteModelDocumentsDto>>;
