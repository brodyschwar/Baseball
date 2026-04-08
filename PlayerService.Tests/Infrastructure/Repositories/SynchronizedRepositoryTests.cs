using ErrorOr;
using Moq;
using PlayerService.Domain;
using PlayerService.Infrastructure.Abstractions.Mapping;
using PlayerService.Infrastructure.Abstractions.Outbox;
using PlayerService.Infrastructure.Repositories;
using NUnit.Framework;

namespace PlayerService.Tests.Infrastructure.Repositories;

[TestFixture]
public class SynchronizedRepositoryTests
{
    private Mock<IMapper<TestAggregate, TestPersistenceModel>> _mapperMock;
    private Mock<IRehydrator<TestPersistenceModel, TestAggregate>> _rehydratorMock;
    private Mock<IOutboxWriter> _outboxWriterMock;
    private TestRepository _sut;

    [SetUp]
    public void SetUp()
    {
        _mapperMock = new Mock<IMapper<TestAggregate, TestPersistenceModel>>();
        _rehydratorMock = new Mock<IRehydrator<TestPersistenceModel, TestAggregate>>();
        _outboxWriterMock = new Mock<IOutboxWriter>();
        
        _sut = new TestRepository(
            _mapperMock.Object,
            _rehydratorMock.Object,
            id => new TestPersistenceModel { Id = id },
            _outboxWriterMock.Object);
    }

    [Test]
    public async Task GetByIdAsync_ShouldReturnFromPending_WhenAddedButNotSynchronized()
    {
        // Arrange
        var id = Guid.NewGuid();
        var aggregate = new TestAggregate(id);
        await _sut.AddAsync(aggregate);

        // Act
        var result = await _sut.GetByIdAsync(id);

        // Assert
        Assert.That(result.IsError, Is.False);
        Assert.That(result.Value, Is.SameAs(aggregate));
        _mapperMock.VerifyNoOtherCalls();
    }

    [Test]
    public async Task GetByIdAsync_ShouldReturnFromCache_WhenAlreadyLoaded()
    {
        // Arrange
        var id = Guid.NewGuid();
        var model = new TestPersistenceModel { Id = id };
        var aggregate = new TestAggregate(id);

        _sut.SetPersistenceModel(model);
        _rehydratorMock.Setup(r => r.Rehydrate(model)).Returns(aggregate);

        // First call to load into cache
        await _sut.GetByIdAsync(id);
        _rehydratorMock.Invocations.Clear();

        // Act
        var result = await _sut.GetByIdAsync(id);

        // Assert
        Assert.That(result.IsError, Is.False);
        Assert.That(result.Value, Is.SameAs(aggregate));
        _rehydratorMock.Verify(r => r.Rehydrate(It.IsAny<TestPersistenceModel>()), Times.Never);
    }

    [Test]
    public async Task GetByIdAsync_ShouldLoadFromPersistence_WhenNotCached()
    {
        // Arrange
        var id = Guid.NewGuid();
        var model = new TestPersistenceModel { Id = id };
        var aggregate = new TestAggregate(id);

        _sut.SetPersistenceModel(model);
        _rehydratorMock.Setup(r => r.Rehydrate(model)).Returns(aggregate);

        // Act
        var result = await _sut.GetByIdAsync(id);

        // Assert
        Assert.That(result.IsError, Is.False);
        Assert.That(result.Value, Is.SameAs(aggregate));
        _rehydratorMock.Verify(r => r.Rehydrate(model), Times.Once);
    }

    [Test]
    public async Task Synchronize_ShouldMapAndAdd_WhenAggregateIsPending()
    {
        // Arrange
        var id = Guid.NewGuid();
        var aggregate = new TestAggregate(id);
        await _sut.AddAsync(aggregate);

        _mapperMock.Setup(m => m.Map(aggregate, It.IsAny<TestPersistenceModel>()))
            .Returns(Result.Success);

        // Act
        var result = _sut.Synchronize();

        // Assert
        Assert.That(result.IsError, Is.False);
        Assert.That(_sut.AddedModels, Has.Count.EqualTo(1));
        Assert.That(_sut.AddedModels[0].Id, Is.EqualTo(id));
        _mapperMock.Verify(m => m.Map(aggregate, It.Is<TestPersistenceModel>(pm => pm.Id == id)), Times.Once);
    }

