using Clinic.Contracts.Common;
using FluentValidation.Results;

namespace Clinic.Sync.Core.Push.Context;

public sealed class CorePushSyncContextResults
{
    private readonly List<ResponseError> _errors = [];
    private readonly List<ResponseError> _warnings = [];

    public int CreatedCount { get; set; }
    public int UpdatedCount { get; set; }
    public int DeletedCount { get; set; }

    public IReadOnlyList<ResponseError> Errors => _errors;
    public IReadOnlyList<ResponseError> Warnings => _warnings;

    public void AddCreated()
    {
        CreatedCount++;
    }

    public void AddUpdated()
    {
        UpdatedCount++;
    }

    public void AddDeleted()
    {
        DeletedCount++;
    }

    public void AddError(ResponseError error)
    {
        ArgumentNullException.ThrowIfNull(error);

        _errors.Add(error);
    }

    public void AddWarning(ResponseError warning)
    {
        ArgumentNullException.ThrowIfNull(warning);

        _warnings.Add(warning);
    }

    public void AddErrors(IEnumerable<ResponseError> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);

        _errors.AddRange(errors);
    }

    public void AddWarnings(IEnumerable<ResponseError> warnings)
    {
        ArgumentNullException.ThrowIfNull(warnings);

        _warnings.AddRange(warnings);
    }

    public void AddValidationWarnings(IEnumerable<ValidationFailure> warnings)
    {
        foreach (var warning in warnings)
        {
            _warnings.Add(new ResponseError
            {
                Code = warning.ErrorCode,
                Message = warning.ErrorMessage
            });
        }
    }
}
