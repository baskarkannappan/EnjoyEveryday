# Parent Portal Android App Plan (TWA Shell)

> **Status**: Web PWA & TWA prerequisites implemented in `EnjoyEveryday.Parent.Web`; ready for PWABuilder / Bubblewrap packaging after deployment
> **Target Project**: `src/EnjoyEveryday.Parent.Web`
> **Created**: 2026-12-09

---

## 1. Architecture Decision: Why TWA Over `.NET MAUI` WebView

`EnjoyEveryday.Parent.Web` is a **.NET 10 Blazor Interactive Server** app using **Cookie Auth + Google OAuth** (`/auth/login`, `/auth/callback`), **Razorpay Checkout** (`wwwroot/js/razorpayCheckout.js` with `upi://` / `intent://` / 3DS popups), and an existing **PWA foundation** (`manifest.webmanifest`, `sw.js`, `offline.html`).

- **Why not a `.NET MAUI` WebView shell?**
  - Google blocks OAuth inside embedded Android `WebView`s (`403: disallowed_useragent`), requiring custom Chrome Custom Tabs + cookie-sync bridges.
  - Razorpay UPI intents (`upi://`, `intent://`), 3DS popups (`window.open`), `<input type="file">`, and PDF invoice downloads all require custom `WebViewClient` / `WebChromeClient` Android boilerplate.
  - Ships a ~25–40 MB+ .NET mobile runtime just to display a remote URL.
  - *(Note: `.NET MAUI Blazor Hybrid` only makes sense later if we refactor to a decoupled REST API + JWT auth + native offline storage.)*

- **Why Trusted Web Activity (TWA)?**
  - Runs on Chrome's real browser engine in full-screen `standalone` mode (no URL bar once verified).
  - **Google OAuth, Razorpay/UPI, 3DS popups, file uploads, invoice downloads, and Android back-button navigation work 100% natively**.
  - Zero Kotlin/Java UI code required; tiny Play Store `.aab` (~2–4 MB).

---

## 2. Implementation Checklist in `EnjoyEveryday.Parent.Web`

### Item 1: Add `192x192` and `512x512` PNG Icons to `manifest.webmanifest`
- **Current**: `Components/App.razor` already links `manifest.webmanifest` and registers `/sw.js`, but `wwwroot/manifest.webmanifest` only references `/favicon.ico` (`64x64`).
- **Action**:
  - Generate `wwwroot/images/icon-192.png` (`192x192`), `wwwroot/images/icon-512.png` (`512x512`), and `wwwroot/images/icon-512-maskable.png` (`512x512` with ~10% safe-zone padding) from `wwwroot/images/logo.png`.
  - Update `wwwroot/manifest.webmanifest` with `"id": "/"`, `"scope": "/"`, and the PNG icon entries (`purpose: "any"` and `purpose: "maskable"`).

### Item 2: Serve `/.well-known/assetlinks.json`
- **Current**: `Program.cs` uses `app.MapStaticAssets()`, where dot-prefixed folders like `.well-known/` can be skipped or require container rebuilds when signing keys change.
- **Action**:
  - Add an anonymous Minimal API endpoint `app.MapGet("/.well-known/assetlinks.json", ...).AllowAnonymous()` in `src/EnjoyEveryday.Parent.Web/Program.cs`.
  - Read `TWA:AndroidPackageName` (e.g. `com.enjoyeveryday.parent`) and `TWA:Sha256Fingerprints` (comma-separated) from `IConfiguration` so the Play App Signing SHA-256 fingerprint can be updated via Azure App Service environment variables (`TWA__Sha256Fingerprints`) without redeploying.

### Item 3: Polish Mobile SignalR Reconnect & Offline Handling
- **Current**:
  - `wwwroot/offline.html` is already styled in the EnjoyEveryday theme and wired in `wwwroot/sw.js`.
  - `Components/App.razor` renders its own custom `#components-reconnect-modal`, while `visibilitychange` auto-retry logic is currently in `Components/Layout/ReconnectModal.razor.js`.
- **Action**:
  - Ensure `visibilitychange` auto-reconnect / auto-reload is wired directly for `App.razor`'s `#components-reconnect-modal` so when Android resumes from background/sleep:
    - `failed` or `paused` states automatically invoke `Blazor.reconnect()` / `Blazor.resumeCircuit()`.
    - Expired/rejected circuits automatically run `location.reload()` without forcing the parent to tap a button.

### Item 4: Generate & Package the Android App
- **Option A — PWABuilder (fastest, no local Android SDK)**:
  1. Deploy updated `EnjoyEveryday.Parent.Web` to HTTPS.
  2. Enter the URL at `https://www.pwabuilder.com` → **Package for Stores → Android**.
  3. Download the `.aab` + signing key + SHA-256 fingerprint, and set `TWA__Sha256Fingerprints` in Azure App Service.
- **Option B — Bubblewrap CLI (repeatable CLI/CI)**:
  ```powershell
  npx @bubblewrap/cli init --manifest https://<your-parent-domain>/manifest.webmanifest
  npx @bubblewrap/cli build
  ```
  Produces `app-release-bundle.aab` (Google Play) and `app-release-signed.apk` (direct device testing).
