using Clinic.Contracts.Sync.Mobile.Photos;
using Clinic.Contracts.Common;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Mobile.Photos;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Repositories.Sync.Mobile.Photos;

public sealed class MobilePatientPhotoRepository(ClinicDbContext db)
{
    private readonly ClinicDbContext _db = db;

    public async Task<ServiceResponse<MobilePatientPhotoResponsePayload>> ListAsync(
        MobilePatientPhotoRequestPayload request,
        CancellationToken cancellationToken)
    {
        Guid customerId = Guid.Parse(request.CustomerId!);
        int limit = request.Limit ?? MobilePatientPhotoPagePlanner.MaxPhotos;
        Guid? afterPatientId = Guid.TryParse(request.AfterPatientId, out Guid parsedAfter)
            ? parsedAfter
            : null;

        List<PhotoCandidateRow> scanned = await Project(Query(customerId, request.UpdatedAfter, afterPatientId))
            .OrderBy(row => row.UpdatedAt)
            .ThenBy(row => row.PatientId)
            .Take(MobilePatientPhotoPagePlanner.MaxScan + 1)
            .ToListAsync(cancellationToken);

        bool moreBeyondWindow = scanned.Count > MobilePatientPhotoPagePlanner.MaxScan;
        List<MobilePatientPhotoCandidate> window = scanned
            .Take(MobilePatientPhotoPagePlanner.MaxScan)
            .Select(row => new MobilePatientPhotoCandidate(
                row.PatientId,
                row.UpdatedAt,
                row.RawLength))
            .ToList();

        MobilePatientPhotoPagePlan plan = MobilePatientPhotoPagePlanner.Plan(window, limit);
        bool consumedWindow = plan.Cursor is { } cursor
            && window.Count > 0
            && window[^1].PatientId == cursor.PatientId
            && !plan.StoppedEarly;

        Dictionary<Guid, byte[]?> blobs = await LoadBlobsAsync(plan, cancellationToken);
        var photos = new List<MobilePatientPhotoRecord>(plan.Included.Count);
        foreach (MobilePatientPhotoCandidate included in plan.Included)
        {
            blobs.TryGetValue(included.PatientId, out byte[]? bytes);
            photos.Add(new MobilePatientPhotoRecord
            {
                Id = included.PatientId,
                ProfilePhoto = included.RawLength > 0 ? Encode(bytes) : null
            });
        }

        var response = new MobilePatientPhotoResponsePayload
        {
            Photos = photos,
            HasMore = plan.StoppedEarly || (moreBeyondWindow && consumedWindow),
            NextPatientId = plan.Cursor?.PatientId,
            UpdatedAfter = plan.Cursor is { } planned
                ? TimeHelper.ToUnixMilliseconds(planned.UpdatedAt)
                : null
        };

        return ServiceResponse.Success(response, 200);
    }

    private IQueryable<Patient> Query(
        Guid customerId,
        long? updatedAfter,
        Guid? afterPatientId)
    {
        IQueryable<Patient> query = _db.Patients
            .AsNoTracking()
            .Where(patient =>
                patient.CustomerId == customerId &&
                patient.DeletedAt == null &&
                patient.Person.DeletedAt == null &&
                patient.Person.ProfilePhotoUpdatedAt != null);

        if (updatedAfter is not long milliseconds)
            return query;

        DateTimeOffset cursor = TimeHelper.FromUnixMilliseconds(milliseconds);
        DateTimeOffset cursorEnd = cursor.AddMilliseconds(1);
        if (afterPatientId is Guid afterId)
        {
            return query.Where(patient =>
                patient.Person.ProfilePhotoUpdatedAt >= cursorEnd ||
                (patient.Person.ProfilePhotoUpdatedAt >= cursor &&
                 patient.Person.ProfilePhotoUpdatedAt < cursorEnd &&
                 patient.Id.CompareTo(afterId) > 0));
        }

        return query.Where(patient => patient.Person.ProfilePhotoUpdatedAt >= cursorEnd);
    }

    private static IQueryable<PhotoCandidateRow> Project(IQueryable<Patient> query) =>
        query.Select(patient => new PhotoCandidateRow
        {
            PatientId = patient.Id,
            UpdatedAt = patient.Person.ProfilePhotoUpdatedAt!.Value,
            RawLength = patient.Person.ProfilePhoto == null ? 0 : patient.Person.ProfilePhoto.Length
        });

    private async Task<Dictionary<Guid, byte[]?>> LoadBlobsAsync(
        MobilePatientPhotoPagePlan plan,
        CancellationToken cancellationToken)
    {
        Guid[] ids = plan.Included
            .Where(candidate => candidate.RawLength > 0)
            .Select(candidate => candidate.PatientId)
            .ToArray();

        if (ids.Length == 0)
            return [];

        return await _db.Patients
            .AsNoTracking()
            .Where(patient => ids.Contains(patient.Id))
            .Select(patient => new { patient.Id, patient.Person.ProfilePhoto })
            .ToDictionaryAsync(row => row.Id, row => row.ProfilePhoto, cancellationToken);
    }

    private static string? Encode(byte[]? profilePhoto)
    {
        if (profilePhoto is null || profilePhoto.Length == 0)
            return null;

        return Convert.ToBase64String(profilePhoto);
    }

    private sealed class PhotoCandidateRow
    {
        public Guid PatientId { get; set; }

        public DateTimeOffset UpdatedAt { get; set; }

        public int RawLength { get; set; }
    }
}