    [Test]
    public async Task Synchronize_ShouldMapAndUpdate_WhenAggregateIsCached()
    {
        // Arrange
        var id = Guid.NewGuid();
        var model = new TestPersistenceModel { Id = id };
        var aggregate = new TestAggregate(id);

        _sut.SetPersistenceModel(model);
        _rehydratorMock.Setup(r => r.Rehydrate(model)).Returns(aggregate);
        await _sut.GetByIdAsync(id);

        _mapperMock.Setup(m => m.Map(aggregate, model)).Returns(Result.Success);

        // Act
        var result = _sut.Synchronize();

        // Assert
        Assert.That(result.IsError, Is.False);
        Assert.That(_sut.UpdatedModels, Contains.Item(model));
        _mapperMock.Verify(m => m.Map(aggregate, model), Times.Once);
    }

    [Test]
    public async Task Synchronize_ShouldDelete_WhenAggregateIsRemoved()
    {
        // Arrange
        var id = Guid.NewGuid();
        var model = new TestPersistenceModel { Id = id };
        var aggregate = new TestAggregate(id);

        _sut.SetPersistenceModel(model);
        _rehydratorMock.Setup(r => r.Rehydrate(model)).Returns(aggregate);
        await _sut.GetByIdAsync(id);

        _sut.Remove(aggregate);

        // Act
        var result = _sut.Synchronize();

        // Assert
        Assert.That(result.IsError, Is.False);
        Assert.That(_sut.DeletedModels, Has.Count.EqualTo(1));
        Assert.That(_sut.DeletedModels[0].Id, Is.EqualTo(id));
    }

    [Test]
    public async Task Synchronize_ShouldWriteOutboxMessages_AndClearThem()
    {
        // Arrange
        var id = Guid.NewGuid();
        var aggregate = new TestAggregate(id);
        var domainEvent = new TestDomainEvent();
        aggregate.AddEvent(domainEvent);
        await _sut.AddAsync(aggregate);

        _mapperMock.Setup(m => m.Map(aggregate, It.IsAny<TestPersistenceModel>()))
            .Returns(Result.Success);
        _outboxWriterMock.Setup(w => w.Write(domainEvent)).Returns(Result.Success);

        // Act
        _sut.Synchronize();

        // Assert
        _outboxWriterMock.Verify(w => w.Write(domainEvent), Times.Once);
        Assert.That(aggregate.DomainEvents, Is.Empty);
    }

    // ── Test Helpers ─────────────────────────────────────────────────────────

    public class TestAggregate(Guid id) : AggregateRoot<Guid>(id)
    {
        public void AddEvent(IDomainEvent @event) => Raise(@event);
    }

    public class TestPersistenceModel
    {
        public Guid Id { get; set; }
    }

    public class TestDomainEvent : IDomainEvent
    {
        public DateTimeOffset OccurredAt { get; } = DateTimeOffset.UtcNow;
    }

    public class TestRepository(
        IMapper<TestAggregate, TestPersistenceModel> mapper,
        IRehydrator<TestPersistenceModel, TestAggregate> rehydrator,
        Func<Guid, TestPersistenceModel> createPersistenceModelInstance,
        IOutboxWriter outboxWriter)
        : SynchronizedRepository<TestAggregate, Guid, TestPersistenceModel>(
            mapper, rehydrator, createPersistenceModelInstance, outboxWriter)
    {
        private TestPersistenceModel? _dbModel;
        public List<TestPersistenceModel> AddedModels { get; } = [];
        public List<TestPersistenceModel> UpdatedModels { get; } = [];
        public List<TestPersistenceModel> DeletedModels { get; } = [];

        public void SetPersistenceModel(TestPersistenceModel model) => _dbModel = model;

        protected override Task<ErrorOr<TestPersistenceModel>> GetPersistenceModelAsync(
            Guid id, CancellationToken cancellationToken)
        {
            return Task.FromResult(_dbModel != null && _dbModel.Id == id
                ? ErrorOrFactory.From(_dbModel)
                : Error.NotFound());
        }

        protected override ErrorOr<Success> AddPersistenceModel(TestPersistenceModel persistenceModel)
        {
            AddedModels.Add(persistenceModel);
            return Result.Success;
        }

        protected override ErrorOr<Success> UpdatePersistenceModel(TestPersistenceModel persistenceModel)
        {
            UpdatedModels.Add(persistenceModel);
            return Result.Success;
        }

        protected override ErrorOr<Success> DeletePersistenceModel(TestPersistenceModel stub)
        {
            DeletedModels.Add(stub);
            return Result.Success;
        }
    }
}
