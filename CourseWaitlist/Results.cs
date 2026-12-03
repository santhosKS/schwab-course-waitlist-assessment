namespace CourseWaitlist;

public enum EnrollmentStatus
{
    Enrolled,
    Waitlisted,
    AlreadyEnrolled,
    AlreadyWaitlisted,
    Ineligible,
    UnknownLearner,
    InvalidInput
}

public enum DropStatus
{
    Dropped,
    NotEnrolled,
    UnknownLearner,
    InvalidInput
}

public enum LearnerUpdateStatus
{
    Updated,
    WouldMakeEnrolledLearnerIneligible,
    InvalidInput
}

public sealed record DropResult(DropStatus Status, string? PromotedLearnerId);

public sealed record LearnerUpdateResult(
    LearnerUpdateStatus Status, IReadOnlyList<string> PromotedLearnerIds);

public sealed record CourseSnapshot(
    int Capacity, IReadOnlyList<string> EnrolledLearnerIds, IReadOnlyList<string> WaitlistedLearnerIds);
