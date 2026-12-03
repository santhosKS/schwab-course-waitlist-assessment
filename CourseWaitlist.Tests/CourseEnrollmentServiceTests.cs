namespace CourseWaitlist.Tests;

public class CourseEnrollmentServiceTests
{
    [Fact]
    public void EligibleLearnersEnrollUntilFullThenJoinWaitlist()
    {
        var service = CreateService(2, "A", "B", "C");

        Assert.Equal(EnrollmentStatus.Enrolled, service.Enroll("A"));
        Assert.Equal(EnrollmentStatus.Enrolled, service.Enroll("B"));
        Assert.Equal(EnrollmentStatus.Waitlisted, service.Enroll("C"));
        AssertState(service, 2, ["A", "B"], ["C"]);
    }

    [Fact]
    public void LearnerMustCompleteEveryPrerequisiteEvenWhenFull()
    {
        var service = new CourseEnrollmentService(1, ["P1", "P2"]);
        Assert.Equal(LearnerUpdateStatus.Updated, service.SetLearnerPrerequisites("A", ["P1", "P2"]).Status);
        Assert.Equal(LearnerUpdateStatus.Updated, service.SetLearnerPrerequisites("B", ["P1"]).Status);
        Assert.Equal(EnrollmentStatus.Ineligible, service.Enroll("B"));
        AssertState(service, 1, [], []);

        Assert.Equal(EnrollmentStatus.Enrolled, service.Enroll("A"));
        Assert.Equal(EnrollmentStatus.Ineligible, service.Enroll("B"));
        AssertState(service, 1, ["A"], []);
    }

    [Fact]
    public void EmptyPrerequisitesMakeRegisteredLearnersEligible()
    {
        var service = new CourseEnrollmentService(1, []);
        Assert.Equal(LearnerUpdateStatus.Updated, service.SetLearnerPrerequisites("A", []).Status);

        Assert.Equal(EnrollmentStatus.Enrolled, service.Enroll("A"));
        AssertState(service, 1, ["A"], []);
    }

    [Fact]
    public void DuplicateRequestsLeaveEnrollmentAndWaitlistUnchanged()
    {
        var service = CreateService(1, "A", "B");
        Assert.Equal(EnrollmentStatus.Enrolled, service.Enroll("A"));
        Assert.Equal(EnrollmentStatus.Waitlisted, service.Enroll("B"));

        Assert.Equal(EnrollmentStatus.AlreadyEnrolled, service.Enroll("A"));
        Assert.Equal(EnrollmentStatus.AlreadyWaitlisted, service.Enroll("B"));
        AssertState(service, 1, ["A"], ["B"]);
    }

    [Fact]
    public void DroppingAnEnrolledLearnerWithoutWaitlistOpensSeat()
    {
        var service = CreateService(1, "A");
        Assert.Equal(EnrollmentStatus.Enrolled, service.Enroll("A"));

        var result = service.Drop("A");

        Assert.Equal(DropStatus.Dropped, result.Status);
        Assert.Null(result.PromotedLearnerId);
        AssertState(service, 1, [], []);
    }

    [Fact]
    public void RepeatedDropAndDropOfWaitlistedLearnerDoNotChangeState()
    {
        var service = CreateService(1, "A", "B", "C");
        Assert.Equal(EnrollmentStatus.Enrolled, service.Enroll("A"));
        Assert.Equal(EnrollmentStatus.Waitlisted, service.Enroll("B"));
        Assert.Equal(EnrollmentStatus.Waitlisted, service.Enroll("C"));
        Assert.Equal(new DropResult(DropStatus.NotEnrolled, null), service.Drop("B"));

        Assert.Equal(new DropResult(DropStatus.Dropped, "B"), service.Drop("A"));
        Assert.Equal(new DropResult(DropStatus.NotEnrolled, null), service.Drop("A"));
        AssertState(service, 1, ["B"], ["C"]);
    }

    [Fact]
    public void DropsPromoteWaitlistedLearnersInFifoOrder()
    {
        var service = CreateService(1, "A", "B", "C");
        Assert.Equal(EnrollmentStatus.Enrolled, service.Enroll("A"));
        Assert.Equal(EnrollmentStatus.Waitlisted, service.Enroll("B"));
        Assert.Equal(EnrollmentStatus.Waitlisted, service.Enroll("C"));

        Assert.Equal(new DropResult(DropStatus.Dropped, "B"), service.Drop("A"));
        AssertState(service, 1, ["B"], ["C"]);
        Assert.Equal(new DropResult(DropStatus.Dropped, "C"), service.Drop("B"));
        AssertState(service, 1, ["C"], []);
        Assert.Equal(EnrollmentStatus.AlreadyEnrolled, service.Enroll("C"));
        AssertState(service, 1, ["C"], []);
    }

