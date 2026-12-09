# Bug Assessment: Parent Portal 500 on /auth/callback for Unconfigured Users

- **Slug**: `parent-unconfigured-login-500`
- **Created**: 2026-12-08T20:21:00-05:00
- **Source**: https://github.com/baskarkannappan/EnjoyEveryday/issues/12
- **Verdict**: valid
- **Severity**: high

## Symptom

When an unconfigured Google user signs into `EnjoyEveryday.Parent.Web` in Production, `/auth/callback` throws an unhandled HTTP 500 instead of cleanly denying access and redirecting to `/auth/access-denied?reason=not_onboarded`.

## Suspected Code Paths

- `src/EnjoyEveryday.Parent.Web/Endpoints/AuthEndpoints.cs:117-144`
- `src/EnjoyEveryday.Infrastructure/Repositories/Auth/PortalAuthRepository.cs`
- `database/production/01_schema.sql` (`sp_sync_parent_external_login`)

## Root Cause Hypothesis

`AuthEndpoints.cs` calls `sp_sync_parent_external_login` before checking eligibility, and the procedure auto-creates an `organization_memberships` row with `DevOrganizationId` (`20000000-0000-0000-0000-000000000001`), which does not exist in Production and fails with a foreign key violation. Confidence: high.

## Proposed Remediation

Add `IsParentEligibleForLoginAsync(email)` in `IPortalAuthRepository` / `PortalAuthRepository` checking `users` and `persons`, and in `Parent.Web/Endpoints/AuthEndpoints.cs` (`/callback`), if `env.IsProduction()` and not eligible, immediately sign out and redirect to `/auth/access-denied?reason=not_onboarded`.
