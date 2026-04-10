using Baseball.Contracts.League.V1;
using ErrorOr;
using Grpc.Core;
using Moq;
using SeasonService.Application.Queries;
using SeasonService.Domain.ValueObjects;
using SeasonService.Infrastructure.Queries;
using ProtoDivisionDetail = Baseball.Contracts.League.V1.DivisionDetail;

namespace SeasonServiceTests.Infrastructure.Queries;

[TestFixture]
public class GetDivisionQueryHandlerTests
{
    private Mock<LeagueQueryService.LeagueQueryServiceClient> _mockClient = null!;
    private GetDivisionQueryHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _mockClient = new Mock<LeagueQueryService.LeagueQueryServiceClient>();
        _handler = new GetDivisionQueryHandler(_mockClient.Object);
    }

    private static AsyncUnaryCall<T> GrpcSuccess<T>(T response) =>
        new(Task.FromResult(response),
            Task.FromResult(new Metadata()),
            () => Status.DefaultSuccess,
            () => new Metadata(),
            () => { });

    private static AsyncUnaryCall<T> GrpcRpcException<T>(RpcException ex) =>
        new(Task.FromException<T>(ex),
            Task.FromResult(new Metadata()),
            () => ex.Status,
            () => new Metadata(),
            () => { });

    private static GetDivisionQuery DefaultQuery() =>
        new(DivisionId.From(Guid.NewGuid()));

    // -------------------------------------------------------------------------
    // Success path
    // -------------------------------------------------------------------------

    [Test]
    public async Task HandleAsync_WhenLeagueServiceReturnsValidDivision_ReturnsDivisionDetail()
    {
        var divisionGuid   = Guid.NewGuid();
        var conferenceGuid = Guid.NewGuid();
        var leagueGuid     = Guid.NewGuid();

        var response = new GetDivisionByIdResponse
        {
            Division = new ProtoDivisionDetail
            {
                DivisionId   = divisionGuid.ToString(),
                ConferenceId = conferenceGuid.ToString(),
                LeagueId     = leagueGuid.ToString(),
                Name         = "AL East"
            }
        };

        _mockClient
            .Setup(c => c.GetDivisionByIdAsync(
                It.IsAny<GetDivisionByIdRequest>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(GrpcSuccess(response));

        var result = await _handler.HandleAsync(DefaultQuery());

        Assert.That(result.IsError, Is.False);
        Assert.That(result.Value.DivisionId.Value,   Is.EqualTo(divisionGuid));
        Assert.That(result.Value.ConferenceId.Value, Is.EqualTo(conferenceGuid));
        Assert.That(result.Value.LeagueId.Value,     Is.EqualTo(leagueGuid));
    }

    // -------------------------------------------------------------------------
    // Malformed GUID paths
    // -------------------------------------------------------------------------

    [Test]
    public async Task HandleAsync_WhenLeagueServiceReturnsMalformedDivisionId_ReturnsFailure()
    {
        var response = new GetDivisionByIdResponse
        {
            Division = new ProtoDivisionDetail
            {
                DivisionId   = "not-a-guid",
                ConferenceId = Guid.NewGuid().ToString(),
                LeagueId     = Guid.NewGuid().ToString()
            }
        };

        _mockClient
            .Setup(c => c.GetDivisionByIdAsync(
                It.IsAny<GetDivisionByIdRequest>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(GrpcSuccess(response));

        var result = await _handler.HandleAsync(DefaultQuery());

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorType.Failure));
    }

    [Test]
    public async Task HandleAsync_WhenLeagueServiceReturnsMalformedConferenceId_ReturnsFailure()
    {
        var response = new GetDivisionByIdResponse
        {
            Division = new ProtoDivisionDetail
            {
                DivisionId   = Guid.NewGuid().ToString(),
                ConferenceId = "",
                LeagueId     = Guid.NewGuid().ToString()
            }
        };

        _mockClient
            .Setup(c => c.GetDivisionByIdAsync(
                It.IsAny<GetDivisionByIdRequest>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(GrpcSuccess(response));

        var result = await _handler.HandleAsync(DefaultQuery());

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorType.Failure));
    }

    [Test]
    public async Task HandleAsync_WhenLeagueServiceReturnsMalformedLeagueId_ReturnsFailure()
    {
        var response = new GetDivisionByIdResponse
        {
            Division = new ProtoDivisionDetail
            {
                DivisionId   = Guid.NewGuid().ToString(),
                ConferenceId = Guid.NewGuid().ToString(),
                LeagueId     = "bad"
            }
        };

        _mockClient
            .Setup(c => c.GetDivisionByIdAsync(
                It.IsAny<GetDivisionByIdRequest>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(GrpcSuccess(response));

        var result = await _handler.HandleAsync(DefaultQuery());

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorType.Failure));
    }

    // -------------------------------------------------------------------------
    // RpcException paths
    // -------------------------------------------------------------------------

    [Test]
    public async Task HandleAsync_WhenLeagueServiceReturnsNotFound_ReturnsNotFoundError()
    {
        var rpcEx = new RpcException(new Status(StatusCode.NotFound, "not found"));

        _mockClient
            .Setup(c => c.GetDivisionByIdAsync(
                It.IsAny<GetDivisionByIdRequest>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(GrpcRpcException<GetDivisionByIdResponse>(rpcEx));

        var result = await _handler.HandleAsync(DefaultQuery());

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorType.NotFound));
    }

    [Test]
    public async Task HandleAsync_WhenLeagueServiceIsUnavailable_ReturnsFailureError()
    {
        var rpcEx = new RpcException(new Status(StatusCode.Unavailable, "unavailable"));

        _mockClient
            .Setup(c => c.GetDivisionByIdAsync(
                It.IsAny<GetDivisionByIdRequest>(),
                It.IsAny<Metadata>(),
                It.IsAny<DateTime?>(),
                It.IsAny<CancellationToken>()))
            .Returns(GrpcRpcException<GetDivisionByIdResponse>(rpcEx));

        var result = await _handler.HandleAsync(DefaultQuery());

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorType.Failure));
    }
}
