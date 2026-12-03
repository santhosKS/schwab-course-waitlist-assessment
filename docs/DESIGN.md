# Design

## Scope and model

`CourseEnrollmentService` represents one offering. It owns a fixed positive
capacity and a fixed set of prerequisite IDs. A dictionary maps learner IDs to
their current completed prerequisite sets; a set stores enrolled learner IDs;
and a list stores waitlisted learner IDs in arrival order. All storage is
private and in memory.

The class library exposes:

- `SetLearnerPrerequisites`: register a learner or replace their completed
  prerequisites, returning an update status and any promoted learner IDs.
- `Enroll`: return an `EnrollmentStatus` for enrollment, waitlisting,
  duplicates, ineligibility, unknown learner, or invalid input.
- `Drop`: return a `DropResult` with a status and, on promotion, the learner ID.
- `GetSnapshot`: return capacity and copied, read-only enrollment and waitlist
  lists. Enrolled IDs are sorted ordinally; waitlist IDs retain queue order.

## Rules and state transitions

- A learner is eligible if their completed set contains all required
  prerequisites. An empty requirement set makes every registered learner
  eligible. Prerequisite IDs have no external catalog.
- IDs must not be null, empty, or whitespace-only. IDs are trimmed, then
  compared ordinally and case-sensitively. Duplicate prerequisite IDs collapse
  into a set. A null prerequisite collection or one containing a blank ID is
  invalid. Construction rejects invalid requirements and nonpositive capacity
  with argument exceptions; operations return status values for invalid input.
- An unknown learner must be registered before enrollment or drop. An eligible
  learner transitions from neither list to enrolled if space is available, or
  to the end of the waitlist when full. Duplicate requests return the existing
  state; they do not create new entries.
- A successful drop removes an enrollment and attempts promotion. A drop for
  a known learner without an enrollment, including a waitlisted learner or a
  repeated drop, returns `NotEnrolled` without changing state. An unknown
  learner returns `UnknownLearner`.
- A promoted learner moves from waitlisted to enrolled. A learner may enroll
  again after dropping, subject to eligibility and capacity.
- A prerequisite update that would make an enrolled learner ineligible is
  rejected without changing their previous prerequisites. A valid update
  replaces the completed set. If seats are free, it also attempts promotion
  and reports all resulting promotions.

## FIFO and invariants

Promotion scans from the oldest waitlist entry, rechecking current
prerequisites. Ineligible entries are skipped for that scan but remain in
their original positions. The earliest currently eligible entry is promoted
and removed; scanning continues if more seats are available. If no one is
eligible, the seat stays open. When a later update makes a waitlisted learner
eligible, the same scan runs immediately if a seat is free, so a newer
enrollment cannot bypass an eligible waitlisted learner.

Enrollment never exceeds capacity; an ID occurs at most once in the waitlist
and cannot be both enrolled and waitlisted. Enrolled learners are eligible.
Invalid operations and rejected updates do not alter state.

## Concurrency and trade-offs

One private lock per service instance covers each complete state-changing
operation and snapshot creation. Validation and copying of incoming IDs
occur before taking the lock; no caller-owned collection is stored. The lock
makes capacity checks, duplicate checks, drops, prerequisite updates, and
promotion atomic relative to one another within this instance. Snapshots and
promotion lists contain copies so callers cannot mutate the service's state.

An ordered list keeps the promotion policy straightforward, with a linear
scan for duplicate waitlist requests and promotions. There is no repository,
database, or configurable policy engine. See [limitations](LIMITATIONS.md) for
the implications of in-memory, single-process state.
