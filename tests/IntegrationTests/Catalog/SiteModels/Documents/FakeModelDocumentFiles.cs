using Ardalis.Result;
using Catalog.Application.Abstractions.Media;

namespace IntegrationTests.Catalog.SiteModels.Documents;

/// <summary>PDF files of model documents in memory.</summary>
internal sealed class FakeModelDocumentFiles : IModelDocumentFiles
{
    public Dictionary<long, ModelDocumentFile> Files { get; } = [];

    public bool FailsToDelete { get; init; }

    public long Add(long id)
    {
        Files[id] = new ModelDocumentFile(id, $"{id}.pdf", $"https://cdn.example/model-documents/{id}.pdf", 1000 + id);
        return id;
    }

    public Task<Result<ModelDocumentFile>> UploadAsync(string fileName, byte[] data, CancellationToken cancellationToken)
        => throw new NotSupportedException();

    public Task<IReadOnlyDictionary<long, ModelDocumentFile>> GetAsync(IReadOnlyCollection<long> ids,
        CancellationToken cancellationToken)
        => Task.FromResult<IReadOnlyDictionary<long, ModelDocumentFile>>(
            ids.Where(Files.ContainsKey).ToDictionary(id => id, id => Files[id]));

    public Task DeleteAsync(IReadOnlyCollection<long> ids, CancellationToken cancellationToken)
    {
        if (FailsToDelete)
            throw new IOException("CDN is down");
        foreach (var id in ids)
            Files.Remove(id);
        return Task.CompletedTask;
    }
}
