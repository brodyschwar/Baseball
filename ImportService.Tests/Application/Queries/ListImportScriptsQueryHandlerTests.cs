using ImportService.Application.Abstractions.Scripts;
using ImportService.Application.Queries.ListImportScripts;
using ImportService.Domain.Enums;
using Moq;

namespace ImportService.Tests.Application.Queries;

[TestFixture]
public class ListImportScriptsQueryHandlerTests
{
    private Mock<IImportScriptRegistry> _registry;
    private ListImportScriptsQueryHandler _sut;

    [SetUp]
    public void SetUp()
    {
        _registry = new Mock<IImportScriptRegistry>();
        _sut = new ListImportScriptsQueryHandler(_registry.Object);
    }

    [Test]
    public async Task HandleAsync_WhenNoScripts_ReturnsEmptyList()
    {
        _registry.Setup(r => r.GetAll()).Returns([]);

        var result = await _sut.HandleAsync(new ListImportScriptsQuery());

        Assert.That(result.IsError, Is.False);
        Assert.That(result.Value, Is.Empty);
    }

    [Test]
    public async Task HandleAsync_MapsScriptToDto()
    {
        var script = MakeScript("mlb-stadiums", "MLB Stadiums", "Seeds MLB stadiums",
            [EntityType.Stadium], [ImportSource.MlbStatsApi],
            [new ParameterDescriptor("year", ParameterType.Integer, Required: true, "Season year", null)]);

        _registry.Setup(r => r.GetAll()).Returns([script]);

        var result = await _sut.HandleAsync(new ListImportScriptsQuery());

        Assert.That(result.IsError, Is.False);
        Assert.That(result.Value, Has.Count.EqualTo(1));

        var dto = result.Value[0];
        Assert.Multiple(() =>
        {
            Assert.That(dto.Id, Is.EqualTo("mlb-stadiums"));
            Assert.That(dto.Name, Is.EqualTo("MLB Stadiums"));
            Assert.That(dto.Description, Is.EqualTo("Seeds MLB stadiums"));
            Assert.That(dto.EntityTypes, Is.EqualTo(new[] { "Stadium" }));
            Assert.That(dto.SupportedSources, Is.EqualTo(new[] { "MlbStatsApi" }));
            Assert.That(dto.Parameters, Has.Count.EqualTo(1));
        });

        var param = dto.Parameters[0];
        Assert.Multiple(() =>
        {
            Assert.That(param.Name, Is.EqualTo("year"));
            Assert.That(param.Type, Is.EqualTo("Integer"));
            Assert.That(param.Required, Is.True);
        });
    }

    [Test]
    public async Task HandleAsync_ReturnsAllRegisteredScripts()
    {
        _registry.Setup(r => r.GetAll()).Returns([
            MakeScript("mlb-stadiums", "MLB Stadiums", "", [], [], []),
            MakeScript("mlb-teams", "MLB Teams", "", [], [], []),
        ]);

        var result = await _sut.HandleAsync(new ListImportScriptsQuery());

        Assert.That(result.Value, Has.Count.EqualTo(2));
    }

    private static IImportScript MakeScript(
        string id, string name, string description,
        IReadOnlyList<EntityType> entityTypes,
        IReadOnlyList<ImportSource> sources,
        IReadOnlyList<ParameterDescriptor> parameters)
    {
        var mock = new Mock<IImportScript>();
        mock.Setup(s => s.Id).Returns(id);
        mock.Setup(s => s.Name).Returns(name);
        mock.Setup(s => s.Description).Returns(description);
        mock.Setup(s => s.EntityTypes).Returns(entityTypes);
        mock.Setup(s => s.SupportedSources).Returns(sources);
        mock.Setup(s => s.Parameters).Returns(parameters);
        return mock.Object;
    }
}
