# AI prompt and use record

The following are excerpts from actual prompts in this work session, followed
by summaries of the AI's contribution and the disposition. They are excerpts,
not the complete prompts.

## Scaffold

**Prompt excerpts:** "Your first task: inspect and scaffold only" and "Do not implement enrollment, dropping, or waitlist business logic yet."

**Response and disposition:** The AI inspected the assessment and installed
SDKs, selected .NET 10, and created a class library, console project, xUnit
project, solution, and .NET ignore rules. The limited scaffold was accepted
for the subsequent design phase. It influenced the solution and project files,
`.gitignore`, and the initial README.

## Design

**Prompt excerpts:** "Now analyze and design the course enrollment and FIFO waitlist feature." and "Do not modify any files yet."

**Response and disposition:** The AI proposed a single in-memory service,
prerequisite sets, a FIFO list retaining ineligible entries, per-instance
locking, explicit outcomes, and copied snapshots. The user completed design
review and directed implementation of those policies. The design influenced
`CourseWaitlist/CourseEnrollmentService.cs`, `CourseWaitlist/Results.cs`, and
the eventual design documentation.

## Core service

**Prompt excerpts:** "Implement the core course enrollment and FIFO waitlist business logic now." and "Do not modify the CLI or write documentation yet."

**Response and disposition:** The AI implemented the service and result types
without changing the CLI or documentation during that phase. The user
subsequently directed a review and completion of the assessment; the existing
core implementation was retained after review.

## Completion

**Prompt excerpts:** "Inspect the actual source code first." and "Tests must assert both operation results and final application state."

**Response and disposition:** The AI reviewed the implementation against the
PDF, wrote the xUnit suite, replaced the CLI scaffold with a demonstration,
and wrote the submission documentation. The unused template coverage collector
was removed; no additional dependencies were added. These decisions influenced
the test project, CLI, README, and `docs/`.

## Verification and independent review

The AI ran `dotnet build` and manual sequential and concurrent smoke checks
after the core implementation. The concurrency smoke harness ran under
PowerShell's .NET 11 runtime and emitted compatibility warnings when loading
the .NET 10 library; the solution build itself had no warnings.

During completion the AI ran the release restore, build, test, and run commands
documented in the README. The final build reported zero warnings and errors;
the xUnit run passed all 25 tests; the CLI showed the waitlisted learner
promoted after a drop. The AI also reviewed the implementation and added a
test for the prerequisite-update/drop race.

These checks are executable evidence, not a claim that a human independently
reviewed the code or results. A reviewer can independently run the commands
in the README and inspect the tests and changes. No credentials or
unnecessary personal data are included in this record.
