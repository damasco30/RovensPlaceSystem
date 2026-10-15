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

## Reservation desk features and limits

Reservation requests are saved with a **Pending** status. The staff desk loads saved requests and can update their status, archive or restore them, and permanently delete them after a confirmation step. Archived requests remain in the database.

The staff sign-in screen is still a visual prototype and does not verify an account. The current approval check is not yet unit-specific: assigning a particular room or kubo and checking date conflicts against individual units remain to be implemented. Rates, capacities, and policies also require confirmation from the resort.

Build and run the front end through the same .NET/Visual Studio toolchain. The Razor page uses C# event handlers; there is no project-authored JavaScript front end or JavaScript build step. Blazor loads its own runtime script to handle browser/server interactivity.

## Prototype-only functions and limits

The site also includes sample availability and scripted FAQ answers. It has no real account verification or AI service. The staff desk is not protected by authentication. Do not use it for real guest bookings. Unit-level availability, occupancy, rates, amenities, policies, booking rules, and payment handling must be confirmed and implemented before operational use.
