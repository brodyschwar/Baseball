using FluentValidation;

namespace ImportService.Application.Commands.InvokeImportScript;

public class InvokeImportScriptValidator : AbstractValidator<InvokeImportScriptCommand>
{
    public InvokeImportScriptValidator()
    {
        RuleFor(x => x.ScriptId)
            .NotEmpty().WithMessage("ScriptId is required.");

        RuleFor(x => x.Parameters)
            .NotNull().WithMessage("Parameters must not be null.");

        RuleFor(x => x.Configuration)
            .NotNull().WithMessage("Configuration must not be null.");
    }
}