    [Fact]
    public void PromotionSkipsIneligibleLearnersWithoutChangingTheirOrder()
    {
        var service = CreateService(1, "A", "B", "C", "D");
        Assert.Equal(EnrollmentStatus.Enrolled, service.Enroll("A"));
        Assert.Equal(EnrollmentStatus.Waitlisted, service.Enroll("B"));
        Assert.Equal(EnrollmentStatus.Waitlisted, service.Enroll("C"));
        Assert.Equal(EnrollmentStatus.Waitlisted, service.Enroll("D"));
        Assert.Equal(LearnerUpdateStatus.Updated, service.SetLearnerPrerequisites("B", []).Status);
        Assert.Equal(LearnerUpdateStatus.Updated, service.SetLearnerPrerequisites("C", []).Status);

        Assert.Equal(new DropResult(DropStatus.Dropped, "D"), service.Drop("A"));
        AssertState(service, 1, ["D"], ["B", "C"]);
        Assert.Equal(EnrollmentStatus.AlreadyWaitlisted, service.Enroll("B"));
        Assert.Equal(LearnerUpdateStatus.Updated, service.SetLearnerPrerequisites("C", ["P"]).Status);
        Assert.Equal(LearnerUpdateStatus.Updated, service.SetLearnerPrerequisites("B", ["P"]).Status);
        AssertState(service, 1, ["D"], ["B", "C"]);
        Assert.Equal(new DropResult(DropStatus.Dropped, "B"), service.Drop("D"));
        AssertState(service, 1, ["B"], ["C"]);
    }

    [Fact]
    public void AllIneligibleWaitlistedLearnersRemainWhenSeatOpens()
    {
        var service = CreateService(1, "A", "B", "C");
        Assert.Equal(EnrollmentStatus.Enrolled, service.Enroll("A"));
        Assert.Equal(EnrollmentStatus.Waitlisted, service.Enroll("B"));
        Assert.Equal(EnrollmentStatus.Waitlisted, service.Enroll("C"));
        Assert.Equal(LearnerUpdateStatus.Updated, service.SetLearnerPrerequisites("B", []).Status);
        Assert.Equal(LearnerUpdateStatus.Updated, service.SetLearnerPrerequisites("C", []).Status);

        Assert.Equal(new DropResult(DropStatus.Dropped, null), service.Drop("A"));
        AssertState(service, 1, [], ["B", "C"]);

        var update = service.SetLearnerPrerequisites("C", ["P"]);
        Assert.Equal(LearnerUpdateStatus.Updated, update.Status);
        Assert.Equal(["C"], update.PromotedLearnerIds);
        AssertState(service, 1, ["C"], ["B"]);
    }

    [Fact]
    public void MakingFirstWaitlistedLearnerEligiblePromotesThemWhenSeatIsFree()
    {
        var service = CreateService(1, "A", "B");
        Assert.Equal(EnrollmentStatus.Enrolled, service.Enroll("A"));
        Assert.Equal(EnrollmentStatus.Waitlisted, service.Enroll("B"));
        Assert.Equal(LearnerUpdateStatus.Updated, service.SetLearnerPrerequisites("B", []).Status);
        Assert.Equal(new DropResult(DropStatus.Dropped, null), service.Drop("A"));

        var result = service.SetLearnerPrerequisites("B", ["P"]);

        Assert.Equal(LearnerUpdateStatus.Updated, result.Status);
        Assert.Equal(["B"], result.PromotedLearnerIds);
        AssertState(service, 1, ["B"], []);
    }

