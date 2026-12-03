# Limitations and follow-up risks

- All learners, prerequisites, enrollment, and waitlist state are in memory
  and are lost when the process exits.
- The private lock protects one service instance in one process. It does not
  coordinate separate instances or processes, nor provide durable transactions.
- The service models one offering; it does not provide a course catalog,
  persistence, an external prerequisite source, or a mechanism to remove a
  waitlist entry other than promotion.
- Prerequisite updates are supplied directly by callers; the prototype does
  not verify the source of those completions. A change that would make an
  enrolled learner ineligible is rejected rather than automatically dropping
  them.
- Waitlist scans and duplicate checks are linear in the number of entries.
- The assessment references `Course-Registration-Rubric-Score.md`, but that
  file was not present in the repository inspected for this work.
