# Admin Settings Permissions .NET Upskill Notes

The whole API is [server/Program.cs](../server/Program.cs): 51 lines of ASP.NET Core minimal APIs (`net8.0`). Like its TypeScript twin (`newcodex3-38-admin-settings-permissions-console`), it is a security-themed teaching scaffold whose central protection does not hold. **The caller chooses their own role** with an `x-role` header, and gets `Owner` by default. These notes treat that as a finding, not a feature. Nothing was built or run for this guide; framework defaults are marked **(verify)**.

## 1. Program.cs Trace

| Lines | What it does | Security reading |
| --- | --- | --- |
| 1-4 | Builder, allow-any CORS | No `AddAuthentication` / `AddAuthorization` |
| 6-10 | `Owner` (`settings:update`, `billing:update`, `members:invite`) and `Viewer` (`settings:read`) | Owner lacks `settings:read` |
| 11-16 | Three settings: `sso_required` (bool), `invoice_email` (string), `data_retention_days` (int), each with a version | `object? Value` |
| 19-20 | `GET /api/roles`, `GET /api/settings` | Open to anyone |
| 21-31 | `PATCH /api/settings/{key}`: `IsAllowed(request, "settings:update")`, else `Results.Forbid()`; overwrite the value, `Version += 1`, audit with GUID ID, actor `"user-owner"`, `{ key, previous, next }`, `UtcNow` | Permission-based check (good) fed by a client-chosen role (bad); no value validation; no version precondition |
| 33 | `GET /api/permissions/check?action=...` | Same `IsAllowed`, so UI and API agree (better than the TypeScript twin) |
| 34 | `GET /api/audit` | Open to anyone |
| 37-41 | `IsAllowed`: role name = `x-role` header, **or `Owner` if absent**; allowed if that role's permissions contain the action | Privilege is whatever the caller claims |
| 43-51 | `Role` record, `AppSetting` class (mutable `Value` and `Version`), `UpdateSetting(object? Value)`, `AuditEvent` record | |

## 2. Findings

| ID | Severity | Finding | Evidence | Fix |
| --- | --- | --- | --- | --- |
| N-F1 | Critical | Role taken from the `x-role` header, with `Owner` as the default | Line 39 | Derive the role from authenticated membership (claims), never from a header |
| N-F2 | High | `Results.Forbid()` without an authentication scheme | Line 23; no `AddAuthentication` | With no scheme registered, Forbid typically throws `InvalidOperationException`, giving a 500 instead of 403 **(verify)**. Register auth, or return `Results.StatusCode(403)` |
| N-F3 | High | No value validation; type can change | Line 27 assigns `input.Value` (a `JsonElement` or `null`) | Per-key validators |
| N-F4 | Medium | `{}` or `{"value": null}` sets the value to `null` | `UpdateSetting(object? Value)` | Reject null for required settings |
| N-F5 | Medium | Audit actor hardcoded | Line 29 `"user-owner"` | Authenticated user ID |
| N-F6 | Medium | Version never checked | Line 28 | `If-Match` precondition, 409 on mismatch |
| N-F7 | Medium | Audit and settings world-readable | Lines 20, 34 | `audit:read`, `settings:read` |
| N-F8 | Low | Mutable settings list shared across threads | Lines 27-29 | Lock, or a database row version |

## 3. Behaviour to Expect (read, not run)

| Request | Expected |
| --- | --- |
| PATCH with no headers | Allowed: the default role is `Owner` |
| PATCH with `x-role: Viewer` | `Results.Forbid()`: likely a 500 because no auth scheme exists **(verify)**. The intent was 403 |
| PATCH with `x-role: Owner` from anyone | Allowed |
| `GET /api/permissions/check?action=settings:read` (no header) | `allowed: false`: Owner lacks it |
| `GET /api/permissions/check` without `action` | Minimal APIs treat a non-nullable `string` query parameter as required, so 400 **(verify)** |
| Setting returned after an update | `Value` serialized from the `JsonElement`, so it round-trips as the JSON that was sent |

## 4. Cross-Stack Comparison

| Concern | .NET (this repo) | TypeScript twin |
| --- | --- | --- |
| Role source | `x-role` header, default Owner | constant Owner (verified) |
| Check model | permission string, one function for API and UI | role name on PATCH, permission list on `/check` |
| Deny path | `Forbid()`, probably 500 without auth **(verify)** | 403, but unreachable |
| Audit actor | constant `user-owner` | `x-user-id` header (spoofable, verified) |
| Audit ID and time | GUID, `UtcNow` | none, none |
| Missing value | `null` | `undefined`, so the key disappears from JSON (verified) |
| Built-in tools | `AddAuthentication`, `AddAuthorization`, policies, `RequireAuthorization("settings:update")` | must be hand-written |

## 5. Exercises

**N1. Claims, not headers.** Goal: add authentication (for example a development JWT bearer scheme) and read the role from a `role` claim resolved through membership. Check: sending `x-role: Owner` as a viewer no longer grants anything.

**N2. Policies per permission.** Goal: `builder.Services.AddAuthorization(o => o.AddPolicy("settings:update", p => p.RequireAssertion(ctx => ...)))` and `.RequireAuthorization("settings:update")` on PATCH. Check: a viewer gets 403 (not 500), and the policy is the only place the rule lives.

**N3. Typed settings.** Goal: a registry `Dictionary<string, (Func<JsonElement, bool> Valid, string Permission)>`. `invoice_email` requires `billing:update`. Check: `{"value": "nope"}` on `sso_required` returns 400, and changing `invoice_email` as a settings-only admin returns 403.

**N4. Optimistic locking.** Goal: read `If-Match` and compare it with `setting.Version`. Check: two PATCHes carrying the same version give 200 then 409.

**N5. Implications.** Goal: make `settings:update` imply `settings:read` inside `IsAllowed`. Check: `/api/permissions/check?action=settings:read` returns true for Owner.

## 6. Production Checklist

- Derive role membership from authenticated organization context (N1).
- Validate setting values per key (N3), and require the matching permission (billing and security separately).
- Optimistic locking with 409 (N4).
- Audit log search and export, restricted by `audit:read`, with the real actor.
- A custom role builder and permission tests, including "UI hidden **and** API denied" pairs.

## 7. Interview Prompts

- Why is frontend-only permission control insufficient?
- Why is a client-supplied role header a privilege-escalation bug even if the UI never sends it?
- How do versioned settings prevent lost updates?
- Which admin actions need extra confirmation (for example enabling `sso_required`)?

## Verification Notes

Refined on 2026-10-06 by reading `Program.cs` next to the TypeScript twin, whose behaviour was verified by running it. No `dotnet` commands were run, so every **(verify)** row, especially the `Forbid()` behaviour without an authentication scheme, should be confirmed with a local .NET 8 SDK. The client is a hardcoded mock, and its `tsconfig.json` extends a base file that exists only in the parent monorepo.