    [Fact]
    public void UpdateCannotMakeEnrolledLearnerIneligibleAndLeavesOriginalPrerequisitesIntact()
    {
        var service = CreateService(1, "A", "B");
        Assert.Equal(EnrollmentStatus.Enrolled, service.Enroll("A"));
        Assert.Equal(EnrollmentStatus.Waitlisted, service.Enroll("B"));

        var result = service.SetLearnerPrerequisites("A", []);
        Assert.Equal(LearnerUpdateStatus.WouldMakeEnrolledLearnerIneligible, result.Status);
        Assert.Empty(result.PromotedLearnerIds);
        AssertState(service, 1, ["A"], ["B"]);
        Assert.Equal(new DropResult(DropStatus.Dropped, "B"), service.Drop("A"));
        Assert.Equal(EnrollmentStatus.Waitlisted, service.Enroll("A"));
        AssertState(service, 1, ["B"], ["A"]);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void InvalidLearnerIdsDoNotChangeState(string? learnerId)
    {
        var service = CreateService(1, "A", "B");
        Assert.Equal(EnrollmentStatus.Enrolled, service.Enroll("A"));
        Assert.Equal(EnrollmentStatus.Waitlisted, service.Enroll("B"));

        Assert.Equal(EnrollmentStatus.InvalidInput, service.Enroll(learnerId));
        Assert.Equal(new DropResult(DropStatus.InvalidInput, null), service.Drop(learnerId));
        var update = service.SetLearnerPrerequisites(learnerId, ["P"]);
        Assert.Equal(LearnerUpdateStatus.InvalidInput, update.Status);
        Assert.Empty(update.PromotedLearnerIds);
        AssertState(service, 1, ["A"], ["B"]);
    }

    [Fact]
    public void UnknownLearnerOperationsDoNotChangeState()
    {
        var service = CreateService(1, "A", "B");
        Assert.Equal(EnrollmentStatus.Enrolled, service.Enroll("A"));
        Assert.Equal(EnrollmentStatus.Waitlisted, service.Enroll("B"));

        Assert.Equal(EnrollmentStatus.UnknownLearner, service.Enroll("unknown"));
        Assert.Equal(new DropResult(DropStatus.UnknownLearner, null), service.Drop("unknown"));
        AssertState(service, 1, ["A"], ["B"]);
    }

    [Fact]
    public void InvalidPrerequisiteUpdatesDoNotRegisterOrPartiallyUpdateLearners()
    {
        var service = CreateService(1, "A");
        Assert.Equal(LearnerUpdateStatus.InvalidInput, service.SetLearnerPrerequisites("A", null).Status);
        Assert.Equal(LearnerUpdateStatus.InvalidInput, service.SetLearnerPrerequisites("A", ["P", " "]).Status);
        Assert.Equal(LearnerUpdateStatus.InvalidInput, service.SetLearnerPrerequisites("new", [null!]).Status);
        Assert.Equal(EnrollmentStatus.UnknownLearner, service.Enroll("new"));

        Assert.Equal(EnrollmentStatus.Enrolled, service.Enroll("A"));
        AssertState(service, 1, ["A"], []);
    }

    [Fact]
    public void IdentifiersAreTrimmedAndComparedOrdinallyCaseSensitively()
    {
        var service = new CourseEnrollmentService(1, [" P "]);
        Assert.Equal(LearnerUpdateStatus.Updated, service.SetLearnerPrerequisites(" A ", [" P ", "P"]).Status);
        Assert.Equal(LearnerUpdateStatus.Updated, service.SetLearnerPrerequisites("a", ["p"]).Status);

        Assert.Equal(EnrollmentStatus.Enrolled, service.Enroll(" A "));
        Assert.Equal(EnrollmentStatus.Ineligible, service.Enroll("a"));
        Assert.Equal(EnrollmentStatus.UnknownLearner, service.Enroll("unknown"));
        AssertState(service, 1, ["A"], []);
    }

    [Fact]
    public void PrerequisiteInputAndSnapshotsCannotMutateServiceState()
    {
        var required = new List<string> { "P" };
        var completed = new List<string> { "P" };
        var service = new CourseEnrollmentService(1, required);
        Assert.Equal(LearnerUpdateStatus.Updated, service.SetLearnerPrerequisites("A", completed).Status);
        required.Clear();
        completed.Clear();

        Assert.Equal(LearnerUpdateStatus.Updated, service.SetLearnerPrerequisites("B", []).Status);
        Assert.Equal(EnrollmentStatus.Ineligible, service.Enroll("B"));
        Assert.Equal(EnrollmentStatus.Enrolled, service.Enroll("A"));
        var snapshot = service.GetSnapshot();
        Assert.Throws<NotSupportedException>(() => ((IList<string>)snapshot.EnrolledLearnerIds).Add("B"));
        Assert.Throws<NotSupportedException>(() => ((IList<string>)snapshot.WaitlistedLearnerIds).Add("B"));

        Assert.Equal(new DropResult(DropStatus.Dropped, null), service.Drop("A"));
        Assert.Equal(["A"], snapshot.EnrolledLearnerIds);
        Assert.Empty(snapshot.WaitlistedLearnerIds);
        AssertState(service, 1, [], []);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void ConstructorRejectsNonPositiveCapacity(int capacity)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CourseEnrollmentService(capacity, []));
    }

    [Fact]
    public void ConstructorRejectsInvalidPrerequisites()
    {
        Assert.Throws<ArgumentNullException>(() => new CourseEnrollmentService(1, null!));
        Assert.Throws<ArgumentException>(() => new CourseEnrollmentService(1, ["P", " "]));
        Assert.Throws<ArgumentException>(() => new CourseEnrollmentService(1, [null!]));
    }

