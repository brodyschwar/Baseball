using ErrorOr;
using Microsoft.Extensions.Time.Testing;
using Moq;
using StadiumService.Application.Abstractions.Repositories;
using StadiumService.Application.Commands.Stadium.RegisterStadium;
using StadiumService.Domain.Enums;
using StadiumService.Domain.ValueObjects;
using AttributePeriodInput = StadiumService.Domain.ValueObjects.AttributePeriodInput;
using DomainStadium = StadiumService.Domain.Stadium.Stadium;

namespace StadiumServiceTests.Application.Stadium;

[TestFixture]
public class RegisterStadiumCommandHandlerTests
{
    private Mock<IRepository<DomainStadium, StadiumId>> _repo = null!;
    private Mock<IUnitOfWork> _uow = null!;
    private FakeTimeProvider _timeProvider = null!;
    private RegisterStadiumCommandHandler _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _repo         = new Mock<IRepository<DomainStadium, StadiumId>>();
        _uow          = new Mock<IUnitOfWork>();
        _timeProvider = new FakeTimeProvider();

        _repo.Setup(r => r.AddAsync(It.IsAny<DomainStadium>(), It.IsAny<CancellationToken>()))
             .ReturnsAsync(Result.Success);
        _uow.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);

        _sut = new RegisterStadiumCommandHandler(_repo.Object, _uow.Object, _timeProvider);
    }

    private static readonly DateOnly FenwayOpened = new(1912, 4, 20);

    private static RegisterStadiumCommand FenwayCommand(
        IReadOnlyList<StadiumExternalId>? externalIds = null) =>
        new(
            Name:        "Fenway Park",
            Location:    Location.WithState("Boston", "MA", "USA"),
            OpenedOn:    FenwayOpened,
            Orientation: StadiumOrientation.NE,
            Elevation:   19,
            AttributePeriods:
            [
                new AttributePeriodInput(FenwayOpened, PlayingSurfaceType.NaturalGrass, RoofType.OpenAir,
                    Capacity: 37755, Dimensions: new FieldDimensions(310, 420, 302))
            ],
            InitialExternalIds: externalIds ?? Array.Empty<StadiumExternalId>());

    [Test]
    public async Task HandleAsync_ShouldReturnStadiumId_WhenCommandIsValid()
    {
        var result = await _sut.HandleAsync(FenwayCommand());

        Assert.That(result.IsError, Is.False);
        Assert.That(result.Value.Value, Is.Not.EqualTo(Guid.Empty));
    }

    [Test]
    public async Task HandleAsync_ShouldPersistViaRepository()
    {
        await _sut.HandleAsync(FenwayCommand());

        _repo.Verify(r => r.AddAsync(It.IsAny<DomainStadium>(), It.IsAny<CancellationToken>()), Times.Once);
        _uow.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task HandleAsync_ShouldReturnValidationError_WhenNameIsEmpty()
    {
        var command = new RegisterStadiumCommand(
            Name:        string.Empty,
            Location:    Location.WithState("Boston", "MA", "USA"),
            OpenedOn:    FenwayOpened,
            Orientation: StadiumOrientation.NE,
            Elevation:   19,
            AttributePeriods:
            [
                new AttributePeriodInput(FenwayOpened, PlayingSurfaceType.NaturalGrass, RoofType.OpenAir, null, null)
            ],
            InitialExternalIds: Array.Empty<StadiumExternalId>());

        var result = await _sut.HandleAsync(command);

        Assert.That(result.IsError, Is.True);
    }

    [Test]
    public async Task HandleAsync_ShouldReturnConflictError_WhenUniqueViolationOccurs()
    {
        _uow.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Error.Conflict(IUnitOfWork.UniqueViolationCode, "unique violation"));

        var extId = new StadiumExternalId(StadiumExternalIdSource.Retrosheet, "BOS07");
        var result = await _sut.HandleAsync(FenwayCommand(new[] { extId }));

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorType.Conflict));
        Assert.That(result.FirstError.Description, Does.Contain("BOS07"));
    }

    [Test]
    public async Task HandleAsync_ShouldReturnConflictError_ReferencingAllCandidateIds_WhenMultipleExternalIdsSupplied()
    {
        _uow.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Error.Conflict(IUnitOfWork.UniqueViolationCode, "unique violation"));

        var extId1 = new StadiumExternalId(StadiumExternalIdSource.Retrosheet, "BOS07");
        var extId2 = new StadiumExternalId(StadiumExternalIdSource.MlbStatsApi, "3");
        var result = await _sut.HandleAsync(FenwayCommand(new[] { extId1, extId2 }));

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorType.Conflict));
        Assert.That(result.FirstError.Description, Does.Contain("BOS07"));
        Assert.That(result.FirstError.Description, Does.Contain("3"));
    }

    [Test]
    public async Task HandleAsync_ShouldNotCommit_WhenDomainRegistrationFails()
    {
        var command = new RegisterStadiumCommand(
            Name:        "X",
            Location:    Location.WithState("Boston", "MA", "USA"),
            OpenedOn:    FenwayOpened,
            Orientation: StadiumOrientation.NE,
            Elevation:   99999, // out of range
            AttributePeriods:
            [
                new AttributePeriodInput(FenwayOpened, PlayingSurfaceType.NaturalGrass, RoofType.OpenAir, null, null)
            ],
            InitialExternalIds: Array.Empty<StadiumExternalId>());

        var result = await _sut.HandleAsync(command);

        Assert.That(result.IsError, Is.True);
        _uow.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
