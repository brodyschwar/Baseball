using ErrorOr;
using ImportService.Application.Abstractions.Repositories;
using ImportService.Application.Abstractions.Scripts;
using ImportService.Application.Commands.InvokeImportScript;
using ImportService.Domain.Enums;
using ImportService.Tests.Builders;
using Microsoft.Extensions.Time.Testing;
using Moq;
using ImportScriptRun = ImportService.Domain.ImportScriptRun.ImportScriptRun;

namespace ImportService.Tests.Application.Commands;

[TestFixture]
public class InvokeImportScriptCommandHandlerTests
{
    private static readonly FakeTimeProvider Clock =
        new(new DateTimeOffset(2025, 1, 1, 12, 0, 0, TimeSpan.Zero));

    private Mock<IImportScriptRegistry> _registry;
    private Mock<IParameterValidator> _parameterValidator;
    private Mock<IImportScriptRunRepository> _runRepo;
    private Mock<IUnitOfWork> _unitOfWork;
    private InvokeImportScriptCommandHandler _sut;

    [SetUp]
    public void SetUp()
    {
        _registry = new Mock<IImportScriptRegistry>();
        _parameterValidator = new Mock<IParameterValidator>();
        _runRepo = new Mock<IImportScriptRunRepository>();
        _unitOfWork = new Mock<IUnitOfWork>();
        _sut = new InvokeImportScriptCommandHandler(
            _registry.Object, _parameterValidator.Object,
            _runRepo.Object, _unitOfWork.Object, Clock);
    }

    private static InvokeImportScriptCommand MakeCommand(
        string scriptId = "mlb-stadiums",
        Dictionary<string, string>? parameters = null) =>
        new(scriptId,
            parameters ?? new Dictionary<string, string>(),
            new ScriptRunConfiguration(ConflictMode.SkipExisting, FailureMode.ContinueOnError));

    // --- ScriptId resolution ---

    [Test]
    public async Task HandleAsync_WhenScriptNotFound_ReturnsValidationError()
    {
        IImportScript? script = null;
        _registry.Setup(r => r.TryGet("unknown-script", out script)).Returns(false);

        var result = await _sut.HandleAsync(MakeCommand("unknown-script"));

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("ImportScript.NotFound"));
    }

    // --- Parameter validation ---

    [Test]
    public async Task HandleAsync_WhenParametersInvalid_ReturnsValidationError()
    {
        var script = FakeScript("mlb-stadiums");
        _registry.Setup(r => r.TryGet("mlb-stadiums", out script)).Returns(true);
        _parameterValidator
            .Setup(v => v.Validate(script, It.IsAny<IReadOnlyDictionary<string, string>>()))
            .Returns([new ParameterValidationError("year", "Year is required.")]);

        var result = await _sut.HandleAsync(MakeCommand());

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("ImportScript.InvalidParameters"));
        Assert.That(result.FirstError.Description, Does.Contain("year"));
    }

    // --- Happy path ---

    [Test]
    public async Task HandleAsync_WhenValid_CreatesRunAndReturnsId()
    {
        var script = FakeScript("mlb-stadiums");
        _registry.Setup(r => r.TryGet("mlb-stadiums", out script)).Returns(true);
        _parameterValidator
            .Setup(v => v.Validate(It.IsAny<IImportScript>(), It.IsAny<IReadOnlyDictionary<string, string>>()))
            .Returns([]);
        _runRepo.Setup(r => r.AddAsync(It.IsAny<ImportScriptRun>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);
        _unitOfWork.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);

        var result = await _sut.HandleAsync(MakeCommand());

        Assert.That(result.IsError, Is.False);
        Assert.That(result.Value.Value, Is.Not.EqualTo(Guid.Empty));
        _runRepo.Verify(r => r.AddAsync(
            It.Is<ImportScriptRun>(run =>
                run.ScriptId == "mlb-stadiums" &&
                run.ScriptName == "MLB Stadiums"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task HandleAsync_WhenValid_SerializesParametersToJson()
    {
        var script = FakeScript("mlb-stadiums");
        _registry.Setup(r => r.TryGet("mlb-stadiums", out script)).Returns(true);
        _parameterValidator
            .Setup(v => v.Validate(It.IsAny<IImportScript>(), It.IsAny<IReadOnlyDictionary<string, string>>()))
            .Returns([]);
        _runRepo.Setup(r => r.AddAsync(It.IsAny<ImportScriptRun>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);
        _unitOfWork.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);

        await _sut.HandleAsync(MakeCommand(parameters: new Dictionary<string, string> { ["year"] = "2024" }));

        _runRepo.Verify(r => r.AddAsync(
            It.Is<ImportScriptRun>(run =>
                run.ParametersJson.Contains("\"year\"") && run.ParametersJson.Contains("2024")),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task HandleAsync_WhenCommitFails_ReturnsErrors()
    {
        var script = FakeScript("mlb-stadiums");
        _registry.Setup(r => r.TryGet("mlb-stadiums", out script)).Returns(true);
        _parameterValidator
            .Setup(v => v.Validate(It.IsAny<IImportScript>(), It.IsAny<IReadOnlyDictionary<string, string>>()))
            .Returns([]);
        _runRepo.Setup(r => r.AddAsync(It.IsAny<ImportScriptRun>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success);
        _unitOfWork.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Error.Failure("Db.Error", "connection lost"));

        var result = await _sut.HandleAsync(MakeCommand());

        Assert.That(result.IsError, Is.True);
    }

    // --- Helpers ---

    private static IImportScript FakeScript(string id)
    {
        var mock = new Mock<IImportScript>();
        mock.Setup(s => s.Id).Returns(id);
        mock.Setup(s => s.Name).Returns("MLB Stadiums");
        mock.Setup(s => s.Parameters).Returns([]);
        return mock.Object;
    }
}
