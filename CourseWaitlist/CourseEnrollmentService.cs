namespace CourseWaitlist;

public sealed class CourseEnrollmentService
{
    private readonly object sync = new();
    private readonly int capacity;
    private readonly HashSet<string> requiredPrerequisites;
    private readonly Dictionary<string, HashSet<string>> learners = new(StringComparer.Ordinal);
    private readonly HashSet<string> enrolled = new(StringComparer.Ordinal);
    private readonly List<string> waitlist = new();

    public CourseEnrollmentService(int capacity, IEnumerable<string> requiredPrerequisites)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        ArgumentNullException.ThrowIfNull(requiredPrerequisites);

        if (!TryNormalizePrerequisites(requiredPrerequisites, out var prerequisites))
        {
            throw new ArgumentException("Prerequisite IDs cannot be null or blank.", nameof(requiredPrerequisites));
        }

        this.capacity = capacity;
        this.requiredPrerequisites = prerequisites;
    }

    /// <summary>
    /// Registers or updates a learner and promotes eligible waitlisted learners if seats are available.
    /// An update that would make an enrolled learner ineligible is rejected.
    /// </summary>
    public LearnerUpdateResult SetLearnerPrerequisites(
        string? learnerId, IEnumerable<string>? completedPrerequisites)
    {
        if (!TryNormalizeId(learnerId, out var id) ||
            !TryNormalizePrerequisites(completedPrerequisites, out var prerequisites))
        {
            return new LearnerUpdateResult(LearnerUpdateStatus.InvalidInput, Array.Empty<string>());
        }

        lock (sync)
        {
            if (enrolled.Contains(id) && !IsEligible(prerequisites))
            {
                return new LearnerUpdateResult(LearnerUpdateStatus.WouldMakeEnrolledLearnerIneligible, Array.Empty<string>());
            }

            learners[id] = prerequisites;
            return new LearnerUpdateResult(LearnerUpdateStatus.Updated, PromoteEligibleLearners());
        }
    }

    public EnrollmentStatus Enroll(string? learnerId)
    {
        if (!TryNormalizeId(learnerId, out var id))
        {
            return EnrollmentStatus.InvalidInput;
        }

        lock (sync)
        {
            if (!learners.TryGetValue(id, out var prerequisites))
            {
                return EnrollmentStatus.UnknownLearner;
            }

            if (enrolled.Contains(id))
            {
                return EnrollmentStatus.AlreadyEnrolled;
            }

            if (waitlist.Contains(id, StringComparer.Ordinal))
            {
                return EnrollmentStatus.AlreadyWaitlisted;
            }

            if (!IsEligible(prerequisites))
            {
                return EnrollmentStatus.Ineligible;
            }

            if (enrolled.Count < capacity)
            {
                enrolled.Add(id);
                return EnrollmentStatus.Enrolled;
            }

            waitlist.Add(id);
            return EnrollmentStatus.Waitlisted;
        }
    }

    public DropResult Drop(string? learnerId)
    {
        if (!TryNormalizeId(learnerId, out var id))
        {
            return new DropResult(DropStatus.InvalidInput, null);
        }

        lock (sync)
        {
            if (!learners.ContainsKey(id))
            {
                return new DropResult(DropStatus.UnknownLearner, null);
            }

            if (!enrolled.Remove(id))
            {
                return new DropResult(DropStatus.NotEnrolled, null);
            }

            var promotions = PromoteEligibleLearners();
            return new DropResult(DropStatus.Dropped, promotions.Count > 0 ? promotions[0] : null);
        }
    }

    public CourseSnapshot GetSnapshot()
    {
        lock (sync)
        {
            return new CourseSnapshot(
                capacity,
                Array.AsReadOnly(enrolled.OrderBy(id => id, StringComparer.Ordinal).ToArray()),
                Array.AsReadOnly(waitlist.ToArray()));
        }
    }

    private bool IsEligible(HashSet<string> completedPrerequisites) =>
        requiredPrerequisites.IsSubsetOf(completedPrerequisites);

    private IReadOnlyList<string> PromoteEligibleLearners()
    {
        var promoted = new List<string>();
        var index = 0;

        while (enrolled.Count < capacity && index < waitlist.Count)
        {
            var learnerId = waitlist[index];
            if (!IsEligible(learners[learnerId]))
            {
                index++;
                continue;
            }

            enrolled.Add(learnerId);
            waitlist.RemoveAt(index);
            promoted.Add(learnerId);
        }

        return Array.AsReadOnly(promoted.ToArray());
    }

    private static bool TryNormalizeId(string? value, out string normalized)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            normalized = string.Empty;
            return false;
        }

        normalized = value.Trim();
        return true;
    }

    private static bool TryNormalizePrerequisites(
        IEnumerable<string>? values, out HashSet<string> normalized)
    {
        normalized = new HashSet<string>(StringComparer.Ordinal);
        if (values is null)
        {
            return false;
        }

        foreach (var value in values)
        {
            if (!TryNormalizeId(value, out var id))
            {
                return false;
            }

            normalized.Add(id);
        }

        return true;
    }
}
