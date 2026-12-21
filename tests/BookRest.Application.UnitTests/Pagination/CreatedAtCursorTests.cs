using System.Buffers.Text;
using BookRest.Application.Common.Pagination;

namespace BookRest.Application.UnitTests.Pagination;

public class CreatedAtCursorTests
{
    [Fact]
    public void CreatedAtCursor_WhenCursorIsEncoded_ShouldDecodeProperly()
    {
        var createdAt = new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero).AddTicks(1234567);
        var cursor = new CreatedAtCursor(createdAt, Guid.NewGuid());

        // Encode cursor
        var encoded = CreatedAtCursor.Encode(cursor);
        // Decode cursor
        var decoded = CreatedAtCursor.Decode(encoded);

        // Check if cursor is the same after decoding from encoded form
        Assert.Equal(cursor, decoded);
    }

    [Fact]
    public void CreatedAtCursor_WhenCursorIsEncoded_ShouldProduceUrlSafeToken()
    {
        var token = CreatedAtCursor.Encode(new CreatedAtCursor(DateTimeOffset.UtcNow, Guid.NewGuid()));
        // Check there is no '+', '/' or '=' symbols in the token
        var pattern = "^[A-Za-z0-9_-]+$";

        Assert.Matches(pattern, token);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("!!!")]
    [InlineData("invalid")]
    public void CreatedAtCursor_WhenTokenIsInvalid_ShouldReturnNullDuringDecode(string? token)
    {
        var decoded = CreatedAtCursor.Decode(token);

        Assert.Null(decoded);
    }

    [Fact]
    public void CreatedAtCursor_WhenTokenIsNotJson_ShouldReturnNullDuringDecode()
    {
        // Encode bytes to string
        var token = Base64Url.EncodeToString("not-a-json"u8);

        var decoded = CreatedAtCursor.Decode(token);

        Assert.Null(decoded);
    }

    [Fact]
    public void CreatedAtCursor_WhenUserIdIsEmpty_ShouldReturnNullDuringDecode()
    {
        var encoded = CreatedAtCursor.Encode(new CreatedAtCursor(DateTimeOffset.UtcNow, Guid.Empty));

        var decoded = CreatedAtCursor.Decode(encoded);

        Assert.Null(decoded);
    }
}
