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

The app stores reservations in the local SQLite file `RovensPlace.db`. From this folder, apply the included database migrations with:

```powershell
dotnet ef database update
```

The database file is excluded from Git. Each computer or deployment creates its own database when the migrations are applied.

## AI guest inquiry setup

The guest assistant uses Google's Gemini API and follows the resort-topic rules in `Services/GuestInquiryService.cs`. Current staff-approved question-and-answer details are stored in the SQLite `AssistantKnowledgeEntries` table and included with each new inquiry. Staff can add, edit, and delete those details from the **AI information** section of the staff desk; changes apply to the next guest question without a code edit. The API key must stay private and must not be committed to Git.

For local development in PowerShell, set the key in the terminal before starting the app:

```powershell
$env:GEMINI_API_KEY = "your-key"
dotnet run
```

For the Render website, open the web service's **Environment** page, add `GEMINI_API_KEY` with the API key as its value, then save and deploy. The app reads the key from the environment; it is never sent to the browser.

The free Gemini API tier has usage limits, and Google may use prompts sent through that tier to improve its products. The assistant therefore tells users not to enter personal or booking details. Use fictional information during evaluations.

## Reservation desk features and limits

Reservation requests are saved with a **Pending** status. The staff desk loads saved requests and can update their status, archive or restore them, and permanently delete them after a confirmation step. Archived requests remain in the database.

The staff sign-in screen is still a visual prototype and does not verify an account. The AI information editor is therefore also publicly accessible in this prototype and must not be used with production information until authentication is added. The current approval check is not yet unit-specific: assigning a particular room or kubo and checking date conflicts against individual units remain to be implemented. Rates, capacities, and policies also require confirmation from the resort.

Build and run the front end through the same .NET/Visual Studio toolchain. The Razor page uses C# event handlers; there is no project-authored JavaScript front end or JavaScript build step. Blazor loads its own runtime script to handle browser/server interactivity.

## Prototype-only functions and limits

The site includes sample availability and an AI guest assistant that requires a Gemini API key. It has no real account verification. The staff desk is not protected by authentication. Do not use it for real guest bookings. Unit-level availability, occupancy, rates, amenities, policies, booking rules, and payment handling must be confirmed and implemented before operational use.
