# MinuteLeftMeals

A full-stack ASP.NET Core MVC + EF Core application that connects buyers with local restaurants offering last‑minute meal deals. Buyers can discover nearby deals, filter by distance, sort by relevance, and place reservations; sellers can manage items, batches, orders, and view analytics.

## Project Overview

MinuteLeftMeals helps reduce food waste by enabling restaurants to list surplus meals nearing pickup windows at discounted prices. Buyers browse listings, reserve items, and pick them up during specified windows. Sellers manage their catalogs, items, batches, and monitor order activity.

## Features Implemented

Buyer side:
- Browse active food listings with images, discounts, pickup windows
- Filter by location (lat/lon) and distance; Sort by name, distance, or activity
- Seller directory with ratings and distance badges
- Cart and reservation flow (place orders, view history)
- Review and ratings

Seller side:
- Authentication for Seller accounts
- Manage Items (create, edit, upload images, delete with safety checks)
- Manage Batches tied to items; enforce constraints with active reservations
- Orders dashboard and recent reviews feed
- Profile editing (business name, email, phone)

Platform/Shared:
- ASP.NET Core Identity with Buyer/Seller roles
- SQLite via EF Core; automatic migrations on startup
- Animated, modern UI (Bootstrap, custom CSS/JS)

## Tech Stack
- ASP.NET Core 9 (MVC + Razor)
- Entity Framework Core (SQLite)
- Identity (ApplicationUser with roles)
- Bootstrap 5, Font Awesome
- ImageSharp for server-side image processing

## Setup Instructions

Prerequisites:
- .NET SDK 9.x
- Git

1. Clone the repository
- Create a new repo on GitHub (or use your group’s repo) and push this codebase, or clone your existing repo locally.

2. Configure secrets (do not commit real keys)
- The repo contains example keys in appsettings.json for local dev only. Replace these by using .NET User Secrets in development:

```
# Initialize user-secrets in the project directory
 dotnet user-secrets init

# Razorpay (set Enabled=false if you are not integrating payments in your demo)
 dotnet user-secrets set "Razorpay:Enabled" "false"
 dotnet user-secrets set "Razorpay:KeyId" "{{RAZORPAY_KEY_ID}}"
 dotnet user-secrets set "Razorpay:KeySecret" "{{RAZORPAY_KEY_SECRET}}"
```

3. Restore, build, and run
```
dotnet restore
dotnet build
dotnet run
```
The app runs at https://localhost:5208 or similar (check console output).

4. Database
- SQLite database file is created as MinuteLeftMeals.db.
- Migrations are applied automatically on startup. If you need to re‑create:
```
dotnet ef database update
```
## How to Run (Quick Start)
1. Run `dotnet run`
2. Open browser to the printed URL
3. Register a Seller account and add Items/Batches
4. In a separate browser session (or after logout), register a Buyer account
5. Browse Sellers and Listings, place a reservation, and view orders

## Team Members and Contributions

- Nishadh Markana – contributions: Backend
- Raj Nakum – contributions: Frontend
- Heet Golakiya – contributions: Authorization