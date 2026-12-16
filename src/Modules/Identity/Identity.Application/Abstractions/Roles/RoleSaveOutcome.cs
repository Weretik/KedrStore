namespace Identity.Application.Abstractions.Roles;

public enum RoleSaveOutcome
{
    Saved,

    /// <summary>Someone saved the role after the form read it.</summary>
    Stale,

    /// <summary>Another role took the same title at the same moment.</summary>
    TitleTaken,
}
