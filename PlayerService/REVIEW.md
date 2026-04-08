# PlayerService Review

> **Status:** Issues #1–#5 have been addressed. See "Resolved" notes inline.

## Bugs

### 1. `WasActiveOn` semantics inconsistent with CLAUDE.md  ✅ Resolved
`Player.cs:381`. CLAUDE.md says the query should return *both* a `bool` and the matching period's status. The domain method returns only `bool` and silently swallows the case "we have a recorded period for that date but the player was Inactive/Retired". A caller can't distinguish "no period covers this date" from "covered, but not active." Either change the return type or expose `GetStatusOn(date)`.

**Resolved:** Added `Player.GetStatusOn(date)` returning `PlayerStatus?` (null when no period covers the date). `WasActiveOn` is now a thin wrapper. Test added for the inactive-period case.

### 2. `OutboxPoller.FetchPendingAsync` has no row-level locking  ✅ Resolved
`OutboxPoller.cs:17`. With more than one PlayerService replica (or a poller restart racing an in-flight cycle), two pollers will fetch the same `processed_at IS NULL` rows and double-publish to Kafka. The CLAUDE.md note "at-least-once, dedupe on EventId" papers over this, but it's worth either: (a) `SELECT … FOR UPDATE SKIP LOCKED` inside a transaction that also stamps `processed_at`, or (b) documenting that this service must run as a singleton. Today nothing enforces either.

### 3. `OutboxMessageDispatcher.DeadLetterAsync` can throw and lose the row
`OutboxMessageDispatcher.cs:47`. If the DLQ publish itself fails (broker down, serialization error), the exception bubbles up to the poller, which treats it as a transient failure and retries forever — but the underlying issue is "no route registered," which is permanent. The poison row blocks all subsequent rows behind it (you preserve `OrderBy(OccurredAt)` in the poller). Wrap the DLQ publish in try/catch and decide explicitly: log + return success (drop), or log + return error (retry).

### 4. Domain exceptions for conflicts get mapped to `INVALID_ARGUMENT` instead of `ALREADY_EXISTS`
`Player.cs:284`, `ExceptionMappingInterceptor.cs:23`. `AssignExternalId` throws `DomainException` when the player already has a different value for that source, and `PromoteAliasToPrimary` throws when the alias id doesn't exist. The handlers don't catch these; the interceptor turns *every* `DomainException` into `INVALID_ARGUMENT`. Per the architecture doc, conflict/not-found should flow through `ErrorOr` and map to `ALREADY_EXISTS` / `NOT_FOUND`. Either:
- Have the aggregate methods return a result-style object, or
- Catch `DomainException` in the handler and translate to typed `Error.Conflict` / `Error.NotFound`.

### 5. `RegisterPlayer` can throw `DomainException` for input-shape errors
`Player.cs:85-96`. `dateOfBirth >= today`, `debut < dob`, `height` range, `statusEffectiveFrom < dob` — these are *user-input validation* errors, but they're enforced inside the aggregate factory and surface as exceptions. The corresponding `RegisterPlayerRequestValidator` should be enforcing them up front; if it does, the aggregate check is defense-in-depth and never fires; if it doesn't, you're using exceptions as control flow for expected failures, which the architecture doc explicitly forbids. Worth verifying the validator covers all four.

## Design smells

### 6. `ResolvePlayerByNameQueryHandler` depends on the concrete `PlayerDbContext`
`ResolvePlayerByNameQueryHandler.cs:15`. Every other query handler depends on the read-only `IPlayerDbQueryContext` abstraction; this one bypasses it because `FromSqlInterpolated` isn't on the interface. That makes the handler harder to unit-test and breaks the "query handlers can't pollute change tracker" guarantee for this one handler. Consider adding a narrow `IPlayerAliasFuzzyQuery` abstraction so the raw SQL stays in Infrastructure and the handler stays testable.

### 7. Score computed twice and inconsistently
`ResolvePlayerByNameQueryHandler.cs:33,58`. PostgreSQL ranks rows with `similarity()`, but the wire-level score is recomputed in C# with a Jaccard-on-trigrams that doesn't match `pg_trgm`'s algorithm (which is also Jaccard-on-trigrams but with different padding/normalization). Clients sorting by `score` may see results that *don't* monotonically decrease in the response order. Either project `similarity()` from SQL (`SELECT …, similarity(normalized_value, {n}) AS score`) or document that the score is approximate.

