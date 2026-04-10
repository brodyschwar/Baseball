using FluentValidation;

namespace ImportService.Application.Commands.RetryFailedRows;

public class RetryFailedRowsValidator : AbstractValidator<RetryFailedRowsCommand>
{
    public RetryFailedRowsValidator()
    {
        RuleFor(c => c.ImportJobId.Value)
            .NotEmpty().WithMessage("ImportJobId is required.");
    }
}
