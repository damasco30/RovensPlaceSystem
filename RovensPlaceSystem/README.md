# Roven's Place Resort System — Alpha

This repository contains the alpha build of the **Web-Based Resort Reservation and Management System with AI-Assisted Guest Inquiry for Roven's Place Resort**. It is a web application for public resort information, reservation requests, staff reservation handling, and guest questions.

**Implementation reference updated: 22 November 2026.** Chapter-writing chats should use this README together with the current source code when describing implemented features. Keep the school's prescribed chapter structure and formatting. A working feature or a developer check does not establish survey results, client acceptance, or production readiness; describe those only from the actual research records.

UI changes for preview review: the **Request this stay** buttons use the existing solid green primary-button style, and password visibility controls use eye icons on sign-in and account-management forms. These visual changes do not change reservations, credentials, permissions, or the database schema. Publishing these UI changes to the main website requires the user's explicit approval.

## Technology and deployment

- ASP.NET Core and Blazor Server (.NET 10) provide the web application and interactive pages.
- Entity Framework Core manages the database models and migrations.
- Local development uses SQLite (`RovensPlace.db`).
- The Render deployment uses Neon PostgreSQL when the `DATABASE_URL` environment variable is configured. Render builds from the GitHub `master` branch.
- Google Gemini answers general resort and nearby-area questions. The API key is read by the server from `GEMINI_API_KEY` (or `Gemini:ApiKey`) and must never be committed to Git or sent to the browser.

Open `RovensPlaceSystem.csproj` in Visual Studio with the **ASP.NET and web development** workload and press F5, or run `dotnet run` from this directory. To create or update the local SQLite schema, run `dotnet ef database update`.

## Current alpha features

### Public website and reservations

- Guests can browse resort information, accommodation options, and photos, and submit a reservation request without signing in.
- The **Find us** card near the top of **Resort information** displays the resort address and opens the same Google Maps destination as the footer link.
- Requests begin as **Pending** and are not confirmed until resort staff approves them.
- Date-based room availability uses the numbered inventory for Single Fan Kubos, Twin Fan Kubos, and Air-Conditioned Rooms. Capacity checks can recommend multiple units when one unit cannot accommodate the guest group.
- Only **four Air-Conditioned Rooms are rentable: AC-01 through AC-04**, each for up to 10 guests at ₱5,000 per day. AC-05 and AC-06 are inactive and excluded from room offers, automated assignments, maintenance selection, readiness counts, and AI availability. They remain stored to preserve historical reservation links. The website and AI must not offer the other rooms or speculate about their private use.
- Availability checks account for overlapping pending and approved reservations, active room maintenance notices, rooms needing cleaning, and checked-in guests whose checkout is overdue. Staff and the owner/admin can add or remove maintenance notices.
- Clicking **Request this stay** selects the accommodation and automatically scrolls to the reservation form after it renders. Continuing with two rooms also scrolls to the form. The existing wording and layout are retained.
- The room-capacity popup has a visible **Close ×** button as well as **Choose another room**; dismissing it keeps the guest's selected dates and group size. On smaller screens the popup content can scroll within the viewport.
- After submission, guests see: "Your reservation request has been submitted successfully. Resort staff will contact you by call or text to let you know whether it has been approved or declined. Your booking is not confirmed until approved." This message does not display a tentative room assignment. Calls/texts are handled by resort staff; this is not an automated SMS feature. Internal room assignments still support availability and staff operations.
- Resort information photos open in a viewer that fills most of the screen, with **+ / −** zoom controls in 50% steps, **Fit**, and **Close ×**. There is no application-imposed upper zoom limit; zoom-out stops at the fitted size (100%). Clicking the enlarged photo toggles between fitted and 200%; zoomed images can be inspected with scrolling or dragging horizontally and vertically using a mouse or a finger. Panning applies in directions where the zoomed image extends beyond the viewing area. Resizing responds to the outer viewing area rather than scrollbar changes to avoid shaking during zoom. Escape and a click outside the viewer also close it. Password fields provide Show/Hide controls on sign-in and account-management forms.
- Tent camping and open cottages are not part of the numbered room inventory used for automated room assignments.
- Staff can review requests, confirm a selected status, and archive or restore finalized requests. Reservation history is not permanently deleted from the reservation desk.

