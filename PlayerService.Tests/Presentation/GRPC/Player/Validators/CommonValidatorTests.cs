using Baseball.Contracts.Player.V1;
using FluentValidation.TestHelper;
using NUnit.Framework;
using PlayerService.Presentation.GRPC.Player.Validators;

namespace PlayerService.Tests.Presentation.GRPC.Player.Validators;

[TestFixture]
public class CommonValidatorTests
{
    [Test]
    public void AddPlayerAliasRequestValidator_Should_Validate()
    {
        var validator = new AddPlayerAliasRequestValidator();
        validator.TestValidate(new AddPlayerAliasRequest { PlayerId = "", Value = "" }).ShouldHaveAnyValidationError();
        validator.TestValidate(new AddPlayerAliasRequest { PlayerId = Guid.NewGuid().ToString(), Value = "Alias" }).ShouldNotHaveAnyValidationErrors();
    }

    [Test]
    public void AssignPlayerExternalIdRequestValidator_Should_Validate()
    {
        var validator = new AssignPlayerExternalIdRequestValidator();
        validator.TestValidate(new AssignPlayerExternalIdRequest { PlayerId = "", ExternalId = new PlayerExternalId { Source = PlayerExternalIdSource.Unspecified, Value = "" } }).ShouldHaveAnyValidationError();
        validator.TestValidate(new AssignPlayerExternalIdRequest { PlayerId = Guid.NewGuid().ToString(), ExternalId = new PlayerExternalId { Source = PlayerExternalIdSource.Retrosheet, Value = "ABC" } }).ShouldNotHaveAnyValidationErrors();
    }

    [Test]
    public void ChangePlayerStatusRequestValidator_Should_Validate()
    {
        var validator = new ChangePlayerStatusRequestValidator();
        validator.TestValidate(new ChangePlayerStatusRequest { PlayerId = "", NewStatus = PlayerStatus.Unspecified, EffectiveFrom = new Date() }).ShouldHaveAnyValidationError();
        validator.TestValidate(new ChangePlayerStatusRequest { PlayerId = Guid.NewGuid().ToString(), NewStatus = PlayerStatus.Active, EffectiveFrom = new Date { Year = 2024, Month = 1, Day = 1 } }).ShouldNotHaveAnyValidationErrors();
    }

    [Test]
    public void PromotePlayerAliasToPrimaryRequestValidator_Should_Validate()
    {
        var validator = new PromotePlayerAliasToPrimaryRequestValidator();
        validator.TestValidate(new PromotePlayerAliasToPrimaryRequest { PlayerId = "", AliasId = "" }).ShouldHaveAnyValidationError();
        validator.TestValidate(new PromotePlayerAliasToPrimaryRequest { PlayerId = Guid.NewGuid().ToString(), AliasId = Guid.NewGuid().ToString() }).ShouldNotHaveAnyValidationErrors();
    }

    [Test]
    public void RemovePlayerAliasRequestValidator_Should_Validate()
    {
        var validator = new RemovePlayerAliasRequestValidator();
        validator.TestValidate(new RemovePlayerAliasRequest { PlayerId = "", AliasId = "" }).ShouldHaveAnyValidationError();
        validator.TestValidate(new RemovePlayerAliasRequest { PlayerId = Guid.NewGuid().ToString(), AliasId = Guid.NewGuid().ToString() }).ShouldNotHaveAnyValidationErrors();
    }

    [Test]
    public void RemovePlayerExternalIdRequestValidator_Should_Validate()
    {
        var validator = new RemovePlayerExternalIdRequestValidator();
        validator.TestValidate(new RemovePlayerExternalIdRequest { PlayerId = "", Source = PlayerExternalIdSource.Unspecified }).ShouldHaveAnyValidationError();
        validator.TestValidate(new RemovePlayerExternalIdRequest { PlayerId = Guid.NewGuid().ToString(), Source = PlayerExternalIdSource.MlbStatsApi }).ShouldNotHaveAnyValidationErrors();
    }

    [Test]
    public void ResolvePlayerByNameRequestValidator_Should_Validate()
    {
        var validator = new ResolvePlayerByNameRequestValidator();
        validator.TestValidate(new ResolvePlayerByNameRequest { Name = "" }).ShouldHaveAnyValidationError();
        validator.TestValidate(new ResolvePlayerByNameRequest { Name = "John Doe" }).ShouldNotHaveAnyValidationErrors();
    }

    [Test]
    public void UpdatePlayerCoreAttributesRequestValidator_Should_Validate()
    {
        var validator = new UpdatePlayerCoreAttributesRequestValidator();
        validator.TestValidate(new UpdatePlayerCoreAttributesRequest { PlayerId = "", HeightInches = 150 }).ShouldHaveAnyValidationError();
        validator.TestValidate(new UpdatePlayerCoreAttributesRequest { PlayerId = Guid.NewGuid().ToString(), HeightInches = 75 }).ShouldNotHaveAnyValidationErrors();
    }
}
