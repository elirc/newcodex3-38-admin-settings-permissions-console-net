# Admin Settings Permissions .NET Upskill Notes

## Core patterns

- Enforce permissions server-side even when the UI hides controls.
- Model permissions as resource/action pairs, not only broad role names.
- Version settings and audit every admin mutation.
- Add optimistic locking to prevent stale admin screens from overwriting changes.

## Production checklist

- Derive role membership from authenticated organization context.
- Validate setting values per key.
- Add audit log search and export.
- Add custom role builder and permission tests.

## Interview prompts

- Why is frontend-only permission control insufficient?
- How do versioned settings prevent lost updates?
- Which admin actions need extra confirmation?