### Guest arrival, departure, and room readiness

Both **owner/admin and staff** can use the following workflow in the reservation desk:

1. Approve a pending request by selecting **Approved** and clicking **Confirm**. Selecting a status alone does not save it. Saved status badges, feedback, and a disabled Confirm button distinguish saved decisions from unsaved changes.
2. Click **Check in guest** and confirm the action when the guest arrives. The server checks the approved reservation, booking dates, assigned rooms, and room readiness before saving the actual arrival time.
3. Click **Check out guest** and confirm the action when the guest leaves. The server records the actual departure time, changes the reservation to **Completed**, and marks its assigned rooms **Cleaning needed**.
4. After cleaning, open **Room readiness and cleaning**, click **Mark ready**, and confirm. The room can then be offered again subject to other reservations and maintenance.

The original `CheckInDate` and `CheckOutDate` remain unchanged for booking history. Actual arrival and departure are stored separately as nullable UTC timestamps, `CheckedInAtUtc` and `CheckedOutAtUtc`, and displayed in Manila time. An early checkout completes the booking and releases its unused dates only after the assigned rooms are marked ready; other bookings and maintenance still apply.

The room readiness table distinguishes **Ready**, **Occupied**, and **Cleaning needed**, and indicates maintenance for the current day. Physical readiness and date-based bookability are different: a ready room can still have a future reservation or maintenance block. Currently, a cleaning flag conservatively excludes the room from availability for all requested dates until staff marks it ready.

The system does **not** automatically check guests out or mark rooms clean when a scheduled stay ends. For a checked-in guest without a recorded checkout, the room remains occupied; after the scheduled checkout date at noon Manila time, the overdue stay also blocks further availability offers. Staff must record departure and cleaning. Checked-in stays cannot be manually completed through the status dropdown or archived before departure; completed, checked-out stays cannot be reopened through a status change. Tent camping and open cottages do not receive numbered-room cleaning assignments.

### Accounts and permissions

- The public guest website does not require an account. Authorized personnel sign in at `/auth/login`.
- A new database receives an initial owner account with username `admin` and password `12345`. Change this default before sharing the site publicly; passwords are stored as hashes.
- The owner/admin can change the owner sign-in, create and remove staff accounts, edit AI information, manage room maintenance, and review reservation requests.
- Staff can review and update reservation requests, record guest check-in and checkout, mark cleaned rooms ready, and manage room maintenance. Staff cannot manage accounts or edit AI information.
- The administration settings, staff-registration controls, AI information, room maintenance, and room readiness sections use collapsible controls to keep the desk manageable. Owner-only controls remain restricted on the server.

### Public ratings and private feedback

This is a panel-requested refinement within the project's existing prototyping approach. The **Guest ratings** section is at the end of **Resort information**. The **Guest ratings and feedback** link under **Guest Help** opens Resort information and takes the visitor directly to the section. It shows a separate two-decimal average out of 5 and response count for **Resort experience** and **Website experience**. An empty category shows **No ratings yet.** The public database query returns only the category, average, and count of valid 1–5 submissions. Valid low ratings and criticism count on the same basis as other submissions.

**Give feedback** accepts one category per submission without a guest account. Website visitors can rate the website independently. Resort feedback is optional and requires the visitor to confirm they have visited. Visit confirmation is self-reported. Comments or suggestions are optional and private. The form explains visibility before submission, keeps the draft if validation fails, and displays a success or error pop-up.

