# First-sync SQL Server benchmark

Measured: 2026-11-22 16:46 +02:00
Machine: DESKTOP-JDVM2H3
SQL: Microsoft SQL Server 2025 (RTM) - 17.0.1000.7 (X64)

Incremental push flushes at 250. First sync bulk-flushes at 2,000, the size selected by this measurement.

Gates: p95 under 15 seconds, median working-set delta under 100 MB, then the smallest flush size whose median rows/second is at least 80% of the best size that already passed those gates.

## Appointment flush size

2000 appointments per run, 3 measured runs, one transaction. Each row uses a 250-character subject, a 150-character description, and distinct patient, provider, type, and location keys.

- flush 250: 1321 rows/s, median 1.51s, p95 1.61s, working set median 4.2 MB (max 9.6 MB), allocated 12.4 MB, log 12.73 MB, lock escalations 0, tempdb 64 KB, SQL CPU 1142 ms
- flush 1000: 3724 rows/s, median 0.54s, p95 0.62s, working set median 3.9 MB (max 6.8 MB), allocated 11.9 MB, log 7.93 MB, lock escalations 0, tempdb 0 KB, SQL CPU 453 ms
- flush 2000: 5801 rows/s, median 0.34s, p95 0.35s, working set median 0.3 MB (max 5.9 MB), allocated 11.8 MB, log 7.78 MB, lock escalations 0, tempdb 0 KB, SQL CPU 249 ms

Selected flush size: 2000.
- flush 250 reaches 23% of the best rate that passed the gates.
- flush 1000 reaches 64% of the best rate that passed the gates.
- flush 2000 reaches 100% of the best rate that passed the gates.

Tempdb is residual after each flush drops its staging table, not the peak during SqlBulkCopy. Lock escalations are the server-wide counter delta for the request.
Allocated memory stayed near 12 MB at every flush size, so the DataTable copy is not the limiter at 2,000 rows.

## Request shape

1000 persons then 1000 patients (2000 rows). One-table uses two transactions. Packed applies persons and then patients in one transaction.

- one-table, flush 250: 1655 rows/s, median 1.21s, p95 1.24s, working set median 0.8 MB (max 1.7 MB), allocated 10.0 MB, log 6.73 MB, lock escalations 0, tempdb 64 KB, SQL CPU 970 ms
- packed, flush 250: 1715 rows/s, median 1.17s, p95 1.18s, working set median 0.0 MB (max 0.3 MB), allocated 9.9 MB, log 5.83 MB, lock escalations 0, tempdb 64 KB, SQL CPU 1000 ms
- one-table, flush 1000: 3765 rows/s, median 0.53s, p95 0.61s, working set median 0.0 MB (max 0.1 MB), allocated 9.7 MB, log 6.43 MB, lock escalations 0, tempdb 0 KB, SQL CPU 469 ms
- packed, flush 1000: 3660 rows/s, median 0.55s, p95 0.64s, working set median 0.0 MB (max 0.1 MB), allocated 9.7 MB, log 6.32 MB, lock escalations 0, tempdb 0 KB, SQL CPU 469 ms
- one-table, flush 2000: 3315 rows/s, median 0.60s, p95 0.61s, working set median 0.0 MB (max 0.0 MB), allocated 9.7 MB, log 6.47 MB, lock escalations 0, tempdb 0 KB, SQL CPU 484 ms
- packed, flush 2000: 3649 rows/s, median 0.55s, p95 0.57s, working set median 0.0 MB (max 0.1 MB), allocated 9.7 MB, log 6.26 MB, lock escalations 0, tempdb 0 KB, SQL CPU 484 ms

Packed versus one-table at flush 2000: 10.1% (3649 vs 3315 rows/s). This is in-process SQL only. HTTP, authentication, and JSON costs are not included. Packing is preferred only when that gain is at least 5%.
Selected request shape: packed, compared at flush 2000.

