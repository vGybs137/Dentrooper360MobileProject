using Clinic.Contracts.Sync.Mobile.Pull;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Sync.Mobile.Pull.Abstraction;
using Clinic.Sync.Mobile.Pull.Context;
using Clinic.Infrastructure.Repositories.Sync.Mobile.Pull.Helpers;
using Clinic.Sync.Mobile.Pull.Helpers;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Repositories.Sync.Mobile.Pull;

public sealed class MobilePullSyncPaymentRepository(ClinicDbContext db)
    : IMobilePullSyncTableRepository<MobilePullPaymentRecord>
{
    private readonly ClinicDbContext _db = db;

    public async Task<IReadOnlyList<MobilePullTableChange<MobilePullPaymentRecord>>> LoadAsync(
        MobilePullSyncContext context,
        CancellationToken cancellationToken)
    {
        List<Payment> rows = await _db.Payments
            .AsNoTracking()
            .Include(payment => payment.Type)
            .Include(payment => payment.Method)
            .Include(payment => payment.Currency)
            .Where(payment =>
                payment.CustomerId == context.CustomerId &&
                payment.LastModifiedAt > context.LastPulledSince)
            .ToListAsync(cancellationToken);

        if (rows.Count == 0)
            return [];

        List<MobilePullTableChange<MobilePullPaymentRecord>> changes = new(rows.Count);

        foreach (Payment payment in rows)
        {
            if (MobilePullProviderPanelRules.ShouldEmitScopeExitDelete(context, payment.ProviderId))
            {
                changes.Add(new MobilePullTableChange<MobilePullPaymentRecord>(
                    SyncEntityOperation.Deleted,
                    null,
                    payment.Id));
                continue;
            }

            if (!MobilePullProviderPanelRules.BelongsToProvider(context, payment.ProviderId))
                continue;

            SyncEntityOperation operation = MobilePullChangeClassifier.Classify(payment, context.LastPulledSince);

            if (operation == SyncEntityOperation.Deleted)
            {
                changes.Add(new MobilePullTableChange<MobilePullPaymentRecord>(
                    operation,
                    null,
                    payment.Id));
                continue;
            }

            changes.Add(new MobilePullTableChange<MobilePullPaymentRecord>(
                operation,
                Map(payment),
                null));
        }

        return changes;
    }

    public async Task<IReadOnlyList<MobilePullTableChange<MobilePullPaymentRecord>>> LoadAllAsync(
        MobilePullSyncContext context,
        CancellationToken cancellationToken)
    {
        IQueryable<Payment> query = _db.Payments
            .AsNoTracking()
            .Include(payment => payment.Type)
            .Include(payment => payment.Method)
            .Include(payment => payment.Currency)
            .Where(payment => payment.CustomerId == context.CustomerId);

        if (MobilePullProviderPanelRules.IsProviderPanel(context))
            query = query.Where(payment => payment.ProviderId == context.ProviderId);

        List<Payment> rows = await query.ToListAsync(cancellationToken);
        return BuildFullSyncChanges(rows);
    }

    public async Task<IReadOnlyList<MobilePullTableChange<MobilePullPaymentRecord>>> LoadForMigrationColumnsAsync(
        MobilePullSyncContext context,
        IReadOnlyList<string> columns,
        CancellationToken cancellationToken)
    {
        if (columns.Count == 0)
            return [];

        IQueryable<Payment> query = _db.Payments
            .AsNoTracking()
            .Include(payment => payment.Type)
            .Include(payment => payment.Method)
            .Include(payment => payment.Currency)
            .Where(payment =>
                payment.CustomerId == context.CustomerId &&
                payment.DeletedAt == null);

        if (MobilePullProviderPanelRules.IsProviderPanel(context))
            query = query.Where(payment => payment.ProviderId == context.ProviderId);

        List<Payment> rows = await query.ToListAsync(cancellationToken);

        List<MobilePullTableChange<MobilePullPaymentRecord>> changes = [];

        foreach (Payment payment in rows)
        {
            if (!MobilePullMigrationColumnMatchers.MatchesAny(payment, columns))
                continue;

            changes.Add(new MobilePullTableChange<MobilePullPaymentRecord>(
                SyncEntityOperation.Updated,
                Map(payment),
                null));
        }

        return changes;
    }

    private static List<MobilePullTableChange<MobilePullPaymentRecord>> BuildFullSyncChanges(
        IReadOnlyList<Payment> rows)
    {
        List<MobilePullTableChange<MobilePullPaymentRecord>> changes = new(rows.Count);

        foreach (Payment payment in rows)
        {
            if (payment.DeletedAt is not null)
            {
                changes.Add(new MobilePullTableChange<MobilePullPaymentRecord>(
                    SyncEntityOperation.Deleted,
                    null,
                    payment.Id));
                continue;
            }

            changes.Add(new MobilePullTableChange<MobilePullPaymentRecord>(
                SyncEntityOperation.Updated,
                Map(payment),
                null));
        }

        return changes;
    }

    private static MobilePullPaymentRecord Map(Payment payment) =>
        new()
        {
            Id = payment.Id,
            ProviderId = payment.ProviderId,
            PatientId = payment.PatientId,
            Type = payment.Type.NameEn,
            Method = payment.Method.NameEn,
            Currency = payment.Currency.Symbol,
            Amount = payment.Amount,
            Date = payment.Date,
            Description = payment.Description,
            IsActive = payment.IsActive
        };
}
