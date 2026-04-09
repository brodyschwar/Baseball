using ErrorOr;
using Microsoft.Extensions.Time.Testing;
using Moq;
using StadiumService.Application.Abstractions.Repositories;
using StadiumService.Application.Commands.Stadium.UpdateStadiumAttributes;
using StadiumService.Application.Stadium;
using StadiumService.Domain.Enums;
using StadiumService.Domain.ValueObjects;
using StadiumServiceTests.Builders;
using DomainStadium = StadiumService.Domain.Stadium.Stadium;

namespace StadiumServiceTests.Application.Stadium;

[TestFixture]
public class UpdateStadiumAttributesCommandHandlerTests
{
    private Mock<IRepository<DomainStadium, StadiumId>> _repo = null!;
    private Mock<IUnitOfWork> _uow = null!;
    private FakeTimeProvider _timeProvider = null!;
    private UpdateStadiumAttributesCommandHandler _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _repo         = new Mock<IRepository<DomainStadium, StadiumId>>();
        _uow          = new Mock<IUnitOfWork>();
        _timeProvider = new FakeTimeProvider();

        _uow.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);

        _sut = new UpdateStadiumAttributesCommandHandler(_repo.Object, _uow.Object, _timeProvider);
    }

    [Test]
    public async Task HandleAsync_ShouldReturnNotFound_WhenStadiumDoesNotExist()
    {
        var id = StadiumId.New();
        _repo.Setup(r => r.GetByIdAsync(id, It.IsAny<CancellationToken>()))
             .ReturnsAsync(StadiumErrors.NotFound(id));

        var command = new UpdateStadiumAttributesCommand(
            id, Name: "New Name", null, false, null, false, null);

        var result = await _sut.HandleAsync(command);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorType.NotFound));
    }

    [Test]
    public async Task HandleAsync_ShouldUpdateName_WhenNameProvided()
    {
        var stadium = StadiumBuilder.Fenway();
        _repo.Setup(r => r.GetByIdAsync(stadium.Id, It.IsAny<CancellationToken>()))
             .ReturnsAsync(stadium);

        var command = new UpdateStadiumAttributesCommand(
            stadium.Id, Name: "New Name", null, false, null, false, null);

        var result = await _sut.HandleAsync(command);

        Assert.That(result.IsError, Is.False);
        Assert.That(stadium.Name, Is.EqualTo("New Name"));
        _uow.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task HandleAsync_ShouldClearCapacity_WhenClearCapacityIsTrue()
    {
        var stadium = StadiumBuilder.Fenway(); // has capacity 37755
        _repo.Setup(r => r.GetByIdAsync(stadium.Id, It.IsAny<CancellationToken>()))
             .ReturnsAsync(stadium);

        var command = new UpdateStadiumAttributesCommand(
            stadium.Id, null, null, ClearCapacity: true, null, false, null);

        var result = await _sut.HandleAsync(command);

        Assert.That(result.IsError, Is.False);
        Assert.That(stadium.Capacity, Is.Null);
    }

    [Test]
    public async Task HandleAsync_ShouldReturnError_WhenUpdateAttributesFails()
    {
        var stadium = StadiumBuilder.Fenway();
        _repo.Setup(r => r.GetByIdAsync(stadium.Id, It.IsAny<CancellationToken>()))
             .ReturnsAsync(stadium);

        // Empty name is invalid
        var command = new UpdateStadiumAttributesCommand(
            stadium.Id, Name: string.Empty, null, false, null, false, null);

        var result = await _sut.HandleAsync(command);

        Assert.That(result.IsError, Is.True);
        _uow.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
