using FluentValidation;

namespace ImportService.Application.Commands.UploadImportFile;

public class UploadImportFileValidator : AbstractValidator<UploadImportFileCommand>
{
    public UploadImportFileValidator()
    {
        RuleFor(c => c.FileName)
            .NotEmpty().WithMessage("FileName is required.")
            .MaximumLength(255).WithMessage("FileName must not exceed 255 characters.")
            .Must(f => !f.Contains('/') && !f.Contains('\\') && !f.Contains('\0'))
            .WithMessage("FileName must not contain path separators or null bytes.");

        RuleFor(c => c.CsvStream)
            .NotNull().WithMessage("CsvStream is required.");

        RuleFor(c => c.EntityType)
            .IsInEnum().WithMessage("EntityType is not a valid value.");

        RuleFor(c => c.Source)
            .IsInEnum().WithMessage("Source is not a valid value.");
    }
}
