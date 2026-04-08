using Baseball.Contracts.Player.V1;
using ErrorOr;
using FluentValidation;
using Grpc.Core;
using Moq;
using NUnit.Framework;
using PlayerService.Application.Abstractions.Messaging;
using PlayerService.Presentation.GRPC.Player;
using PlayerService.Presentation.GRPC.Player.GetPlayerById;
using PV = PlayerService.Presentation.GRPC.Player.Validators;

namespace PlayerService.Tests.Presentation.GRPC.Player;

[TestFixture]
public class PlayerQueryGrpcServiceTests
{
    private Mock<IServiceProvider> _serviceProviderMock;
    private PlayerQueryGrpcService _sut;

    [SetUp]
    public void SetUp()
    {
        _serviceProviderMock = new Mock<IServiceProvider>();

        _sut = new PlayerQueryGrpcService(
            _serviceProviderMock.Object,
            new PV.ResolvePlayerByNameRequestValidator(),
            new PV.GetPlayerByIdRequestValidator(),
            new PV.GetPlayersByIdsRequestValidator(),
            new PV.GetPlayerByExternalIdRequestValidator(),
            new PV.GetPlayerStatusHistoryRequestValidator(),
            new PV.WasPlayerActiveOnRequestValidator());
    }

    [Test]
    public async Task GetPlayerById_ShouldCallHandler_WhenRequestIsValid()
    {
        // Arrange
        var playerId = Guid.NewGuid();
        var request = new GetPlayerByIdRequest { PlayerId = playerId.ToString() };
        
        var expectedResponse = new GetPlayerByIdResponse { Player = new Baseball.Contracts.Player.V1.Player { PlayerId = playerId.ToString() } };
        var handlerMock = new Mock<IQueryHandler<GetPlayerByIdQuery, GetPlayerByIdResponse>>();
        handlerMock
            .Setup(h => h.HandleAsync(It.IsAny<GetPlayerByIdQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedResponse);

        _serviceProviderMock
            .Setup(sp => sp.GetService(typeof(IQueryHandler<GetPlayerByIdQuery, GetPlayerByIdResponse>)))
            .Returns(handlerMock.Object);

        var context = CreateMockServerCallContext();

        // Act
        var response = await _sut.GetPlayerById(request, context);

        // Assert
        Assert.That(response.Player.PlayerId, Is.EqualTo(playerId.ToString()));
        handlerMock.Verify(h => h.HandleAsync(It.IsAny<GetPlayerByIdQuery>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public void GetPlayerById_ShouldThrowRpcException_WhenHandlerReturnsError()
    {
        // Arrange
        var playerId = Guid.NewGuid();
        var request = new GetPlayerByIdRequest { PlayerId = playerId.ToString() };

        var handlerMock = new Mock<IQueryHandler<GetPlayerByIdQuery, GetPlayerByIdResponse>>();
        handlerMock
            .Setup(h => h.HandleAsync(It.IsAny<GetPlayerByIdQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Error.NotFound("Player.NotFound", "Player not found"));

        _serviceProviderMock
            .Setup(sp => sp.GetService(typeof(IQueryHandler<GetPlayerByIdQuery, GetPlayerByIdResponse>)))
            .Returns(handlerMock.Object);

        var context = CreateMockServerCallContext();

        // Act & Assert
        var ex = Assert.ThrowsAsync<RpcException>(() => _sut.GetPlayerById(request, context));
        Assert.That(ex.StatusCode, Is.EqualTo(StatusCode.NotFound));
    }

    private static ServerCallContext CreateMockServerCallContext()
    {
        return new Mock<ServerCallContext>().Object;
    }
}
