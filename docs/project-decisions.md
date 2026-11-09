# Project decisions

## Survey definitions

- Separate stable surveys from numbered definitions; published versions are immutable through domain operations.
- Store Arabic and English translations separately from structural question data.
- Initial question types: Text, SingleChoice, MultipleChoice, Rating, and Nps.
- Keep question positions unique within a section. Single-choice options can branch to later questions; NPS/rating questions can branch by inclusive score ranges. Question defaults support normal order, a forward jump, or explicit survey completion. Multiple-choice option branching is deferred.
- NPS uses a fixed 0–10 range; rating defaults to 1–5 with configurable bounds.
- Every survey owns invitation settings, defaulting to Email, a 60-minute interval, UTC, and disabled execution.
- Invitation settings use EF Core `OwnsOne` in the survey row with no independent identity or audit lifecycle. Settings changes audit the owning survey.
- Email and WhatsApp can both be selected, meaning delivery on both channels independently.
- Store configuration now; implement passenger selection, scheduler execution, invitations, delivery tracking, and retries in later work.

See [survey definition architecture](architecture/survey-definitions.md) for validation, lifecycle, and persistence details.
