namespace Reports.Application.Abstractions.Persistence;

/// <summary>
/// Forgets everything loaded so far. The background processing (R-13) saves a month at a time and clears after each,
/// so a year of lines is never held at once.
/// </summary>
public interface IReportsChangeTracker
{
    void Clear();
}
