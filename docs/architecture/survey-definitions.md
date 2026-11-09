# Survey definitions and invitation settings

## Definition structure

`Survey` owns numbered `SurveyVersion` definitions and one `SurveyInvitationSettings` object. Settings use EF Core `OwnsOne` and share the survey's row, identity, and auditing; they are loaded automatically with the survey. Each version contains ordered sections, each section contains ordered questions, and choice questions contain ordered options. Use a single section when grouping is unnecessary.

Version, section, question, and option translations are separate entities keyed uniquely by parent and language. The initial supported languages are `ar` and `en`; a version can publish with one or both. Every selected language must have complete section, question, and option content before publication. Section titles and question text are required; introductions, descriptions, help text, and completion messages are optional.

Survey codes are unique across surveys, version numbers within surveys, positions within their parent, and option codes within questions. Question codes must be unique across the version at publication. Codes are trimmed and normalized to uppercase; language codes are normalized to lowercase.

## Lifecycle

Surveys start in Draft. A version starts in Draft and can publish once its definition passes validation. Published definitions reject changes through the domain methods. Editing requires another numbered draft; copying a published version is not yet implemented. A survey can become Active after a version is published. Archiving prevents further definition changes and disables automatic invitations.

The application layer must load the complete aggregate before using methods that validate or mutate its definition, including all translations, sections, questions, options, score routes, versions, and invitation settings. EF does not use lazy loading. Private setters and read-only collection views prevent ordinary callers from bypassing domain methods; direct SQL and EF bulk operations are not an editing API.

## Answer-based navigation

Section and question positions stay unique within their parent. Together they define the default order, by section position first and then question position. Routes override that order without changing positions.

- Question defaults: `SetDefaultNextQuestion` jumps using `DefaultNextQuestionId`; `EndSurveyByDefault` ends; `UseDefaultOrder` restores ordinary sequencing.
- Single-choice option overrides: `SetNextQuestion` sets `NextQuestionId`; `EndSurvey` ends; `UseQuestionDefault` clears the override. Matching uses stable option IDs, not translated labels. Multiple-choice option routing is not supported.
- NPS/rating routing: `AddScoreRoute` and `AddScoreEndRoute` create inclusive score ranges; `RemoveScoreRoute` removes a draft rule. Ranges must fit the question bounds and must not overlap. Unmatched or absent answers use the question default.

Every target must be in the same version and strictly later in the default order. This prevents self-links, backward jumps, and loops. Validate routes during configuration and again before publication. Published navigation is immutable through domain methods.

For service-specific follow-ups, each option targets its own translated question. Both follow-ups should explicitly jump to the shared rejoin question; otherwise normal order would show another service's follow-up. Configure the source question's default to the rejoin question as well if missing/optional answers should skip the branches. An explicit end differs from an unset jump: unset means default navigation, not end.

`SurveyVersion.GetNextQuestion` resolves a selected option or score, then the question default. It returns null for an explicit end or the final ordered question. Invalid IDs and out-of-range scores are rejected. A missing answer uses the default; this helper does not validate required answers or complete submissions. Later, the API must validate the submitted path and required answers, and the renderer must follow the same routing rules.

Foreign keys enforce destination existence; check constraints enforce action/destination consistency. Same-version ordering, source question type, and range overlap are domain/publication rules rather than cross-table database checks.

## Invitation configuration

Channels are independent flags: Email = 1, WhatsApp = 2, both = 3. No channels and unsupported flags are rejected. Email is the default. Selecting both means eventual delivery through both, rather than fallback delivery.

Scheduling currently stores a positive interval in minutes and an IANA time zone; defaults are 60 minutes and UTC. The interval represents elapsed time between runs, not a cron expression or a guaranteed wall-clock hour boundary. No scheduler executes these settings yet. Sending is disabled by default, and enabling requires an Active survey.

The later invitation workflow must track processed arrival windows, recover missed windows, prevent duplicate invitations, and record delivery and retry state separately for each channel. Invalid or absent contact details should skip that channel with a recorded reason. No passenger identifiers, delivery credentials, arrival cursor, or job execution history are stored in these definition entities.

## Persistence

The ten independently mapped entities, including score routes, use UUIDv7 IDs and creation/update audit fields. Owned invitation settings have no separate ID, DbSet, or audit fields; the survey's audit fields update on both synchronous and asynchronous settings saves. Unique indexes and check constraints enforce parent positions, translation languages, numeric ranges, version numbers, valid channel selections, and navigation destinations. Deleting a survey with versions is restricted; deletion of a definition's dependent content cascades within its hierarchy. Retention and deletion rules for responses will be introduced with response entities.

`InitialBaseline` remains empty. `AddSurveyDefinitions` adds the first business tables. `OwnSurveyInvitationSettings` copies the settings values into `Surveys` before removing the separate settings table. Downgrading preserves the configuration values but reconstructs the removed independent identity and audit fields from the survey. `AddQuestionNavigation` adds question/option destinations and score-route storage; existing questions continue in normal order. Migrations are not applied automatically at API startup.
