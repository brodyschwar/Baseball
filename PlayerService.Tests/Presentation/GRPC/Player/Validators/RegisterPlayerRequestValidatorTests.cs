using Baseball.Contracts.Player.V1;
using FluentValidation.TestHelper;
using NUnit.Framework;
using PlayerService.Presentation.GRPC.Player.Validators;

namespace PlayerService.Tests.Presentation.GRPC.Player.Validators;

[TestFixture]
public class RegisterPlayerRequestValidatorTests
{
    private RegisterPlayerRequestValidator _validator;

    [SetUp]
    public void SetUp()
    {
        _validator = new RegisterPlayerRequestValidator();
    }

    [Test]
    public void Should_Have_Error_When_FullName_Is_Null()
    {
        var request = new RegisterPlayerRequest { FullName = null };
        var result = _validator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(r => r.FullName);
    }

    [Test]
    public void Should_Have_Error_When_Name_Parts_Are_Empty()
    {
        var request = new RegisterPlayerRequest
        {
            FullName = new FullName { First = "", Last = "" }
        };
        var result = _validator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(r => r.FullName.First);
        result.ShouldHaveValidationErrorFor(r => r.FullName.Last);
    }

    [Test]
    public void Should_Have_Error_When_DateOfBirth_Is_Unset()
    {
        var request = new RegisterPlayerRequest { DateOfBirth = new Date() };
        var result = _validator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(r => r.DateOfBirth);
    }

    [Test]
    public void Should_Have_Error_When_BirthCity_Is_Incomplete()
    {
        var request = new RegisterPlayerRequest
        {
            BirthCity = new BirthCity { City = "", Country = "" }
        };
        var result = _validator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(r => r.BirthCity.City);
        result.ShouldHaveValidationErrorFor(r => r.BirthCity.Country);
    }

    [Test]
    public void Should_Have_Error_When_Enums_Are_Unspecified()
    {
        var request = new RegisterPlayerRequest
        {
            BattingHandedness = BattingHandedness.Unspecified,
            ThrowingHandedness = ThrowingHandedness.Unspecified
        };
        var result = _validator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(r => r.BattingHandedness);
        result.ShouldHaveValidationErrorFor(r => r.ThrowingHandedness);
    }

    [Test]
    public void Should_Have_Error_When_Height_Is_Invalid()
    {
        var request = new RegisterPlayerRequest { HeightInches = 150 };
        var result = _validator.TestValidate(request);
        result.ShouldHaveValidationErrorFor(r => r.HeightInches);
    }

    [Test]
    public void Should_Have_Error_When_ExternalId_Is_Invalid()
    {
        var request = new RegisterPlayerRequest();
        request.InitialExternalIds.Add(new PlayerExternalId { Source = PlayerExternalIdSource.Unspecified, Value = "" });
        
        var result = _validator.TestValidate(request);
        result.ShouldHaveValidationErrorFor("InitialExternalIds[0].Source");
        result.ShouldHaveValidationErrorFor("InitialExternalIds[0].Value");
    }

    [Test]
    public void Should_Be_Valid_When_Request_Is_Correct()
    {
        var request = new RegisterPlayerRequest
        {
            FullName = new FullName { First = "John", Last = "Doe" },
            DateOfBirth = new Date { Year = 1990, Month = 1, Day = 1 },
            BirthCity = new BirthCity { City = "New York", Country = "USA" },
            BattingHandedness = BattingHandedness.Right,
            ThrowingHandedness = ThrowingHandedness.Right,
            HeightInches = 72
        };

        var result = _validator.TestValidate(request);
        result.ShouldNotHaveAnyValidationErrors();
    }
}