**Owner desk → Guest feedback** shows individual responses after the server verifies an active owner account and its session security stamp. Staff and public visitors receive only the public aggregates. The feedback form prevents a duplicate click while a submission is being saved. It does not verify visits or prevent a visitor from deliberately submitting again, and it has no dedicated feedback CAPTCHA or rate limiter.

**Previous research evaluation** is displayed temporarily as a separate website agreement result: **3.64 out of 5 — Agree**, based on 50 prospective guests’ responses across 15 evaluated statements. This historical value is not entered as a guest rating, included in either average, or counted as a new response.

The refinement uses the existing `GuestFeedback` table and requires no schema change for PostgreSQL or SQLite. Existing submissions remain in their categories.

#### Feedback verification

- On the isolated SQLite preview, both public cards began with **No ratings yet.** Website ratings of 1 and 4 produced **2.50 out of 5** from 2 responses while the resort count stayed empty. A separate resort rating of 5 produced **5.00 out of 5** from 1 response. The historical 3.64 and its research sample remained separate.
- The preview showed error pop-ups for a missing rating and unconfirmed resort visit, preserved a draft comment after a validation error, and confirmed successful submissions. At a simulated 360-pixel viewport, both cards stacked without horizontal overflow and the form fit the viewport.
- The private test comment and inbox were absent from the signed-out page markup. The preview Admin inbox displayed the private comment and its 1/5 rating. An isolated in-memory SQLite service check denied individual records to anonymous users, Staff, and an Owner session with a stale security stamp, and allowed an active Owner session with the correct stamp.
- These are developer checks using disposable test data. This refinement has been verified on SQLite preview and has not been exercised against the production Neon database.

### AI guest assistant

- General resort and local-area questions are sent from the server to Gemini with the resort rules and current staff-managed AI information. The owner/admin can add, edit, and delete AI information from the staff desk; updates apply to new guest questions without a code change.
- The assistant is instructed to answer in the guest's language, including Filipino/Tagalog and Taglish, stay within resort and nearby-area topics, and avoid collecting personal information.
- Availability questions use a separate server-side, read-only lookup against the same room schedule used by reservations. The reply is built from the requested dates and aggregate room counts; Gemini receives none of these database values. The assistant has no database credentials or access to guest names, contact details, or reservation records. Availability replies do not submit, approve, or change reservations, and do not modify source code or database records.
- When a guest provides one date, availability is checked for one night starting on that date. For a multi-night stay, the guest should provide check-in and check-out dates. If dates are missing or ambiguous, the assistant asks for clarification. Current room-readiness questions can instead receive aggregate counts of occupied rooms, rooms needing cleaning, and rooms bookable for tonight without supplying a date.
- These availability/readiness replies use `IGuestAvailabilityLookup` implemented by `ReservationService`. They use the same booking, maintenance, cleaning, and overdue-stay rules as the reservation flow. They do not guarantee a booking or reveal guest information, and the assistant cannot perform check-in, checkout, cleaning, maintenance, or account actions.
- Availability answers are generated by the website's server and are not sent to Gemini. Other assistant questions do use Gemini, so do not enter personal or booking details. The free Gemini tier has usage limits and may use prompts to improve Google's products.

## Database configuration

The local development database is separate from the Render database. The database file is excluded from Git. On Render, set `DATABASE_URL` to the private Neon pooled connection URI; the app applies the provider-specific migrations in `Migrations/Postgres/`. Without `DATABASE_URL`, the app uses the SQLite connection configured for local development. Do not rely on a SQLite file in Render's ephemeral filesystem for persistent reservations.

Existing records are not copied automatically when changing databases. Any migration of real reservation or account data must be handled separately and securely. Never publish database connection strings, passwords, or API keys.

The `AddGuestStayLifecycle` migrations exist for SQLite and PostgreSQL. They add `NeedsCleaning` to `AccommodationUnits` (default `false`) and nullable `CheckedInAtUtc`/`CheckedOutAtUtc` columns to `Reservations`. They preserve existing reservations and original booking dates. Existing stays do not acquire actual arrival/departure timestamps automatically; personnel must record the appropriate actions.

