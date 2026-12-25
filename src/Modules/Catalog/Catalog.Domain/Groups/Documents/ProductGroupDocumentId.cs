namespace Catalog.Domain.Groups.Documents;

/// <summary>ID of a document of a model. A few per model, so an <c>int</c> identity.</summary>
public readonly record struct ProductGroupDocumentId
{
    public int Value { get; }

    private ProductGroupDocumentId(int value) => Value = value;

    public static ProductGroupDocumentId Create(int value)
    {
        if (value <= 0)
            throw new ArgumentOutOfRangeException(nameof(value), value, "Document ID must be positive.");

        return new ProductGroupDocumentId(value);
    }

    /// <summary>EF Core uses temporary keys before PostgreSQL assigns the identity value.</summary>
    public static ProductGroupDocumentId FromStorage(int value) => new(value);
}
