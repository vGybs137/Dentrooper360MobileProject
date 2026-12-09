using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace Clinic.Api.Security;

public static class ClinicRateLimiter
{
    /// <summary>
    /// Credential attempts per client per minute. Keyed on the resolved client address.
    /// </summary>
    public const int DefaultAuthPermitLimit = 30;

    /// <summary>
    /// Authenticated sync calls per clinic (or paired device) per minute.
    /// A 50,000-patient first sync posts at most 125 batches, and the sync
    /// client treats 600 as the ceiling for that upload. Measured 2,000-row
    /// flushes finish in well under a second, so one first-sync minute stays
    /// inside this window together with pull, ack, and push.
    /// </summary>
    public const int DefaultSyncPermitLimit = 600;

    /// <summary>
    /// Unauthenticated sync calls per client per minute. These never reach the
    /// sync handlers; the cap stops a 401 flood from sharing a clinic's budget.
    /// </summary>
    public const int DefaultAnonymousSyncPermitLimit = 30;

    public static IServiceCollection AddClinicRateLimiter(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        int authPermit = Positive(configuration["RateLimiting:AuthPermitLimit"], DefaultAuthPermitLimit);
        int syncPermit = Positive(configuration["RateLimiting:SyncPermitLimit"], DefaultSyncPermitLimit);
        int anonymousSyncPermit = Positive(
            configuration["RateLimiting:SyncAnonymousPermitLimit"],
            DefaultAnonymousSyncPermitLimit);

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = WriteRejection;
            options.AddPolicy(ClientRateLimitKey.AuthPolicy, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    ClientRateLimitKey.ForClient(httpContext),
                    _ => Window(authPermit)));
            options.AddPolicy(ClientRateLimitKey.SyncPolicy, httpContext =>
            {
                string key = ClientRateLimitKey.ForSync(httpContext);
                int permit = key.StartsWith("clinic:", StringComparison.Ordinal)
                    ? syncPermit
                    : anonymousSyncPermit;
                return RateLimitPartition.GetFixedWindowLimiter(key, _ => Window(permit));
            });
        });

        return services;
    }

    private static FixedWindowRateLimiterOptions Window(int permitLimit) =>
        new()
        {
            PermitLimit = permitLimit,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        };

    private static ValueTask WriteRejection(OnRejectedContext context, CancellationToken _)
    {
        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out TimeSpan retryAfter))
        {
            int seconds = Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds));
            context.HttpContext.Response.Headers.RetryAfter =
                seconds.ToString(CultureInfo.InvariantCulture);
        }

        return ValueTask.CompletedTask;
    }

    private static int Positive(string? raw, int fallback) =>
        int.TryParse(raw, NumberStyles.None, CultureInfo.InvariantCulture, out int value) && value > 0
            ? value
            : fallback;
}