    [Fact]
    public void ConcurrentEnrollmentsRespectCapacityAndPreventDuplicates()
    {
        const int learnerCount = 80;
        const int capacity = 5;
        var service = CreateService(capacity, Enumerable.Range(0, learnerCount).Select(i => $"L{i}").ToArray());
        var results = new EnrollmentStatus[learnerCount * 2];

        Parallel.For(0, results.Length, i => results[i] = service.Enroll($"L{i % learnerCount}"));

        var snapshot = service.GetSnapshot();
        Assert.Equal(capacity, results.Count(result => result == EnrollmentStatus.Enrolled));
        Assert.Equal(learnerCount - capacity, results.Count(result => result == EnrollmentStatus.Waitlisted));
        Assert.Equal(learnerCount, results.Count(result => result is EnrollmentStatus.AlreadyEnrolled or EnrollmentStatus.AlreadyWaitlisted));
        Assert.Equal(capacity, snapshot.EnrolledLearnerIds.Count);
        Assert.Equal(learnerCount - capacity, snapshot.WaitlistedLearnerIds.Count);
        Assert.Equal(learnerCount, snapshot.EnrolledLearnerIds.Concat(snapshot.WaitlistedLearnerIds).Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void ConcurrentDropsPromoteOnlyOnceAndPreserveFifo()
    {
        var service = CreateService(1, "A", "B", "C");
        Assert.Equal(EnrollmentStatus.Enrolled, service.Enroll("A"));
        Assert.Equal(EnrollmentStatus.Waitlisted, service.Enroll("B"));
        Assert.Equal(EnrollmentStatus.Waitlisted, service.Enroll("C"));
        var results = new DropResult[40];

        Parallel.For(0, results.Length, i => results[i] = service.Drop("A"));

        Assert.Single(results, result => result == new DropResult(DropStatus.Dropped, "B"));
        Assert.Equal(39, results.Count(result => result == new DropResult(DropStatus.NotEnrolled, null)));
        AssertState(service, 1, ["B"], ["C"]);
    }

    [Fact]
    public void ConcurrentDropsOfDifferentLearnersPromoteTwoDistinctLearners()
    {
        var service = CreateService(2, "A", "B", "C", "D", "E");
        Assert.Equal(EnrollmentStatus.Enrolled, service.Enroll("A"));
        Assert.Equal(EnrollmentStatus.Enrolled, service.Enroll("B"));
        Assert.Equal(EnrollmentStatus.Waitlisted, service.Enroll("C"));
        Assert.Equal(EnrollmentStatus.Waitlisted, service.Enroll("D"));
        Assert.Equal(EnrollmentStatus.Waitlisted, service.Enroll("E"));
        var results = new DropResult[2];

        Parallel.Invoke(() => results[0] = service.Drop("A"), () => results[1] = service.Drop("B"));

        Assert.All(results, result => Assert.Equal(DropStatus.Dropped, result.Status));
        Assert.Equal(["C", "D"], results.Select(result => result.PromotedLearnerId).Order(StringComparer.Ordinal));
        AssertState(service, 2, ["C", "D"], ["E"]);
    }

    [Fact]
    public void ConcurrentDropAndPrerequisiteUpdateCannotPromoteAnIneligibleLearner()
    {
        var service = CreateService(1, "A", "B");
        Assert.Equal(EnrollmentStatus.Enrolled, service.Enroll("A"));
        Assert.Equal(EnrollmentStatus.Waitlisted, service.Enroll("B"));
        DropResult? drop = null;
        LearnerUpdateResult? update = null;

        Parallel.Invoke(
            () => drop = service.Drop("A"),
            () => update = service.SetLearnerPrerequisites("B", []));

        Assert.NotNull(drop);
        Assert.NotNull(update);
        Assert.Empty(update.PromotedLearnerIds);
        if (update.Status == LearnerUpdateStatus.Updated)
        {
            Assert.Equal(new DropResult(DropStatus.Dropped, null), drop);
            AssertState(service, 1, [], ["B"]);
        }
        else
        {
            Assert.Equal(LearnerUpdateStatus.WouldMakeEnrolledLearnerIneligible, update.Status);
            Assert.Equal(new DropResult(DropStatus.Dropped, "B"), drop);
            AssertState(service, 1, ["B"], []);
        }
    }

    private static CourseEnrollmentService CreateService(int capacity, params string[] learners)
    {
        var service = new CourseEnrollmentService(capacity, ["P"]);
        foreach (var learner in learners)
        {
            Assert.Equal(LearnerUpdateStatus.Updated, service.SetLearnerPrerequisites(learner, ["P"]).Status);
        }

        return service;
    }

    private static void AssertState(
        CourseEnrollmentService service, int capacity, string[] enrolled, string[] waitlisted)
    {
        var snapshot = service.GetSnapshot();
        Assert.Equal(capacity, snapshot.Capacity);
        Assert.Equal(enrolled, snapshot.EnrolledLearnerIds);
        Assert.Equal(waitlisted, snapshot.WaitlistedLearnerIds);
    }
}
