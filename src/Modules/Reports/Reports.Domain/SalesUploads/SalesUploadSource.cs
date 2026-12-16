namespace Reports.Domain.SalesUploads;

/// <summary>Who sent the file: the admin page or the script with the upload key (R-12).</summary>
public enum SalesUploadSource
{
    Admin = 0,
    Key = 1,
}
