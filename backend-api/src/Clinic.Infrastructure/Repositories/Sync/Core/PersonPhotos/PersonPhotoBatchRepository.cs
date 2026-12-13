using Clinic.Contracts.Sync.Core.PersonPhotos;
using Clinic.Contracts.Common;
using Clinic.Infrastructure.Persistence;
using Clinic.Sync.Common;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Repositories.Sync.Core.PersonPhotos;

public sealed class PersonPhotoBatchRepository(ClinicDbContext db)
{
    public const int MaxPhotos = 10;
    /// <summary>
    /// Encoded cap for one request. A raw image must stay at or below three quarters of this
    /// or its Base64 form cannot fit.
    /// </summary>
    public const int MaxEncodedCharacters = ProfilePhotoLimit.MaxEncodedCharacters;

    public const int MaxSinglePhotoBytes = ProfilePhotoLimit.MaxDecodedBytes;

    public async Task<PersonPhotoBatchResponsePayload> ApplyAsync(
        PersonPhotoBatchPayload request,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(request.CustomerId, out Guid customerId))
        {
            throw new PersonPhotoBatchException("customer_id must be a GUID.", 422);
        }

        if (!Guid.TryParse(request.BatchId, out Guid batchId))
        {
            throw new PersonPhotoBatchException("batch_id must be a GUID.", 422);
        }

        if (request.Photos.Count == 0 || request.Photos.Count > MaxPhotos)
        {
            throw new PersonPhotoBatchException(
                $"A photo batch must contain 1 to {MaxPhotos} photos.",
                422);
        }

        int encoded = request.Photos.Sum(photo => photo.ProfilePhoto?.Length ?? 0);
        if (encoded > MaxEncodedCharacters)
        {
            throw new PersonPhotoBatchException(
                "Photo batch exceeds the 4 MB encoded limit.",
                422);
        }

        // The in-memory test provider rejects transactions. SQL Server applies the batch atomically.
        // EnableRetryOnFailure rejects a transaction started outside its execution strategy.
        if (!db.Database.IsRelational())
        {
            return await ApplyBatchAsync(customerId, batchId, request.Photos, cancellationToken);
        }

        var strategy = db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            try
            {
                PersonPhotoBatchResponsePayload response = await ApplyBatchAsync(
                    customerId,
                    batchId,
                    request.Photos,
                    cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return response;
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        });
    }

    private async Task<PersonPhotoBatchResponsePayload> ApplyBatchAsync(
        Guid customerId,
        Guid batchId,
        IReadOnlyList<PersonPhotoPayload> photos,
        CancellationToken cancellationToken)
    {
        var response = new PersonPhotoBatchResponsePayload
        {
            CustomerId = customerId,
            BatchId = batchId,
        };
        int applied = 0;
        int skipped = 0;
        List<ResponseError> errors = [];
        DateTimeOffset appliedAt = DateTimeOffset.UtcNow;

        foreach (PersonPhotoPayload photo in photos)
        {
            if (string.IsNullOrWhiteSpace(photo.CoreId) || string.IsNullOrWhiteSpace(photo.ProfilePhoto))
            {
                errors.Add(new ResponseError
                {
                    Code = "PERSON_PHOTO_INVALID",
                    Message = "Each photo requires core_id and profile_photo.",
                    CoreId = photo.CoreId,
                });
                continue;
            }

            if (ProfilePhotoLimit.ExceedsEncodedLimit(photo.ProfilePhoto))
            {
                errors.Add(new ResponseError
                {
                    Code = "PERSON_PHOTO_INVALID",
                    Message = "Photo exceeds the 4 MB encoded limit.",
                    CoreId = photo.CoreId,
                });
                continue;
            }

            byte[] bytes;
            try
            {
                bytes = Convert.FromBase64String(photo.ProfilePhoto.Trim());
            }
            catch (FormatException)
            {
                errors.Add(new ResponseError
                {
                    Code = "PERSON_PHOTO_INVALID",
                    Message = $"Photo for core_id '{photo.CoreId}' is not valid Base64.",
                    CoreId = photo.CoreId,
                });
                continue;
            }

            int written = await WritePhotoAsync(customerId, photo.CoreId, bytes, appliedAt, cancellationToken);

            if (written == 1)
            {
                applied++;
                continue;
            }

            bool exists = await db.Persons.AnyAsync(
                person => person.CustomerId == customerId && person.CoreId == photo.CoreId,
                cancellationToken);
            if (!exists)
            {
                errors.Add(new ResponseError
                {
                    Code = "PERSON_PHOTO_NOT_FOUND",
                    Message = $"Person with core_id '{photo.CoreId}' does not exist for this clinic.",
                    CoreId = photo.CoreId,
                });
                continue;
            }

            skipped++;
        }

        response.AppliedCount = applied;
        response.SkippedCount = skipped;
        response.Errors = errors;
        return response;
    }

    /// <summary>
    /// SQL Server updates the row only while profile_photo_updated_at is still null.
    /// The in-memory provider used by tests cannot run that statement, so it updates the tracked row.
    /// </summary>
    private async Task<int> WritePhotoAsync(
        Guid customerId,
        string coreId,
        byte[] bytes,
        DateTimeOffset appliedAt,
        CancellationToken cancellationToken)
    {
        if (db.Database.IsRelational())
        {
            return await db.Persons
                .Where(person =>
                    person.CustomerId == customerId &&
                    person.CoreId == coreId &&
                    person.ProfilePhotoUpdatedAt == null)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(person => person.ProfilePhoto, bytes)
                        .SetProperty(person => person.ProfilePhotoUpdatedAt, appliedAt),
                    cancellationToken);
        }

        var person = await db.Persons.FirstOrDefaultAsync(
            candidate => candidate.CustomerId == customerId && candidate.CoreId == coreId,
            cancellationToken);
        if (person is null || person.ProfilePhotoUpdatedAt is not null)
            return 0;

        person.ProfilePhoto = bytes;
        person.ProfilePhotoUpdatedAt = appliedAt;
        await db.SaveChangesAsync(cancellationToken);
        return 1;
    }
}

public sealed class PersonPhotoBatchException(string message, int statusCode) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
}
