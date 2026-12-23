namespace Catalog.Application.Abstractions.Integrations;

/// <summary>Cleans the admin-written HTML of a model description down to its allow-list (spec 007 R-07).</summary>
public interface ISiteModelDescriptionCleaner
{
    /// <summary>The attribute that links a picture of the text to its media library file.</summary>
    const string PictureFileIdAttribute = "data-media-file-id";

    /// <summary>
    /// Pictures get the current address of their library file; a picture without one is removed. Both parts are empty
    /// when the HTML has neither words nor pictures.
    /// </summary>
    Task<CleanSiteModelDescription> CleanAsync(string html, CancellationToken cancellationToken);
}

public sealed record CleanSiteModelDescription(string Html, string Text);
