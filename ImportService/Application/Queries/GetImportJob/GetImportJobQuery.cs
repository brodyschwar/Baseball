using ImportService.Application.Abstractions.Messaging;
using ImportService.Application.Models;
using ImportService.Domain.ValueObjects;

namespace ImportService.Application.Queries.GetImportJob;

public record GetImportJobQuery(ImportJobId ImportJobId) : IQuery<ImportJobDto>;
