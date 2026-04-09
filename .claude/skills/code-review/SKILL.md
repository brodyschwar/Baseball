---
name: code-review
description: Deep-dive code review skill. Investigates a scoped area of the codebase for bugs, security issues, anti-patterns, and code smells. Produces a prioritized findings document, then guides the user through an iterative, commit-per-batch fix loop.
version: 0.2.0
---

# Code Review Workflow

The user invokes this skill with a scope argument describing what to review (e.g. `/code-review StadiumService domain and infrastructure layers`). Follow the phases below in order. Phase gates are hard stops — do not advance without explicit user confirmation.

---

## Phase 0 — Orient and Plan

1. Read the scope argument the user provided. If it is ambiguous, ask one clarifying question before proceeding.
2. Identify the root paths that need to be covered. Typical scopes:
   - A single service layer (`StadiumService/Domain/`)
   - An entire service (`StadiumService/`)
   - A cross-cutting concern (e.g. "outbox pipeline across all services")
3. **Build a project context brief** before spawning any agents. Read the root `CLAUDE.md` and any service-level `CLAUDE.md` under the scope path. Extract and record:
   - Explicitly permitted architectural deviations (e.g. "Presentation depends on all three layers for composition")
   - Pre-production posture (e.g. "greenfield, no live consumers, breaking changes are cheap")
   - Reference implementation pointer (e.g. `PlayerService/` is the established pattern)
   - Established patterns that differ from common conventions (e.g. a two-step `DomainEvents` + `ClearDomainEvents()` instead of an atomic `PullDomainEvents()`)

   This brief must be passed verbatim into every investigation agent's prompt in Phase 1. Agents without this context will apply generic rules instead of project-specific ones and will raise false positives for intentional design choices.
4. Divide the scope into **independent investigation slices** that can be explored in parallel. Good slice boundaries: separate layers (Domain / Application / Infrastructure / Presentation), separate aggregates, or separate cross-cutting concerns.
5. State the slices back to the user and confirm you are starting the investigation.

---

## Phase 1 — Investigation (Parallel)

Spawn one Explore subagent per slice identified in Phase 0. Provide each agent with the **project context brief** from Phase 0. Each agent independently probes its slice for:

| Category | What to look for |
|---|---|
| **Bug** | Logic errors, off-by-one, incorrect invariant enforcement, missing null checks, race conditions, incorrect async usage |
| **Security** | Missing input validation at boundaries, injection vectors, secrets in code, over-broad permissions, unauthenticated endpoints that should be authenticated |
| **Anti-Pattern** | Violations of the project's architecture rules (domain depending on infrastructure, EF types leaking into application layer, handler that throws instead of returning ErrorOr, etc.) |
| **Code Smell** | Dead code, duplicated logic, god objects, primitive obsession, leaky abstractions, inconsistent naming |
| **Performance** | N+1 query patterns, missing indexes, synchronous I/O on hot paths, unbounded collection loads |

**Investigation rules — apply these before raising any finding:**

| Rule | How to apply |
|---|---|
| **Verify-before-raising** | For any finding whose title contains "missing," "no X," or "X doesn't inherit/implement Y," grep for X in the codebase first. If the pattern exists in the reference implementation but not the target service, note it as a systemic inconsistency. If it doesn't exist anywhere in the codebase, the finding may be based on an external assumption — verify against the project context brief before raising it. |
| **Pre-production filter** | If the project context brief indicates greenfield / pre-production with no live consumers, downgrade any finding that is only risky in a production deployment (e.g. dev credentials in local config, missing auth on internal dev endpoints) to **Low** and tag it "pre-production accepted." Do not raise as High or Critical. |
| **YAGNI qualifier** | For Anti-Pattern findings, ask: "Is this actionable right now, or does the fix require empty boilerplate / infrastructure for patterns not yet in use?" If the latter, cap severity at **Low** and note it as "defer until needed." |
| **Already-implemented check** | Before writing up any finding, read the specific file and line(s) cited. Confirm the problem exists in the current code. For "missing validation" findings, grep for the validation logic — it may already exist in a constructor, validator, or sibling class. |

Each Explore agent should return a structured list of findings. Each finding must include:
- A short title
- Category (Bug / Security / Anti-Pattern / Code Smell / Performance)
- Priority: **Critical** / **High** / **Medium** / **Low** (see priority guide below)
- Exact file path and line number(s)
- A 2–3 sentence description of the problem and its impact
- A brief suggested fix direction (not code — just the approach)

**Priority guide:**

| Priority | Criteria |
|---|---|
| Critical | Data loss, security breach, silent incorrect behavior, invariant broken in production path |
| High | Correctness bug under realistic inputs, architecture violation that will propagate, auth gap |
| Medium | Code smell that will cause maintenance pain, missing validation at a system boundary, performance issue under load |
| Low | Style inconsistency, minor naming issue, opportunity to simplify |

After all agents return, run a **false-positive filter** before deduplicating:

1. Cross-check every finding against the project context brief. Any finding directly contradicted by a documented, intentional pattern in `CLAUDE.md` is a false positive — drop it.
2. For any remaining "missing X" or "X not implemented" finding that an agent raised without citing a specific line of evidence, verify it in code before keeping it.

