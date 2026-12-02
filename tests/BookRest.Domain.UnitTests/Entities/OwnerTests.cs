using BookRest.Domain.Entities;
using BookRest.Domain.ValueObjects;

namespace BookRest.Domain.UnitTests.Entities;

public sealed class OwnerTests
{
    private static Owner createValidOwner() => Owner.Create(
        applicationUserId: Guid.NewGuid(),
        userName: "owner",
        email: Email.Create("owner@gmail.com").Value);

    [Fact]
    public static void Create_WhenValidInput_ShouldCreateValidOwner()
    {
        var applicationUserId = Guid.NewGuid();
        var userName = "owner";
        var email = Email.Create("owner@gmail.com").Value;

        var owner = Owner.Create(applicationUserId, userName, email);

        Assert.NotEqual(Guid.Empty, owner.Id);
        Assert.Equal(applicationUserId, owner.ApplicationUserId);
        Assert.Equal(userName, owner.UserName);
        Assert.Equal(email, owner.Email);
    }

    [Fact]
    public static void UpdateProfile_WhenValidInput_ShouldUpdateOwner()
    {
        var owner = createValidOwner();
        var originalId = owner.Id;
        var originalApplicationUserId = owner.ApplicationUserId;
        var newUserName = "updated";

        owner.UpdateProfile(newUserName);

        Assert.Equal(originalId, owner.Id);
        Assert.Equal(originalApplicationUserId, owner.ApplicationUserId);
        Assert.Equal(newUserName, owner.UserName);
    }
}
