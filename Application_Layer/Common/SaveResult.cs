namespace Application_Layer.Common;

/// <summary>What happened when a repository tried to save a record.</summary>
public enum SaveResult
{
    Saved,

    /// <summary>The database refused the row: the same id or the same number already exists.</summary>
    Duplicate,

    /// <summary>There was no such record to update (or it belongs to another company).</summary>
    NotFound
}