### 8. DOB hint is post-filter after `LIMIT`
`ResolvePlayerByNameQueryHandler.cs:50`. CLAUDE.md acknowledges this. Worth flagging it as a real correctness issue, not just a perf one: a common name like "Chris Smith" can easily fill the top 10 with the wrong DOB and return *zero* candidates after filtering, while the right player sits at rank 11. Move the hint into the SQL `WHERE`.

### 9. `CurrentPeriod` defensive throw is dead code
`Player.cs:197`. Uses `SingleOrDefault` then throws — but the constructor's invariant check already guarantees exactly one open period. Either trust the invariant (`Single`) or remove the redundant check. Minor.

### 10. `PlayerRegistered` event omits the initial status period
`Player.cs:126`. Downstream consumers projecting status history off events can't reconstruct the initial Active period from `PlayerRegistered` alone (the event payload doesn't include `statusEffectiveFrom`). Either include the initial period in `PlayerRegistered` or also raise an initial status event.

### 11. `RegisterPlayer` uses `DateTime.UtcNow` directly
`Player.cs:83`. Reference data is global so UTC is defensible, but this also makes the domain layer non-deterministic and impossible to test without freezing time. Consider injecting `TimeProvider` (.NET 8+) — keeps the domain pure and the tests hermetic.

### 12. `RegisterPlayer` doesn't validate `statusEffectiveFrom <= today`
`Player.cs:94`. A caller can register a player with a future status start. Probably wrong for "Active."

### 13. Persistence model naming deviates from repo convention
This service uses `*PersistenceModel` while the root `CLAUDE.md` documents `*Info`. The local CLAUDE.md notes the deviation. Not a bug, but two services in the same repo using different naming is friction. Pick one for the repo.

### 14. `IRepository<TAggregate, TId>` two type parameters vs root convention
The root CLAUDE.md describes `IRepository<TAggregate>`. Same drift, worth aligning.

## Feature gaps

### 15. No first EF migration including the `gin_trgm_ops` index
Known and tracked in CLAUDE.md "Open Questions," but: `ResolvePlayerByName` will silently degrade to a sequential scan (or fail if `pg_trgm` isn't installed) until that migration lands. **Blocker for first deploy.**

### 16. No bulk register / batch ingest command
Known, deferred. Worth flagging for backfill — single-command-per-player against an outbox-with-poll loop is going to be slow at the volumes implied by reference data.

### 17. No "merge two players" command
Identity resolution at ingest will inevitably create duplicates (two `RegisterPlayer` calls before anyone realized they were the same person). There's no domain operation to merge them, transfer external ids/aliases, and emit a `PlayerMerged` event for downstream consumers to repoint. This will become painful.

### 18. `AddPlayerAlias` accepts a free-form `source` string
`Player.cs:305`. Compare with `PlayerExternalId.Source`, which is an enum. The docstring in CLAUDE.md says alias source is "informational, not part of identity," but the inconsistency means alias sources can't be filtered/queried in a typed way and will accumulate typos.

### 19. No state-machine guardrails on `ChangePlayerStatus`
`Player.cs:353`. Once `Deceased`, you can transition back to `Active`. The state machine isn't enforced. Probably wrong.

## Test coverage gaps

Based on the staged-modified files in `git status`:

- `OutboxMessageDispatcherTests` is modified — verify it covers the DLQ-publish-itself-fails path (issue #3).
- `AssignPlayerExternalIdCommandHandlerTests` modified — verify it covers the *same-player, different-value, same-source* conflict path that currently throws `DomainException` (issue #4).
- `RegisterPlayerCommandHandlerTests` modified — verify it covers initial external IDs unique-violation translation for *both* the initial-list path *and* the empty-list path (currently `PlayerErrors.ExternalIdConflict(command.InitialExternalIds)` will be passed an empty/null collection if the violation is on something else).
- No test for `OutboxPoller`'s ordering or the multi-replica race (issue #2).
- `ResolvePlayerByName` — the in-process score divergence (issue #7) and DOB-post-filter (issue #8) deserve explicit tests, even if they're documenting current behavior.
- No `Player.WasActiveOn` test for the "date covered by an Inactive period" case (issue #1).

---

## Top three to fix first

1. **#4** — conflicts mapped wrong (user-visible API bug)
2. **#3** — DLQ failure poisons the queue
3. **#15** — the trigram migration is a release blocker
