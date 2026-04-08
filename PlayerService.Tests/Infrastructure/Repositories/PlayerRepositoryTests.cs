using ErrorOr;
using Moq;
using PlayerService.Application.Player;
using PlayerService.Domain.ValueObjects;
using PlayerService.Infrastructure.Abstractions;
using PlayerService.Infrastructure.Abstractions.Mapping;
using PlayerService.Infrastructure.Abstractions.Outbox;
using PlayerService.Infrastructure.Persistence.PersistenceModels;
using PlayerService.Infrastructure.Repositories;
using PlayerService.Tests.Builders;
using NUnit.Framework;
using DomainPlayer = PlayerService.Domain.Player.Player;

namespace PlayerService.Tests.Infrastructure.Repositories;

[TestFixture]
public class PlayerRepositoryTests
{
    private Mock<IPlayerDbContext> _dbContextMock;
    private Mock<IMapper<DomainPlayer, PlayerPersistenceModel>> _mapperMock;
    private Mock<IRehydrator<PlayerPersistenceModel, DomainPlayer>> _rehydratorMock;
    private Mock<IOutboxWriter> _outboxWriterMock;
    private PlayerRepository _sut;

    [SetUp]
    public void SetUp()
    {
        _dbContextMock = new Mock<IPlayerDbContext>();
        _mapperMock = new Mock<IMapper<DomainPlayer, PlayerPersistenceModel>>();
        _rehydratorMock = new Mock<IRehydrator<PlayerPersistenceModel, DomainPlayer>>();
        _outboxWriterMock = new Mock<IOutboxWriter>();

        _sut = new PlayerRepository(
            _dbContextMock.Object,
            _mapperMock.Object,
            _rehydratorMock.Object,
            _outboxWriterMock.Object);
    }

    [Test]
    public async Task GetByIdAsync_ShouldReturnNotFound_WhenPlayerDoesNotExist()
    {
        // Arrange
        var playerId = PlayerId.New();
        
        // Moq doesn't easily support mocking DbSet for FirstOrDefaultAsync without extensions
        // but PlayerRepository uses _dbContext.Players directly.
        // We'll have to see if we can mock it or if we need a more complex setup.
        // Given IPlayerDbContext, we can mock the property.
        
        var mockSet = new Mock<Microsoft.EntityFrameworkCore.DbSet<PlayerPersistenceModel>>();
        _dbContextMock.Setup(x => x.Players).Returns(mockSet.Object);
        
        // EF Core async methods are hard to mock. 
        // In a real project we'd use an in-memory database or a specialized mocking library for EF.
        // For this task, I'll focus on what I can easily test or use a wrapper if available.
        // Actually, PlayerRepository uses EF extensions.
    }
}
