# Roven's Place Capstone Prototype

A simplified Blazor Web App for the capstone project **Web-Based Resort Reservation and Management System with AI-Assisted Guest Inquiry for Roven's Place Resort**.

## Open and run in Visual Studio

Open `RovensPlaceSystem.csproj` in Visual Studio with the **ASP.NET and web development** workload installed, then press F5.

Or, from this folder, run:

```powershell
dotnet run
```

## How the prototype is organized

- `Program.cs` configures and starts ASP.NET Core and Blazor Server interactivity.
- `Components/Pages/Home.razor` contains the simple page markup and C# event handlers/state in one file.
- `Models/` defines the database records; `Data/RovensPlaceDbContext.cs` maps them to SQLite tables.
- `Services/ReservationService.cs` saves, loads, updates, archives, restores, and deletes reservation records.
- `Migrations/` contains the Entity Framework Core database changes.
- `wwwroot/app.css` contains the page styling; CSS is served by the app and does not need a separate compiler.
- `wwwroot/images/` contains the resort photos supplied for the project.

## SQLite database

The app uses SQLite in the local file `RovensPlace.db` for local development. The local development database is separate from the Render deployment database. Render uses Neon PostgreSQL when `DATABASE_URL` is set; do not rely on a SQLite file in Render's ephemeral filesystem for persistent data. From this folder, apply the included SQLite migrations with:

```powershell
dotnet ef database update
```

The database file is excluded from Git. Each computer or deployment creates its own database when the migrations are applied. Do not use the current Render SQLite database as the permanent store for real reservations.

## Neon PostgreSQL for Render

The app supports Neon PostgreSQL for deployment while continuing to use SQLite for local development. Set the Neon pooled connection URI as the Render environment variable `DATABASE_URL`; keep it private and never commit it. When `DATABASE_URL` is present, the app uses the PostgreSQL EF provider and applies the provider-specific migrations in `Migrations/Postgres/`. Without it, the app keeps using the local SQLite connection and migrations.

The first Neon database startup creates the schema, catalog/AI sample rows, and the initial `admin` / `12345` owner account. Existing SQLite or Render reservation/account records are not copied automatically; export/import those separately if they need to be retained. Neon connection details should use the Singapore project and pooled endpoint for this Render-hosted app.

## AI guest inquiry setup

The guest assistant uses Google's Gemini API and follows the resort-topic rules in `Services/GuestInquiryService.cs`. Current staff-approved question-and-answer details are stored in the active database (`AssistantKnowledgeEntries`) and included with each new inquiry. The guest assistant is instructed to answer in the same language as the guest, including Filipino/Tagalog and Taglish. The owner can add, edit, and delete those details from the **AI information** section of the staff desk; changes apply to the next guest question without a code edit. The API key must stay private and must not be committed to Git.

For local development in PowerShell, set the key in the terminal before starting the app:

```powershell
$env:GEMINI_API_KEY = "your-key"
dotnet run
```

For the Render website, open the web service's **Environment** page, add `GEMINI_API_KEY` with the API key as its value, then save and deploy. The app reads the key from the environment; it is never sent to the browser.

The free Gemini API tier has usage limits, and Google may use prompts sent through that tier to improve its products. The assistant therefore tells users not to enter personal or booking details. Use fictional information during evaluations.

## Reservation desk features and limits

### Sign-in and roles

The guest website remains public. Authorized personnel sign in at `/auth/login`. On a new database, the app creates the initial owner/admin account `admin` with password `12345`. Change this immediately from the **Account settings** panel in the owner desk, especially before sharing the public website. The app stores a password hash, not the password itself.

Only the owner/admin can change the admin login or register staff accounts. Staff accounts require a username and password of at least 8 characters. Owner/admin can manage reservation records, permanently delete a reservation, and add, edit, or delete AI information. Staff can review requests, update reservation status, and archive or restore requests. Guests can use the public site without an account. Changing the admin login invalidates existing sessions and requires signing in again.

Accounts are stored in the app database. The Render deployment uses Neon PostgreSQL when `DATABASE_URL` is configured; local development continues to use SQLite. Do not treat the demo `admin` / `12345` credential as safe for long-term public use, and change the initial password before sharing the site publicly.

Reservation requests are saved with a **Pending** status. Archived requests remain in the database. The current approval check is not yet unit-specific: assigning a particular room or kubo and checking date conflicts against individual units remain to be implemented. Rates, capacities, and policies also require confirmation from the resort.

Build and run the front end through the same .NET/Visual Studio toolchain. The Razor page uses C# event handlers; there is no project-authored JavaScript front end or JavaScript build step. Blazor loads its own runtime script to handle browser/server interactivity.

## Prototype-only functions and limits

The site includes sample availability and an AI guest assistant that requires a Gemini API key. Authentication now protects staff-only actions, but persistent hosting storage, unit-level availability, occupancy, rates, amenities, policies, booking rules, and payment handling still need to be confirmed and implemented before operational use.
