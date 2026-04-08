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
}
