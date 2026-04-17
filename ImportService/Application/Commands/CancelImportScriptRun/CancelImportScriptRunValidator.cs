using FluentValidation;

namespace ImportService.Application.Commands.CancelImportScriptRun;

public class CancelImportScriptRunValidator : AbstractValidator<CancelImportScriptRunCommand>
{
    public CancelImportScriptRunValidator()
    {
        RuleFor(x => x.RunId.Value)
            .NotEmpty().WithMessage("RunId is required.");
    }
}
