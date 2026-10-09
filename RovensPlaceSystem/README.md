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
- `wwwroot/app.css` contains the page styling; CSS is served by the app and does not need a separate compiler.
- `wwwroot/images/` contains the resort photos supplied for the project.

Build and run the front end through the same .NET/Visual Studio toolchain. The Razor page uses C# event handlers; there is no project-authored JavaScript front end or JavaScript build step. Blazor loads its own runtime script to handle browser/server interactivity.

## Prototype-only functions and limits

The page demonstrates sample availability, guest reservation requests, a staff desk, a visual-only staff sign-in screen, and scripted FAQ answers. Reservation examples live in the current Blazor page session; there is no SQL database, shared reservation store, account verification, or real AI service. Do not enter real guest or payment data. The staff demo is not protected. The bookable unit mapping, occupancy, rates, amenities, policies, booking rules, and payment handling must be confirmed by resort staff before operational use.
