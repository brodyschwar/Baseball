using Baseball.Contracts.Player.V1;
using ErrorOr;
using FluentValidation;
using Grpc.Core;
using Moq;
using PlayerService.Application.Abstractions.Messaging;
using PlayerService.Application.Commands.Player.RegisterPlayer;
using PlayerService.Domain.ValueObjects;
using PlayerService.Presentation.GRPC.Player;

namespace PlayerServiceTests.Presentation.GRPC.Player;

[TestFixture]
public class PlayerCommandGrpcServiceTests
{
    private Mock<IServiceProvider> _serviceProviderMock;
    private Mock<IValidator<RegisterPlayerRequest>> _registerValidatorMock;
    private Mock<IValidator<UpdatePlayerCoreAttributesRequest>> _updateValidatorMock;
    private Mock<IValidator<AssignPlayerExternalIdRequest>> _assignExternalIdValidatorMock;
    private Mock<IValidator<RemovePlayerExternalIdRequest>> _removeExternalIdValidatorMock;
    private Mock<IValidator<AddPlayerAliasRequest>> _addAliasValidatorMock;
    private Mock<IValidator<RemovePlayerAliasRequest>> _removeAliasValidatorMock;
    private Mock<IValidator<PromotePlayerAliasToPrimaryRequest>> _promoteAliasValidatorMock;
    private Mock<IValidator<ChangePlayerStatusRequest>> _changeStatusValidatorMock;
    private Mock<IValidator<InsertPlayerStatusPeriodRequest>> _insertStatusPeriodValidatorMock;
    private Mock<IValidator<RemovePlayerStatusPeriodRequest>> _removeStatusPeriodValidatorMock;
    private PlayerCommandGrpcService _sut;

    [SetUp]
    public void SetUp()
    {
        _serviceProviderMock = new Mock<IServiceProvider>();
        _registerValidatorMock = new Mock<IValidator<RegisterPlayerRequest>>();
        _updateValidatorMock = new Mock<IValidator<UpdatePlayerCoreAttributesRequest>>();
        _assignExternalIdValidatorMock = new Mock<IValidator<AssignPlayerExternalIdRequest>>();
        _removeExternalIdValidatorMock = new Mock<IValidator<RemovePlayerExternalIdRequest>>();
        _addAliasValidatorMock = new Mock<IValidator<AddPlayerAliasRequest>>();
        _removeAliasValidatorMock = new Mock<IValidator<RemovePlayerAliasRequest>>();
        _promoteAliasValidatorMock = new Mock<IValidator<PromotePlayerAliasToPrimaryRequest>>();
        _changeStatusValidatorMock = new Mock<IValidator<ChangePlayerStatusRequest>>();
        _insertStatusPeriodValidatorMock = new Mock<IValidator<InsertPlayerStatusPeriodRequest>>();
        _removeStatusPeriodValidatorMock = new Mock<IValidator<RemovePlayerStatusPeriodRequest>>();

        _sut = new PlayerCommandGrpcService(
            _serviceProviderMock.Object,
            _registerValidatorMock.Object,
            _updateValidatorMock.Object,
            _assignExternalIdValidatorMock.Object,
            _removeExternalIdValidatorMock.Object,
            _addAliasValidatorMock.Object,
            _removeAliasValidatorMock.Object,
            _promoteAliasValidatorMock.Object,
            _changeStatusValidatorMock.Object,
            _insertStatusPeriodValidatorMock.Object,
            _removeStatusPeriodValidatorMock.Object);
    }

    [Test]
    public async Task RegisterPlayer_ShouldCallHandler_WhenRequestIsValid()
    {
        // Arrange
        var request = new RegisterPlayerRequest
        {
            FullName = new Baseball.Contracts.Player.V1.FullName { First = "John", Last = "Doe" },
            DateOfBirth = new Date { Year = 1990, Month = 1, Day = 1 },
            BirthCity = new Baseball.Contracts.Player.V1.BirthCity { City = "New York", Country = "USA" },
            BattingHandedness = BattingHandedness.Right,
            ThrowingHandedness = ThrowingHandedness.Right
        };

        var playerId = PlayerId.New();
        var handlerMock = new Mock<ICommandHandler<RegisterPlayerCommand, PlayerId>>();
        handlerMock
            .Setup(h => h.HandleAsync(It.IsAny<RegisterPlayerCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(playerId);

        _serviceProviderMock
            .Setup(sp => sp.GetService(typeof(ICommandHandler<RegisterPlayerCommand, PlayerId>)))
            .Returns(handlerMock.Object);

        _registerValidatorMock
            .Setup(v => v.Validate(request))
            .Returns(new FluentValidation.Results.ValidationResult());

        var context = CreateMockServerCallContext();

        // Act
        var response = await _sut.RegisterPlayer(request, context);

        // Assert
        Assert.That(response.PlayerId, Is.EqualTo(playerId.Value.ToString()));
        handlerMock.Verify(h => h.HandleAsync(It.IsAny<RegisterPlayerCommand>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public void RegisterPlayer_ShouldThrowRpcException_WhenHandlerReturnsError()
    {
        // Arrange
        var request = new RegisterPlayerRequest
        {
            FullName = new Baseball.Contracts.Player.V1.FullName { First = "John", Last = "Doe" },
            DateOfBirth = new Date { Year = 1990, Month = 1, Day = 1 },
            BirthCity = new Baseball.Contracts.Player.V1.BirthCity { City = "New York", Country = "USA" },
            BattingHandedness = BattingHandedness.Right,
            ThrowingHandedness = ThrowingHandedness.Right
        };

        var handlerMock = new Mock<ICommandHandler<RegisterPlayerCommand, PlayerId>>();
        handlerMock
            .Setup(h => h.HandleAsync(It.IsAny<RegisterPlayerCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Error.NotFound("Player.NotFound", "Player not found"));

        _serviceProviderMock
            .Setup(sp => sp.GetService(typeof(ICommandHandler<RegisterPlayerCommand, PlayerId>)))
            .Returns(handlerMock.Object);

        _registerValidatorMock
            .Setup(v => v.Validate(request))
            .Returns(new FluentValidation.Results.ValidationResult());

        var context = CreateMockServerCallContext();

        // Act & Assert
        var ex = Assert.ThrowsAsync<RpcException>(() => _sut.RegisterPlayer(request, context));
        Assert.That(ex.StatusCode, Is.EqualTo(StatusCode.NotFound));
    }

    private static ServerCallContext CreateMockServerCallContext()
    {
        return new Mock<ServerCallContext>().Object;
    }
}
