# Bug Fix: Parent Portal 500 on /auth/callback for Unconfigured Users

- **Slug**: `parent-unconfigured-login-500`
- **Fixed**: 2026-12-08T20:23:00-05:00
- **Assessment**: ./assessment.md
- **Status**: applied

## Summary

Added `IsParentEligibleForLoginAsync` to `IPortalAuthRepository` and `PortalAuthRepository`, and guarded `Parent.Web`'s `/auth/callback` in Production so unconfigured Google users are immediately signed out and redirected to `/auth/access-denied?reason=not_onboarded` without calling `sp_sync_parent_external_login`.

## Changes

| File | Change | Notes |
|------|--------|-------|
| `src/EnjoyEveryday.Domain/Repositories/Auth/IPortalAuthRepository.cs` | modified | Added `IsParentEligibleForLoginAsync` |
| `src/EnjoyEveryday.Infrastructure/Repositories/Auth/PortalAuthRepository.cs` | modified | Implemented `IsParentEligibleForLoginAsync` checking `users` and `persons` |
| `src/EnjoyEveryday.Parent.Web/Endpoints/AuthEndpoints.cs` | modified | Added Production eligibility check in `/auth/callback` before `SyncParentExternalLoginAsync` |

## Follow-ups

- Linked GitHub Issue: https://github.com/baskarkannappan/EnjoyEveryday/issues/12
