# Roven's Place Resort System — Alpha

This repository contains the alpha build of the **Web-Based Resort Reservation and Management System with AI-Assisted Guest Inquiry for Roven's Place Resort**. It is a web application for public resort information, reservation requests, staff reservation handling, and guest questions.

See the [capstone team](../README.md#capstone-team) on the repository's main page.

**Implementation reference updated: 22 November 2026.** Chapter-writing chats should use this README together with the current source code when describing implemented features. Keep the school's prescribed chapter structure and formatting. A working feature or a developer check does not establish survey results, client acceptance, or production readiness; describe those only from the actual research records.

UI changes for preview review: the **Request this stay** buttons use the existing solid green primary-button style, and password visibility controls use eye icons on sign-in and account-management forms. These visual changes do not change reservations, credentials, permissions, or the database schema. Publishing these UI changes to the main website requires the user's explicit approval.

## Technology and deployment

- ASP.NET Core and Blazor Server (.NET 10) provide the web application and interactive pages.
- Entity Framework Core manages the database models and migrations.
- Local development uses SQLite (`RovensPlace.db`).
- The Render deployment uses Neon PostgreSQL when the `DATABASE_URL` environment variable is configured. Render builds from the GitHub `master` branch.
- Groq answers general resort and nearby-area questions using `openai/gpt-oss-20b`. The server reads the API key from `GROQ_API_KEY`. Set it in the web service's environment variables and keep the value out of Git and browser code.

Open `RovensPlaceSystem.csproj` in Visual Studio with the **ASP.NET and web development** workload and press F5, or run `dotnet run` from this directory. To create or update the local SQLite schema, run `dotnet ef database update`.

## Current alpha features

### Public website and reservations

- Guests can browse resort information, accommodation options, and photos while signed out. The home page explains how to sign in and request a stay.
- The **Find us** card near the top of **Resort information** displays the resort address and opens the same Google Maps destination as the footer link.
- Requests begin as **Pending** and are not confirmed until resort staff approves them.
- Date-based room availability uses the numbered inventory for Single Fan Kubos, Twin Fan Kubos, and Air-Conditioned Rooms. Capacity checks can recommend multiple units when one unit cannot accommodate the guest group.
- Only **four Air-Conditioned Rooms are rentable: AC-01 through AC-04**, each for up to 10 guests at ₱5,000 per day. AC-05 and AC-06 are inactive and excluded from room offers, automated assignments, maintenance selection, readiness counts, and AI availability. They remain stored to preserve historical reservation links. The website and AI must not offer the other rooms or speculate about their private use.
- Availability checks account for overlapping pending and approved reservations, active room maintenance notices, rooms needing cleaning, and checked-in guests whose checkout is overdue. Staff and the owner/admin can add or remove maintenance notices.
- The guest Reservations tab has two steps. **Choose a stay** puts dates, guest count, short accommodation descriptions, and published rates together. **Request this stay** opens **Review & send**, which shows the selected accommodation, dates, guest count, and listed rate beside the contact form. Guests can select their sign-up name as a suggestion or enter a different name for the request. **Back to accommodations** keeps the selected dates and group size.
- The room-capacity pop-up supports **Close ×**, Escape, and **Choose another stay**. When two rooms can fit the group, **Request two rooms** opens the review step with both rooms shown in the summary.
- Guests can leave a phone number or Messenger contact as an optional backup for staff follow-up. The request form shows the verified email that will receive the request number and booking details after approval. After submission, guests see a confirmation pop-up and a **Request sent for review** screen. Internal room assignments support availability and staff operations.
- **Resort information** opens with a beach photo and shortcuts to directions, accommodations, photos, and guest ratings. The **Find us** card groups the address, contact links, and Google Maps directions. Stay cards use the published rates, and the full gallery is under **More resort and room photos**.
- Resort information photos open in a viewer that fills most of the screen, with **+ / −** zoom controls in 50% steps, **Fit**, and **Close ×**. There is no application-imposed upper zoom limit; zoom-out stops at the fitted size (100%). Clicking the enlarged photo toggles between fitted and 200%; zoomed images can be inspected with scrolling or dragging horizontally and vertically using a mouse or a finger. Panning applies in directions where the zoomed image extends beyond the viewing area. Resizing responds to the outer viewing area rather than scrollbar changes to avoid shaking during zoom. Escape and a click outside the viewer also close it. Password fields provide Show/Hide controls on sign-in and account-management forms.
- Tent camping and open cottages are not part of the numbered room inventory used for automated room assignments.
- Staff can review requests, confirm a selected status, and archive or restore past and closed requests. Approved stays remain on the active desk through their booked dates, and checked-in stays remain there until checkout. A previously archived upcoming booking still holds its rooms and can be restored for check-in.

### Admin and Staff desks

- Both desks open to **Reservations**. The sidebar gives direct access to **Room readiness** and **Maintenance** and highlights the current section. On narrow screens, navigation sits above the selected section.
- Reservation rows display the request number and saved status. **Review request** and **View request** open a details panel. Use **Close details** or Escape to return to the same list.
- A pending request whose checkout date has arrived in Manila time appears as **Expired** in **Past requests**. Staff can archive it, and the server blocks approval and its associated approval email. The original request and dates stay in the history.
- The Admin desk also has **Accounts & recovery**, **Manage prices**, **Monthly income**, **Guest feedback**, and **AI information**. In Accounts & recovery, the owner can see whether staff accounts have a verified recovery email. Verified addresses are masked in the desk.

### Guest arrival, departure, and room readiness

Both **owner/admin and staff** can use the following workflow in the reservation desk:

1. Approve a pending request by selecting **Approved** and clicking **Confirm**. Selecting a status alone does not save it. Saved status badges, feedback, and a disabled Confirm button distinguish saved decisions from unsaved changes.
2. Click **Check in guest** and confirm the action when the guest arrives. The server checks the approved reservation, booking dates, assigned rooms, and room readiness before saving the actual arrival time.
3. Click **Check out guest** and confirm the action when the guest leaves. The server records the actual departure time, changes the reservation to **Completed**, and marks its assigned rooms **Cleaning needed**.
4. After cleaning, open **Room readiness**, click **Mark ready**, and confirm. The room can then be offered again subject to other reservations and maintenance.

The original `CheckInDate` and `CheckOutDate` remain unchanged for booking history. Actual arrival and departure are stored separately as nullable UTC timestamps, `CheckedInAtUtc` and `CheckedOutAtUtc`, and displayed in Manila time. An early checkout completes the booking and releases its unused dates only after the assigned rooms are marked ready; other bookings and maintenance still apply.

The room readiness table distinguishes **Ready**, **Occupied**, and **Cleaning needed**, and indicates maintenance for the current day. Physical readiness and date-based bookability are different: a ready room can still have a future reservation or maintenance block. Currently, a cleaning flag conservatively excludes the room from availability for all requested dates until staff marks it ready.

The system does **not** automatically check guests out or mark rooms clean when a scheduled stay ends. For a checked-in guest without a recorded checkout, the room remains occupied; after the scheduled checkout date at noon Manila time, the overdue stay also blocks further availability offers. Staff must record departure and cleaning. Checked-in stays cannot be manually completed through the status dropdown or archived before departure; completed, checked-out stays cannot be reopened through a status change. Tent camping and open cottages do not receive numbered-room cleaning assignments.

### Accounts and permissions

- The guest **Reservations** tab requires a verified guest email session for availability checks and submissions. Staff and Admin use their separate desk login at `/auth/login`. The guest and staff sessions can coexist and each has its own sign-out control.
- Guests sign up with a name and email. Sign-up and sign-in each use a six-digit email code. A code expires after ten minutes, can be used once, and allows up to five incorrect guesses. Guests can request at most three codes per email address in a 30-minute window, with one minute between sends.
- Checkout completes the reservation and keeps the guest account active. The sign-up form links returning guests to sign in. If they sign up again with the same email, the site verifies their code, signs them into the existing account, and explains that they can use **Guest sign in** next time.
- The reservation form is restored after sign-in from a protected draft in the current browser tab. The server connects submitted requests to the signed-in guest, blocks duplicate active requests for the same accommodation and dates, and permits up to three requests per guest account in 24 hours. Existing reservation history can still be read without a guest account link.
- For real email delivery, set `BREVO_API_KEY` and `GUEST_EMAIL_FROM` to a key and a verified sender address managed by the team. Guests see **Roven's Place Resort Reservations** as the sender. On the isolated preview, use an `example.com` address to try the full flow with the generated code displayed on the verification page. This demo mode sends no external email.
- A guest with a verified email receives an approval email when Staff or Admin approves their request. It includes the request number, accommodation type, guest count, stay dates, and resort contact numbers. The desk shows the email status separately from the reservation status. Staff can retry a rejected send. If delivery could not be confirmed, check Brevo before contacting the guest to avoid a duplicate message. Preview requests from `example.com` record a simulated approval email.
- Staff can open **My recovery email** from the sidebar. Admin can choose **Accounts & recovery**, then **Manage recovery emails**. Requesting a verification link requires the current password. If the browser is signed out or using another account, the link opens **Sign in and verify email** for the account that requested it. If already signed in to the matching account, select **Verify recovery email** and sign in again. Admin can check the result with **Refresh statuses** in the staff list.
- **Forgot password?** asks for the username and verified recovery address. Recovery links expire after 15 minutes. Resetting a password ends that account’s existing sessions. The owner can clear an old staff recovery address so the staff member can verify a replacement. In preview, use an `example.com` address and request the demo reset link while still signed in to that same test account.
- Staff and Admin password sign-in allows eight attempts per username in a five-minute window, including sign-in from a recovery verification link. A separate service-wide limit also applies. The counters are in memory and start fresh after a service restart.
- A new database receives an initial owner account with username `admin` and password `12345`. Change this default before sharing the site publicly; passwords are stored as hashes.
- The owner/admin can change the owner sign-in, create and remove staff accounts, edit AI information, manage room maintenance, and review reservation requests.
- Staff can review and update reservation requests, record guest check-in and checkout, mark cleaned rooms ready, and manage room maintenance. Staff cannot manage accounts or edit AI information.
- Desk tools are available from the sidebar, and owner-only records and actions are restricted on the server.

### Public ratings and private feedback

This is a panel-requested refinement within the project's existing prototyping approach. The **Guest ratings** section is at the end of **Resort information**. The **Guest ratings and feedback** link under **Guest Help** opens Resort information and takes the visitor directly to the section. It shows a separate two-decimal average out of 5 and response count for **Resort experience** and **Website experience**. An empty category shows **No ratings yet.** The public database query returns only the category, average, and count of valid 1–5 submissions. Valid low ratings and criticism count on the same basis as other submissions.

**Give feedback** accepts one category per submission without a guest account. Website visitors can rate the website independently. Resort feedback is optional and requires the visitor to confirm they have visited. Visit confirmation is self-reported. Comments or suggestions are optional and private. The form explains visibility before submission, keeps the draft if validation fails, and displays a success or error pop-up.

**Owner desk → Guest feedback** shows individual responses after the server verifies an active owner account and its session security stamp. Staff and public visitors receive only the public aggregates. The server allows one valid feedback submission attempt per category in 15 minutes for a verified guest account or an anonymous browser session. Anonymous visitors use a protected, first-party session cookie. The feedback endpoint also has a service-wide limit. These limits restart with the service, and an anonymous visitor can start a new browser session. Resort visits are self-reported.

The refinement uses the existing `GuestFeedback` table and requires no schema change for PostgreSQL or SQLite. Existing submissions remain in their categories.

#### Feedback verification

- On the isolated SQLite preview, both public cards began with **No ratings yet.** Website ratings of 1 and 4 produced **2.50 out of 5** from 2 responses while the resort count stayed empty. A separate resort rating of 5 produced **5.00 out of 5** from 1 response.
- The preview showed error pop-ups for a missing rating and unconfirmed resort visit, preserved a draft comment after a validation error, and confirmed successful submissions. At a simulated 360-pixel viewport, both cards stacked without horizontal overflow and the form fit the viewport.
- The private test comment and inbox were absent from the signed-out page markup. The preview Admin inbox displayed the private comment and its 1/5 rating. An isolated in-memory SQLite service check denied individual records to anonymous users, Staff, and an Owner session with a stale security stamp, and allowed an active Owner session with the correct stamp.
- These are developer checks using disposable test data. This refinement has been verified on SQLite preview and has not been exercised against the production Neon database.

### AI guest assistant

- The server sends general resort and local-area questions to Groq with the resort rules, published rates, and current staff-managed AI information. The owner/admin can manage that information from the staff desk, and edits are used the next time a guest asks a question.
- The assistant is instructed to answer in the guest's language, including Filipino/Tagalog and Taglish, stay within resort and nearby-area topics, and avoid collecting personal information.
- Availability questions use a server-side, read-only lookup against the same room schedule used by reservations. The website builds these replies from the requested dates and aggregate room counts. The Groq request excludes those database values, guest and reservation records, and database credentials.
- When a guest provides one date, availability is checked for one night starting on that date. For a multi-night stay, the guest should provide check-in and check-out dates. If dates are missing or ambiguous, the assistant asks for clarification. Current room-readiness questions can instead receive aggregate counts of occupied rooms, rooms needing cleaning, and rooms bookable for tonight without supplying a date.
- These availability/readiness replies use `IGuestAvailabilityLookup` implemented by `ReservationService`. They use the same booking, maintenance, cleaning, and overdue-stay rules as the reservation flow. They do not guarantee a booking or reveal guest information, and the assistant cannot perform check-in, checkout, cleaning, maintenance, or account actions.
- Avoid entering personal or booking details in the chat. Groq's free plan has usage limits. The assistant shows a retry message when Groq reports too many requests.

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

The preview displays **TEST PREVIEW**, sends a `noindex, nofollow` header, and intentionally refuses to start if both `PREVIEW_MODE=true` and a nonempty `DATABASE_URL` are configured. Keep the preview on its separate SQLite database. Preview records can disappear on restarts or redeployments. For live AI testing, configure a separate preview key as `GROQ_API_KEY` on the preview service. Availability and readiness answers also work on a preview without this key.

Publishing these features to `master` applies the additive PostgreSQL migration to the main Neon database on startup. It does not move the preview data or replace the production database. Production must keep preview mode off and retain its existing private database configuration.

## Notes for capstone chapters and system screenshots

- Describe public resort browsing, verified guest sign-in for the Reservations page, and separate staff and owner/admin permissions.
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
