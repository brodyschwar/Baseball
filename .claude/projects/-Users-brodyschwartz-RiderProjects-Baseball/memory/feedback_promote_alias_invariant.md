---
name: PromoteAliasToPrimary must guard against mismatched identity
description: PromoteAliasToPrimary needs an explicit invariant guard; without it, the aggregate saves corrupted state that crashes all subsequent loads
type: feedback
---

`PromoteAliasToPrimary` (and any mutation that changes which alias is primary) must explicitly validate that the promoted alias's `NormalizedValue` equals `NameNormalization.Normalize(CurrentFullName)` before completing. Without this guard, the mutation succeeds and persists an invalid state. The constructor's `ValidateInvariants()` then throws on every subsequent load of the aggregate, breaking all operations on that entity.

**Why:** `ValidateInvariants()` is only called in the constructor (on construction/rehydration). Mutation methods are responsible for maintaining the invariant themselves — they cannot rely on the constructor to catch violations after the fact.

**How to apply:** When writing any new domain mutation that could affect the primary alias or the identity period's full name, add an explicit guard *before* the mutation and return an `ErrorOr` domain error if the invariant would be violated. Do not rely on `ValidateInvariants()` being called elsewhere to catch it.
