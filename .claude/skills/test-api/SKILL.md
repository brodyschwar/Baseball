---
name: test-api
description: Skill for testing Baseball service API endpoints via grpcurl and curl. Scopes services to test, generates a test document, spins up Docker, executes tests, inspects failures, proposes fixes (user-gated), and produces a final summary.
version: 0.1.0
---

# Test API — Workflow

The user invokes this skill with a scope argument naming which service(s) and/or endpoints to test (e.g. `/test-api StadiumService — all queries` or `/test-api PlayerService RegisterPlayer and GetPlayerById`). Follow the phases below in order. **Phase gates are hard stops** — do not advance without explicit user confirmation.

---

## Port Reference (localhost when running via docker compose)

| Service | Host Port | Protocol |
|---|---|---|
| PlayerService | 5062 | gRPC + HTTP |
| TeamService | 5063 | gRPC + HTTP |
| StadiumService | 5064 | gRPC + HTTP |
| LeagueService | 5065 | gRPC + HTTP |
| SeasonService | 5066 | gRPC + HTTP |
| ImportService | 5067 | HTTP only |

All gRPC services expose **gRPC reflection** — use `grpcurl -plaintext localhost:<port> list` to discover services and `describe` to inspect message shapes.

---

## Phase 0 — Orient

1. Read the scope argument. If it is ambiguous, ask one clarifying question before continuing.
2. Identify the target services and endpoint categories (commands / queries / both).
3. For each target service, read:
   - The service-level `CLAUDE.md` (domain model, commands, queries, event discriminators).
   - The corresponding `.proto` file(s) in `/Users/brodyschwartz/RiderProjects/Baseball.Contracts/protos/{service}/v1/` — these define exact RPC names, request/response field names, and HTTP transcoding paths.
4. Check the current docker-compose state: run `docker compose ps` from the repo root to see which containers are already running.
5. State back to the user: which RPCs will be tested, which services need to start, and confirm you are proceeding.

---

## Phase 1 — Build the Test Document

Create `.claude/local/tests/api-test-{scope-slug}-{YYYY-MM-DD}.md` with the following structure:

````markdown
# API Test — {Scope Description}
**Date:** {date}
**Services:** {comma-separated service names}
**Status:** Not started

---

## Environment

```bash
# Start services (run from repo root)
docker compose up -d {service1} {service2} ...

# Verify services are up
docker compose ps
grpcurl -plaintext localhost:{port} list
```

---

## Test Cases

### TC-001 — {RPC Name} — Happy Path
**Type:** gRPC | HTTP
**Endpoint:** `{ServiceName}/{RpcMethod}` or `{METHOD} /api/v1/...`
**Purpose:** {one-line description of what this validates}

**Setup:** {any prerequisite state, e.g. "requires a registered stadium — run TC-002 first"}

**Command:**
```bash
grpcurl -plaintext \
  -d '{ ... }' \
  localhost:{port} \
  baseball.{service}.v1.{ServiceName}/{RpcMethod}
```

**Expected:**
- HTTP/gRPC status: OK
- Response contains: {key fields and expected values}

**Result:** ⬜ Pending
**Notes:**

---

### TC-002 — {RPC Name} — Not Found / Error Path
...

---
````

**Test case ordering rules:**

1. **Write commands before queries** that depend on their output. The document must be executable top-to-bottom.
2. **Seed data first.** If a query requires a registered entity, the `RegisterX` command test case must come first and its output ID is captured for later cases.
3. **Cover both happy paths and expected error paths:**
   - Happy path: valid input, expect `OK`.
   - Not found: query for a non-existent GUID, expect `NOT_FOUND`.
   - Validation: missing/invalid required fields, expect `INVALID_ARGUMENT`.
   - Conflict: duplicate registration (where applicable), expect `ALREADY_EXISTS`.
4. **Use placeholder values** like `{STADIUM_ID}` in later test cases where the actual ID will come from an earlier command response. The test execution step will substitute these.
5. **HTTP transcoding tests** (curl): include at least one curl test per query RPC that has a `google.api.http` annotation, validating the REST path works alongside the gRPC path.

**After writing the document**, present it to the user and ask:
> "Test document created at `.claude/local/tests/api-test-{slug}-{date}.md` with {N} test cases. Review it — any cases to add, remove, or adjust before I start the services?"

Wait for user confirmation before proceeding to Phase 2.

---

## Phase 2 — Start Services

1. From the repo root, determine the minimal set of services needed:
   - Always include `postgres` and `kafka` (unless the scope is import-service only, which does not need kafka).
   - Include any sibling services that the target service calls via gRPC (e.g. SeasonService needs league-service, team-service, stadium-service).
2. Start only the required services to keep noise low:
   ```bash
   docker compose up -d postgres kafka {service1} {service2}
   ```
   If `--build` is needed (first run or code changed), use:
   ```bash
   docker compose up -d --build postgres kafka {service1} {service2}
   ```
3. Wait for health checks to pass. Poll with:
   ```bash
   docker compose ps
   ```
   Retry up to 30 seconds. If a service fails to start, capture `docker compose logs {service}` and report to the user before proceeding.
