using CourseWaitlist;

var service = new CourseEnrollmentService(2, ["intro"]);

foreach (var learner in new[] { "learner-a", "learner-b", "learner-c" })
{
    var registration = service.SetLearnerPrerequisites(learner, ["intro"]);
    Console.WriteLine($"Register {learner}: {registration.Status}");
    if (registration.Status != LearnerUpdateStatus.Updated)
    {
        throw new InvalidOperationException($"Could not register {learner}: {registration.Status}.");
    }

    Console.WriteLine($"Enroll {learner}: {service.Enroll(learner)}");
}

var drop = service.Drop("learner-a");
Console.WriteLine($"Drop learner-a: {drop.Status}");
Console.WriteLine($"Promoted: {drop.PromotedLearnerId ?? "(none)"}");

var snapshot = service.GetSnapshot();
Console.WriteLine($"Enrolled ({snapshot.EnrolledLearnerIds.Count}/{snapshot.Capacity}): {Format(snapshot.EnrolledLearnerIds)}");
Console.WriteLine($"Waitlist: {Format(snapshot.WaitlistedLearnerIds)}");

static string Format(IReadOnlyList<string> learners) =>
    learners.Count == 0 ? "(empty)" : string.Join(", ", learners);
