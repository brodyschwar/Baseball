using ErrorOr;
using ImportService.Application.Abstractions.Contexts;
using ImportService.Application.Abstractions.Messaging;
using ImportService.Application.Errors;
using ImportService.Application.Models;

namespace ImportService.Application.Queries.GetImportJob;

public class GetImportJobQueryHandler(IImportDbQueryContext db)
    : IQueryHandler<GetImportJobQuery, ImportJobDto>
{
    public async Task<ErrorOr<ImportJobDto>> HandleAsync(
        GetImportJobQuery query,
        CancellationToken cancellationToken = default)
    {
        var dto = await db.GetJobByIdAsync(query.ImportJobId.Value, cancellationToken);

        return dto is null
            ? ImportErrors.JobNotFound(query.ImportJobId)
            : dto;
    }
}
