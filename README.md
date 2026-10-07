# 38. Admin Settings & Permissions Console (.NET + React)

An ASP.NET Core (`net8.0`) and React TypeScript learning app about roles, resource-action permissions, versioned settings, and audit logs. It is the .NET twin of `newcodex3-38-admin-settings-permissions-console`.

**Security status:** this is a teaching scaffold. The caller's role comes from an `x-role` request header and defaults to `Owner`, so anyone can grant themselves full access. Setting values are not validated, versions are not checked, and the audit actor is hardcoded. The permission check itself is well shaped: one `IsAllowed` function over `resource:action` strings, used by both the API and the check endpoint.

## What is inside

| Path | What it is |
| --- | --- |
| `server/Program.cs` | The whole minimal API in 51 lines: roles, settings, guarded PATCH, permission check, audit list |
| `server/AdminSettingsPermissions.Api.csproj` | Web SDK, `net8.0`, no package references |
| `client/` | A hardcoded admin console mock; it does not call the API |
| `docs/upskill.md` | Trace, security findings, cross-stack comparison, exercises |

Inferred and not run: `dotnet run --project server` with a .NET 8 SDK.

Start with [docs/upskill.md](docs/upskill.md).
