using ImportService.Application.Abstractions.Messaging;
using ImportService.Domain.ValueObjects;

namespace ImportService.Application.Commands.RetryFailedRows;

public record RetryFailedRowsCommand(ImportJobId ImportJobId) : ICommand;
