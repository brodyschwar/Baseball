using ErrorOr;
using Microsoft.Extensions.Time.Testing;
using Moq;
using StadiumService.Application.Abstractions.Repositories;
using StadiumService.Application.Commands.Stadium.AssignStadiumExternalId;
using StadiumService.Application.Stadium;
using StadiumService.Domain.Enums;
using StadiumService.Domain.ValueObjects;
using StadiumServiceTests.Builders;
using DomainStadium = StadiumService.Domain.Stadium.Stadium;

namespace StadiumServiceTests.Application.Stadium;

[TestFixture]
public class AssignStadiumExternalIdCommandHandlerTests
{
    private Mock<IRepository<DomainStadium, StadiumId>> _repo = null!;
    private Mock<IUnitOfWork> _uow = null!;
    private FakeTimeProvider _timeProvider = null!;
    private AssignStadiumExternalIdCommandHandler _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _repo         = new Mock<IRepository<DomainStadium, StadiumId>>();
        _uow          = new Mock<IUnitOfWork>();
        _timeProvider = new FakeTimeProvider();

        _uow.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);

        _sut = new AssignStadiumExternalIdCommandHandler(_repo.Object, _uow.Object, _timeProvider);
    }

    [Test]
    public async Task HandleAsync_ShouldReturnNotFound_WhenStadiumDoesNotExist()
    {
        var id = StadiumId.New();
        _repo.Setup(r => r.GetByIdAsync(id, It.IsAny<CancellationToken>()))
             .ReturnsAsync(StadiumErrors.NotFound(id));

        var result = await _sut.HandleAsync(new AssignStadiumExternalIdCommand(
            id, new StadiumExternalId(StadiumExternalIdSource.Retrosheet, "BOS07")));

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorType.NotFound));
    }

    [Test]
    public async Task HandleAsync_ShouldAssignExternalId_WhenCommandIsValid()
    {
        var stadium   = StadiumBuilder.Fenway();
        var externalId = new StadiumExternalId(StadiumExternalIdSource.Retrosheet, "BOS07");
        _repo.Setup(r => r.GetByIdAsync(stadium.Id, It.IsAny<CancellationToken>()))
             .ReturnsAsync(stadium);

        var result = await _sut.HandleAsync(new AssignStadiumExternalIdCommand(stadium.Id, externalId));

        Assert.That(result.IsError, Is.False);
        Assert.That(stadium.ExternalIds, Has.Count.EqualTo(1));
        _uow.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task HandleAsync_ShouldReturnConflict_WhenUniqueViolationOccurs()
    {
        var stadium    = StadiumBuilder.Fenway();
        var externalId = new StadiumExternalId(StadiumExternalIdSource.Retrosheet, "BOS07");
        _repo.Setup(r => r.GetByIdAsync(stadium.Id, It.IsAny<CancellationToken>()))
             .ReturnsAsync(stadium);
        _uow.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Error.Conflict(IUnitOfWork.UniqueViolationCode, "unique violation"));

        var result = await _sut.HandleAsync(new AssignStadiumExternalIdCommand(stadium.Id, externalId));

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorType.Conflict));
    }

    [Test]
    public async Task HandleAsync_ShouldReturnDomainError_WhenSourceAlreadyAssignedWithDifferentValue()
    {
        var stadium = StadiumBuilder.Fenway();
        stadium.AssignExternalId(new StadiumExternalId(StadiumExternalIdSource.Retrosheet, "BOS07"));
        _repo.Setup(r => r.GetByIdAsync(stadium.Id, It.IsAny<CancellationToken>()))
             .ReturnsAsync(stadium);

        // Try to assign different value for same source
        var result = await _sut.HandleAsync(new AssignStadiumExternalIdCommand(
            stadium.Id, new StadiumExternalId(StadiumExternalIdSource.Retrosheet, "BOS08")));

        Assert.That(result.IsError, Is.True);
        _uow.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
