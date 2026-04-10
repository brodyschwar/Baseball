using FluentValidation;

namespace ImportService.Application.Commands.UploadImportFile;

public class UploadImportFileValidator : AbstractValidator<UploadImportFileCommand>
{
    public UploadImportFileValidator()
    {
        RuleFor(c => c.FileName)
            .NotEmpty().WithMessage("FileName is required.");

        RuleFor(c => c.CsvStream)
            .NotNull().WithMessage("CsvStream is required.");

        RuleFor(c => c.EntityType)
            .IsInEnum().WithMessage("EntityType is not a valid value.");

        RuleFor(c => c.Source)
            .IsInEnum().WithMessage("Source is not a valid value.");
    }
}
