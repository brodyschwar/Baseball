using ErrorOr;
using PlayerService.Application.Player;
using PlayerService.Domain.Enums;
using PlayerService.Domain.ValueObjects;

namespace PlayerService.Tests.Application.Player;

public class PlayerErrorsTests
{
    [Test]
    public void NotFound_ShouldReturnNotFoundError()
    {
        // Arrange
        var playerId = PlayerId.New();

        // Act
        var error = PlayerErrors.NotFound(playerId);

        // Assert
        Assert.That(error.Type, Is.EqualTo(ErrorType.NotFound));
        Assert.That(error.Code, Is.EqualTo("Player.NotFound"));
        Assert.That(error.Description, Does.Contain(playerId.Value.ToString()));
    }

    [Test]
    public void ExternalIdConflict_ShouldReturnConflictError()
    {
        // Arrange
        var source = PlayerExternalIdSource.Retrosheet;
        var value = "test-id";
        var ownerId = PlayerId.New();

        // Act
        var error = PlayerErrors.ExternalIdConflict(source, value, ownerId);

        // Assert
        Assert.That(error.Type, Is.EqualTo(ErrorType.Conflict));
        Assert.That(error.Code, Is.EqualTo("Player.ExternalIdConflict"));
        Assert.That(error.Description, Does.Contain(source.ToString()));
        Assert.That(error.Description, Does.Contain(value));
        Assert.That(error.Description, Does.Contain(ownerId.Value.ToString()));
    }
}
