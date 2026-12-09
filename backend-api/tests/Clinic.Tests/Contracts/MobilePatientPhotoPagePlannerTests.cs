using Clinic.Sync.Mobile.Photos;
using Xunit;

namespace Clinic.Tests.Contracts;

public sealed class MobilePatientPhotoPagePlannerTests
{
    [Fact]
    public void Plan_StopsAfterThePhotoCap()
    {
        MobilePatientPhotoCandidate[] candidates = Enumerable.Range(0, 12)
            .Select(index => Candidate(index, rawLength: 3))
            .ToArray();

        MobilePatientPhotoPagePlan plan = MobilePatientPhotoPagePlanner.Plan(candidates);

        Assert.Equal(MobilePatientPhotoPagePlanner.MaxPhotos, plan.Included.Count);
        Assert.True(plan.StoppedEarly);
        Assert.Equal(candidates[9].PatientId, plan.Cursor?.PatientId);
    }

    [Fact]
    public void Plan_SkipsAnOversizedImageAndKeepsTheNextOne()
    {
        int oversized = MobilePatientPhotoPagePlanner.MaxEncodedCharacters + 4;
        int rawOversized = oversized / 4 * 3;
        MobilePatientPhotoCandidate huge = Candidate(1, rawOversized);
        MobilePatientPhotoCandidate small = Candidate(2, rawLength: 3);

        MobilePatientPhotoPagePlan plan = MobilePatientPhotoPagePlanner.Plan([huge, small]);

        Assert.Equal([small.PatientId], plan.Included.Select(candidate => candidate.PatientId));
        Assert.False(plan.StoppedEarly);
        Assert.Equal(small.PatientId, plan.Cursor?.PatientId);
        Assert.True(MobilePatientPhotoPagePlanner.EncodedLength(rawOversized) > MobilePatientPhotoPagePlanner.MaxEncodedCharacters);
    }

    [Fact]
    public void Plan_LeavesAPhotoThatWouldOverflowTheBudget()
    {
        int half = MobilePatientPhotoPagePlanner.MaxEncodedCharacters / 2;
        int rawHalf = half / 4 * 3;
        MobilePatientPhotoCandidate first = Candidate(1, rawHalf);
        MobilePatientPhotoCandidate second = Candidate(2, rawHalf + 3);

        MobilePatientPhotoPagePlan plan = MobilePatientPhotoPagePlanner.Plan([first, second]);

        Assert.Equal([first.PatientId], plan.Included.Select(candidate => candidate.PatientId));
        Assert.True(plan.StoppedEarly);
        Assert.Equal(first.PatientId, plan.Cursor?.PatientId);
    }

    private static MobilePatientPhotoCandidate Candidate(int index, int rawLength) =>
        new(
            Guid.Parse($"00000000-0000-0000-0000-{index:000000000000}"),
            DateTimeOffset.Parse("2026-01-02T00:00:00Z"),
            rawLength);
}