The later `DeactivateNonRentableAirconRooms` migrations set `IsActive=false` for AC-05 and AC-06 in both database providers. They do not delete or reassign existing reservations. Any existing pending or approved assignment to either retired unit needs review before guest arrival; inactive units cannot pass the normal approval/check-in availability checks.

## Production and isolated testing

| Site | URL | Source branch | Database |
| --- | --- | --- | --- |
| Main website | https://rovensplacesystem.onrender.com/ | `master` | Neon PostgreSQL through the main service's `DATABASE_URL` |
| Testing website | https://rovensplace-preview.onrender.com/ | `codex/stay-flow-preview` | Temporary SQLite at `/tmp/rovensplace-preview.db`, with `PREVIEW_MODE=true` |

The preview displays **TEST PREVIEW**, sends a `noindex, nofollow` header, and intentionally refuses to start if both `PREVIEW_MODE=true` and a nonempty `DATABASE_URL` are configured. Do not copy the production environment group or Neon connection into the preview service. Preview records can disappear on restarts or redeployments. Preview requests and account changes are not copied to production. The preview was configured without a Gemini API key; local availability/readiness answers do not require one, while general Gemini answers require a separately configured key.

Publishing these features to `master` applies the additive PostgreSQL migration to the main Neon database on startup. It does not move the preview data or replace the production database. Production must keep preview mode off and retain its existing private database configuration.

## Notes for capstone chapters and system screenshots

- Describe guest access as a public website without registration, and personnel access as owner/admin and staff roles. They have distinct permissions rather than three kinds of signed-in accounts.
- Document the booking workflow separately from the actual guest stay: **Pending → Approved → Checked in → Checked out/Completed → Cleaning needed → Ready**. Checked-in/out timestamps describe the stay; cleaning readiness belongs to the assigned room. Declined and Cancelled are alternative reservation outcomes.
- Include screenshots of the guest reservation form, saved approval feedback, arrival/departure controls and recorded times, room readiness/cleaning table, maintenance controls, owner account/AI-information controls, and AI availability/readiness replies when describing those functions. Capture actual screens and omit personal details and credentials.
- SRP is reflected in separate services for reservations/availability (`ReservationService`), personnel accounts (`AccountService`), editable AI information (`AssistantKnowledgeService`), and guest inquiry handling (`GuestInquiryService`). Blazor components provide the UI, while EF Core models and migrations describe storage. `IGuestAvailabilityLookup` gives inquiry handling a read-only interface. Do not claim every SOLID principle or a specific design pattern is fully implemented without checking the relevant code.
- The project has been developed through iterative feature work and feedback. Describe Agile activities from the team's actual records; do not invent sprint dates, interviews, formal testing results, or sign-offs to match a sample thesis.
- These features remain part of an alpha build. Payment processing, automatic guest checkout, automatic cleaning completion, and unrestricted AI database access are not implemented.

### Repeatable guest-stay check

On the isolated testing site, submit a sample room request, approve it with **Confirm**, record check-in, then record checkout. Verify the original dates remain, actual timestamps appear, and the assigned room changes to **Cleaning needed**. Mark it ready and verify availability still respects other reservations and maintenance. An early-departure check should confirm that unused dates become available only after cleaning is completed. Do not create sample reservations in production unless explicitly intended.

## Alpha status and remaining work

This is an alpha build for review and evaluation, not a claim that every resort operation has been finalized. Before operational use, confirm current prices, room details, policies, directions, and contact information with the resort; verify the current deployed configuration and database; and complete end-to-end checks of guest requests, staff decisions, room availability, maintenance, accounts, and AI responses. Availability depends on the room inventory and reservation information stored in the active database, and it can change as requests arrive.

See `ASSET-SOURCES.md` for notes on supplied resort photographs and other website assets.
