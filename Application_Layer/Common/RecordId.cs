namespace Application_Layer.Common;

/// <summary>Rules for the id of a record. The UI makes the id and sends it in the body and in the URL.</summary>
public static class RecordId
{
    public const int MaxLength = 50;

    public const string InvalidMessage = "Record id is missing or not valid. It may contain letters, digits, '-', '_' and '.' (at most 50 characters).";

    /// <summary>Only letters, digits, '-', '_' and '.' are accepted, because the id travels in URLs.</summary>
    public static bool IsValid(string? id)
    {
        if (string.IsNullOrEmpty(id) || id.Length > MaxLength)
            return false;

        return id.All(IsAllowedCharacter);
    }

    private static bool IsAllowedCharacter(char c) =>
        char.IsAsciiLetterOrDigit(c) || c == '-' || c == '_' || c == '.';
}