Then merge and de-duplicate the surviving findings. Assign each a sequential **Issue ID** (`CR-001`, `CR-002`, …). Sort by priority (Critical first), then by file path within a priority group.

---

## Phase 2 — Document and Present

### Write the findings document

Create the file `.claude/local/notes/code-review-{scope-slug}-{YYYY-MM-DD}.md` with the following structure:

```markdown
# Code Review — {Scope Description}
**Date:** {date}
**Status:** {X} open issues ({C} critical, {H} high, {M} medium, {L} low)

---

## Issue Index

| ID | Priority | Category | Location | Title | Status |
|---|---|---|---|---|---|
| CR-001 | Critical | Bug | `Foo/Bar.cs:42` | Short title | Open |
| ... | | | | | |

---

## Issues

### CR-001 · Critical · Bug
**File:** `Foo/Bar.cs:42`
**Title:** Short title

**Description:**
2–3 sentence description.

**Impact:** What breaks if this is not fixed.

**Suggested approach:** Brief direction (no code).

**Status:** Open

---
```

### Present the document

Share the full document with the user. Then ask:

> "Review complete — {X} issues found. Ready to start fixing? I'll walk through the highest-priority items first and ask for your guidance before touching any code."

Wait for the user to confirm before proceeding to Phase 3.

---

## Phase 3 — Iterative Fix Loop

Repeat the following cycle until all issues are **Resolved** or **Dismissed**:

### Step A — Present the next batch

Take the next 2–3 open issues in priority order. For each, show:
- Issue ID, priority, title, file location
- The problem description
- The suggested approach

Then ask the user:
> "Here are the next {N} items. For each, let me know if you agree with the suggested approach, want a different strategy, or want to dismiss it — then I'll get to work."

Wait for the user's guidance on **all** issues in the batch before writing any code.

### Step B — Assess parallelizability

Before coding, determine whether the batch can be fixed in parallel:

**Safe to parallelize** (spawn parallel worktree agents):
- Fixes touch completely different files with no shared imports or shared types
- Fixes are in different layers and neither depends on the other's output
- Fixes are independent refactors (rename, extract method) in separate aggregates

**Must be sequential**:
- Two fixes touch the same file
- Fix B depends on a type or behavior introduced by Fix A
- Fixes are in the same layer and one might affect the other's diff (e.g., both change `DependencyInjection.cs`)

State your parallelization decision to the user before proceeding. If parallelizing, use `isolation: "worktree"` on each agent so they work on separate branches.

### Step C — Implement

- Apply fixes following all conventions from `CLAUDE.md` and using `PlayerService/` as the reference implementation for any structural patterns.
- Do not refactor beyond the scope of each issue. Fix the issue — nothing more.
- If a fix reveals a new issue, note it but do not fix it inline. Add it to the findings document as a new Issue ID and address it in a future batch.

### Step D — User review

Present the diff summary for each fix. Ask:
> "Do these fixes look correct? Any adjustments needed before I commit?"

Incorporate any requested changes before committing.

### Step E — Commit

Commit the batch with a descriptive message referencing the Issue IDs:

```
fix: resolve CR-001, CR-003 — {short summary}

- CR-001: {one-line description of what was fixed}
- CR-003: {one-line description of what was fixed}

Co-Authored-By: Claude Sonnet 4.6 <noreply@anthropic.com>
```

Never batch issues from different priority tiers into the same commit (e.g., do not mix Critical and Low fixes). Keep commits reviewable.

### Step F — Update the notes document

Update the Issue Index table: mark resolved issues as **Resolved**, dismissed issues as **Dismissed**, and update the header status counts. Append a brief resolution note under each closed issue:

```markdown
**Resolution:** Fixed by enforcing the invariant in the aggregate constructor. See commit `abc1234`.
**Status:** Resolved
```

### Step G — Check remaining issues

If any Open issues remain, return to Step A with the next batch. If all issues are Resolved or Dismissed, proceed to Phase 4.

---

## Phase 4 — Close Out

1. Update the document header `Status` line to reflect the final counts.
2. Print a short summary:
   - Total issues found
   - Breakdown by priority and outcome (resolved vs. dismissed)
   - Any issues deferred (added during fixes) that still need a follow-up review
3. Ask the user if they want to keep the notes file or delete it.

---

## Optimization Notes

**Why 2–3 issues per batch (not all at once)?**
Batching keeps each commit small and reviewable, limits the blast radius if a fix introduces a regression, and gives the user natural checkpoints. For a large findings list (10+ issues), consider bumping the batch size to 4–5 for Low/Medium items where the risk is low.

**When parallel worktrees pay off:**
Multiple Critical/High bugs in completely separate files are the best case — fixing them in parallel cuts wall-clock time in half or better. For Low/Medium smells in the same file, sequential is simpler and parallel overhead is not worth it.

**When to ask the user vs. proceed:**
- Always ask before fixing: the user's guidance on approach prevents wasted work.
- Never ask about style/formatting details — apply the project conventions and move on.
- If a fix is one line and the right answer is obvious, propose it directly in Step A rather than asking an open question.
