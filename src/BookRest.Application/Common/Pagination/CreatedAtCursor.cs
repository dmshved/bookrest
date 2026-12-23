using System.Buffers.Text;
using System.Text.Json;

namespace BookRest.Application.Common.Pagination;

/// <summary>
/// Represents a position based on creation timestamp from which data retrieval should continue during cursor-based pagination.
/// </summary>
/// <param name="CreatedAt">Creation timestamp of the last retrieved record.</param>
/// <param name="LastId">Id of the last retrieved record.</param>
public sealed record CreatedAtCursor(DateTimeOffset CreatedAt, Guid LastId)
{
    /// <summary>
    /// Encodes the cursor to the string represented as Base64Url.
    /// </summary>
    /// <param name="cursor">The cursor to encode.</param>
    /// <returns>The <see cref="string"/> representing an encoded cursor.</returns>
    public static string Encode(CreatedAtCursor cursor)
    {
        var json = JsonSerializer.SerializeToUtf8Bytes(cursor);
        return Base64Url.EncodeToString(json);
    }

    /// <summary>
    /// Decodes the cursor to the <see cref="CreatedAtCursor"/> object.
    /// </summary>
    /// <param name="cursor">The encoded cursor string to decode.</param>
    /// <returns>The <see cref="CreatedAtCursor"/> representing a decoded cursor or null for anything that is not a valid cursor.</returns>
    public static CreatedAtCursor? Decode(string? cursor)
    {
        if (string.IsNullOrWhiteSpace(cursor))
        {
            return null;
        }

        try
        {
            var deserialized = JsonSerializer.Deserialize<CreatedAtCursor>(Base64Url.DecodeFromChars(cursor));

            if (deserialized == null || deserialized.LastId == Guid.Empty)
            {
                return null;
            }

            return deserialized;
        }
        catch (Exception exception) when (exception is FormatException or JsonException)
        {
            return null;
        }
    }
}
