# AGENTS.md — C-Invoice Onboarding & Engineering Guide

## 1. Project & Stack Overview
**C-Invoice** is a desktop web application for invoice and billing management built with **.NET 10**:
- **Frontend (`CInvoice.Client`)**: Blazor WebAssembly (`net10.0`, `browser-wasm`) using cookie-based authentication, custom `ApiAuthenticationStateProvider`, and `[Authorize]` / `<AuthorizeView>` gating.
- **Backend (`CInvoice.Api`)**: ASP.NET Core Web API using Entity Framework Core and SQLite, handling authentication endpoints (login, logout, current user check) and domain CRUD endpoints (such as clients and invoices).
- **Shared (`CInvoice.Shared`)**: Shared DTOs and request/response contracts (e.g., `ClientDto`, `UpsertClientRequest`, error response models) consumed by both client and API.

## 2. Grounding Rule: Inspect Before Editing
- Never assume exact file paths, method signatures, or route registrations without reading the files on disk first.
- Before making edits, inspect the relevant files across `CInvoice.Client`, `CInvoice.Api`, and `CInvoice.Shared` to confirm current names, namespaces, DI registrations, and endpoints.
- Keep changes tightly scoped to the requested slice—do not touch unrelated features or do sweeping rewrites unless asked.

## 3. Authentication, Routing & Layout Invariants
- **Login-First Entry Point**:
  - `Login.razor` is the default entry screen and owns `/` and `/login`.
  - `Home.razor` maps to `@page "/dashboard"` (never `@page "/"`).
  - **Route Uniqueness Check**: Always verify across `.razor` files that no two components register the same `@page` template (avoiding `System.InvalidOperationException: The following routes are ambiguous`).
- **Protected Routes & `returnUrl`**:
  - Protect authenticated pages with `@attribute [Authorize]` and `<AuthorizeView>` (`<NotAuthorized><RedirectToLogin /></NotAuthorized>`).
  - Ensure `<RedirectToLogin />` and `Login.razor` handle `returnUrl` safely without redirect loops on `/` or `/login`, and validate `returnUrl` so redirects stay on local relative paths (defaulting to `/dashboard` when empty or external).
- **Shell, Navigation & Sign-Out**:
  - In `MainLayout.razor`, gate the sidebar behind `<AuthorizeView>` so unauthenticated users see only the clean login experience.
  - In `NavMenu.razor`, do **not** include a sidebar **Login** button; show authenticated navigation links (`dashboard`, `clients`, and future invoice views) plus a **Sign Out** action that calls `api/auth/logout`, refreshes authentication state (`ApiAuthenticationStateProvider`), guards against double-clicks, and navigates back to `/`.

## 4. Blazor WebAssembly & C# Pitfalls to Prevent
- **Nested `<EditForm>` Context Collisions (`RZ9999`)**: When placing `<EditForm>` inside `<AuthorizeView>` or another component that provides a `context` parameter, specify an explicit context name on `<EditForm>` (e.g., `Context="editContext"`).
- **Nullable Reference Hygiene (`CS8602`)**: Guard potentially null strings (`?? string.Empty` or `string.IsNullOrWhiteSpace(...)`) before calling `.Trim()` or string members.
- **API Error & Auth Handling**: Handle `HttpStatusCode.Unauthorized` (`401`) cleanly in client data/CRUD methods, surface clear user-facing status/error messages, and disable submit/delete buttons while async requests are in flight.

## 5. Build, Watch & Verification Workflow
- **Verify with `dotnet build`**: After any code or Razor edit, run `dotnet build` on the affected project or solution and resolve all compiler errors and warnings before finishing.
- **Do not spawn lingering `dotnet watch` processes**: Avoid starting long-running `dotnet watch` daemons inside agent tool calls; rely on `dotnet build` (and `dotnet test` if tests exist).
- **Remind on Browser / Watch Reloads**: Remember that Blazor WebAssembly route/auth changes or hot-reload lags may require a hard browser reload (`Ctrl + Shift + R` / `Ctrl + F5`) or restarting the user's running `dotnet watch` session.
- **End-of-Task Summary**: Report exact files modified, key behavior/contract changes, and any manual browser or API steps needed to verify end-to-end.