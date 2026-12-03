# Course enrollment and waitlist assessment

A small, in-memory C# implementation of enrollment, dropping, and FIFO
waitlist promotion for one course offering, built for the AI-assisted
engineering assessment.

## Prerequisites

- .NET 10 SDK
- Access to NuGet packages for the initial restore

## Project structure

- `CourseWaitlist/`: enrollment service, outcomes, and snapshots.
- `CourseWaitlist.Cli/`: console demonstration referencing the library.
- `CourseWaitlist.Tests/`: xUnit tests referencing the library.
- `docs/`: design, AI-use record, and limitations.
- `CourseWaitlist.sln`: solution containing the three projects.

## Build, test, and run

From the repository root:

```shell
dotnet restore
dotnet build --configuration Release
dotnet test --configuration Release
dotnet run --project CourseWaitlist.Cli --configuration Release
```

### Example CLI output

```text
Register learner-a: Updated
Enroll learner-a: Enrolled
Register learner-b: Updated
Enroll learner-b: Enrolled
Register learner-c: Updated
Enroll learner-c: Waitlisted
Drop learner-a: Dropped
Promoted: learner-c
Enrolled (2/2): learner-b, learner-c
Waitlist: (empty)
```

See [the design](docs/DESIGN.md), [AI-use record](docs/AI-USAGE.md), and
[limitations](docs/LIMITATIONS.md) for policies and trade-offs.