4. Verify gRPC reflection is reachable for each target service:
   ```bash
   grpcurl -plaintext localhost:{port} list
   ```
   If reflection is not available, check that the service started without errors and report.

Do **not** ask for confirmation here — proceed directly to Phase 3.

---

## Phase 3 — Execute Tests

Work through the test document top-to-bottom. For each test case:

1. **Substitute captured IDs.** When a previous command test returned an ID (e.g. `StadiumId`), substitute it into subsequent test cases that reference it as a placeholder.
2. **Run the command.** Execute the `grpcurl` or `curl` command exactly as written (with substitutions applied).
3. **Evaluate the result:**
   - **Pass:** The response status and key fields match the expected outcome. Mark the test case `✅ Pass` and note any relevant output fields.
   - **Fail:** The response does not match. Mark the test case `❌ Fail` and record the actual response.
4. **On failure — immediately investigate** (do not continue to the next test case yet):
   - Read the relevant handler, validator, and gRPC service implementation files to locate the likely cause.
   - Check `docker compose logs {service} --tail=50` for server-side errors or stack traces.
   - Formulate a diagnosis: what is wrong and where.

5. **On failure — present the diagnosis to the user:**
   > "**TC-{N} failed.** Expected `{expected}`, got `{actual}`.
   >
   > **Diagnosis:** {2–3 sentence explanation of root cause and file/line}.
   >
   > **Proposed fix:** {clear description of the change — no code yet}.
   >
   > Do you want me to apply this fix, use a different approach, or skip this test case and continue?"

   **Wait for the user's response before writing any code or moving on.**

6. **If the user approves the fix:** proceed to Phase 4 (Fix & Rebuild), then return here and re-run the failed test case before continuing.

7. **If the user says skip or gives an alternate direction:** update the test case result accordingly and proceed to the next case.

Update the test document `Result` and `Notes` fields for each test case as you go.

---

## Phase 4 — Fix and Rebuild

*Enter this phase only when the user has approved a specific fix.*

1. Implement the fix following all conventions in `CLAUDE.md` and using `PlayerService/` as the reference implementation.
   - Fix only what was approved. Do not refactor surrounding code.
   - Do not modify the test document during this phase.
2. Present the diff summary to the user and confirm:
   > "Fix applied. Here is the diff: {summary}. Shall I rebuild and re-run?"
   Wait for confirmation.
3. Rebuild the affected service(s):
   ```bash
   docker compose up -d --build {service}
   ```
4. Verify the service comes back up cleanly (`docker compose ps` + reflection check).
5. Return to Phase 3 and re-run the test case that triggered this fix. Do **not** re-run already-passing tests unless the fix could plausibly have broken them.

---

## Phase 5 — Wrap Up

Once all test cases are either `✅ Pass`, `❌ Fail (skipped)`, or `⚠️ Blocked (dependency)`:

1. Update the test document header `Status` line to the final state.
2. Print a summary:

```
## Test Summary — {Scope}

| Result | Count |
|---|---|
| ✅ Pass | {n} |
| ❌ Fail | {n} |
| ⚠️ Skipped | {n} |

**Fixes applied:** {list of fixes made, or "none"}

**Open issues:** {any failures that were skipped without a fix — include the test case ID and brief reason}
```

3. Ask the user:
   > "Tests complete. Do you want to stop the services (`docker compose stop {services}`) or leave them running?"

   Only stop services if the user asks. Never run `docker compose down` (which destroys volumes) without explicit user instruction.

---

## Tool and Invocation Reference

### grpcurl — gRPC call
```bash
# List services on a running server
grpcurl -plaintext localhost:{port} list

# Describe a service or message type
grpcurl -plaintext localhost:{port} describe baseball.{service}.v1.{ServiceName}

# Call an RPC with a JSON payload
grpcurl -plaintext \
  -d '{"field": "value"}' \
  localhost:{port} \
  baseball.{service}.v1.{ServiceName}/{RpcMethod}

# Call an RPC with no request payload (empty message)
grpcurl -plaintext -d '{}' localhost:{port} baseball.{service}.v1.{ServiceName}/{RpcMethod}
```

### curl — HTTP transcoding (REST)
```bash
# GET with query params
curl -s "http://localhost:{port}/api/v1/{resource}/{id}" | jq .

# POST with JSON body
curl -s -X POST "http://localhost:{port}/api/v1/{resource}" \
  -H "Content-Type: application/json" \
  -d '{"field": "value"}' | jq .
```

### Docker
```bash
# Start specific services
docker compose up -d {service}

# Rebuild and start
docker compose up -d --build {service}

# Tail logs
docker compose logs -f {service} --tail=100

# Status
docker compose ps

# Stop (no volume removal)
docker compose stop {service}
```

---

## Notes on Isolation

- All services share the `baseball_postgres_data` named volume. Tests write real data to the development database — this is intentional (these are integration tests, not unit tests).
- If you need a clean slate before running tests, ask the user: `docker compose down -v` destroys all data. Never do this without explicit user approval.
- Running tests against a service that already has data from a previous session is fine — `RegisterX` commands with duplicate external IDs will return `ALREADY_EXISTS`, which is itself a valid test result.
