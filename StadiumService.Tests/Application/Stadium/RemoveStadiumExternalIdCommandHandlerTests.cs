using ErrorOr;
using Microsoft.Extensions.Time.Testing;
using Moq;
using StadiumService.Application.Abstractions.Repositories;
using StadiumService.Application.Commands.Stadium.RemoveStadiumExternalId;
using StadiumService.Application.Stadium;
using StadiumService.Domain.Enums;
using StadiumService.Domain.ValueObjects;
using StadiumServiceTests.Builders;
using DomainStadium = StadiumService.Domain.Stadium.Stadium;

namespace StadiumServiceTests.Application.Stadium;

[TestFixture]
public class RemoveStadiumExternalIdCommandHandlerTests
{
    private Mock<IRepository<DomainStadium, StadiumId>> _repo = null!;
    private Mock<IUnitOfWork> _uow = null!;
    private FakeTimeProvider _timeProvider = null!;
    private RemoveStadiumExternalIdCommandHandler _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _repo         = new Mock<IRepository<DomainStadium, StadiumId>>();
        _uow          = new Mock<IUnitOfWork>();
        _timeProvider = new FakeTimeProvider();

        _uow.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);

        _sut = new RemoveStadiumExternalIdCommandHandler(_repo.Object, _uow.Object, _timeProvider);
    }

    [Test]
    public async Task HandleAsync_ShouldReturnNotFound_WhenStadiumDoesNotExist()
    {
        var id = StadiumId.New();
        _repo.Setup(r => r.GetByIdAsync(id, It.IsAny<CancellationToken>()))
             .ReturnsAsync(StadiumErrors.NotFound(id));

        var result = await _sut.HandleAsync(
            new RemoveStadiumExternalIdCommand(id, StadiumExternalIdSource.Retrosheet));

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorType.NotFound));
    }

    [Test]
    public async Task HandleAsync_ShouldRemoveExternalId_WhenPresent()
    {
        var stadium = StadiumBuilder.Fenway();
        stadium.AssignExternalId(new StadiumExternalId(StadiumExternalIdSource.Retrosheet, "BOS07"));
        _repo.Setup(r => r.GetByIdAsync(stadium.Id, It.IsAny<CancellationToken>()))
             .ReturnsAsync(stadium);

        var result = await _sut.HandleAsync(
            new RemoveStadiumExternalIdCommand(stadium.Id, StadiumExternalIdSource.Retrosheet));

        Assert.That(result.IsError, Is.False);
        Assert.That(stadium.ExternalIds, Is.Empty);
        _uow.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task HandleAsync_ShouldBeIdempotent_WhenSourceNotAssigned()
    {
        var stadium = StadiumBuilder.Fenway(); // no external IDs
        _repo.Setup(r => r.GetByIdAsync(stadium.Id, It.IsAny<CancellationToken>()))
             .ReturnsAsync(stadium);

        var result = await _sut.HandleAsync(
            new RemoveStadiumExternalIdCommand(stadium.Id, StadiumExternalIdSource.Retrosheet));

        Assert.That(result.IsError, Is.False);
        _uow.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
