# Makhabela Operations

A mobile-friendly, role-based web application that digitises funeral decoration job scheduling, vehicle mileage records, staff assignments and monthly invoicing for **Makhabela Concept**. The primary client is **Icebolethu Funeral Parlour**.

Built as a project for the **Samsung Innovation Internship**.

> The demonstration uses fictional names, locations and records. Do not enter personal details of real funeral families.

---

Why this project exists

Makhabela Concept received decoration assignments through handwritten notes, WhatsApp messages, photographs of vehicle odometers and Word or Excel files. That made it hard to:

- find historical job records
- verify the distances vehicles travelled
- coordinate several jobs and vehicles on the same day
- turn completed work into accurate monthly invoices

Makhabela Operations replaces that with one central system, so managers, drivers and decorators each work from the same, accurate records.

---

Features

Mileage tracking
- Drivers choose a job and a vehicle, then enter starting and ending odometer readings.
- A trip to a funeral and back is recorded as two trips (Outbound and Return).
- Distance and charge are calculated automatically, with a live preview before saving.
- Invalid readings are rejected:
  - ending reading not higher than the start
  - starting reading lower than the vehicle's last recorded reading
  - a single trip longer than 500 km
  - inactive vehicles
- A gap of more than 50 km since the vehicle's last reading is saved with a warning for the manager.
- The vehicle's current odometer updates after every saved trip.

Job management and assignments
- Managers create and edit decoration jobs with a unique job reference, funeral parlour, location, setup and collection dates, decoration type, fee, status and notes.
- Each job can be assigned a **driver** and one or more **decorators**.
- Statuses: Scheduled, In Progress, Completed, Cancelled.
- Drivers and decorators see only their own jobs on the **My Jobs** page.
- A decorator can confirm a job as complete, which records who confirmed it and when.

Monthly invoicing
- The manager picks a funeral parlour and billing month and reviews the completed, not-yet-invoiced jobs.
- Each invoice lists every job with distance, decoration fee, transport charge and total.
- Invoice lines keep a copy of the job figures, so an invoice never changes after it is created, and a job can only be billed once.
- Invoice status moves through **Draft, Sent, Paid**. Only drafts can be deleted.
- Invoices can be printed or saved as PDF from the browser.

 Users and security
- Managers create accounts and assign roles from the **Users** page.
- Public registration is disabled: users log in with assigned accounts only.
- Every manager page is protected by role-based authorisation, and forms use anti-forgery tokens.

 Dashboard
- Managers see total jobs, vehicles, trips, paid revenue, outstanding invoices, quick actions and recent trips.
- Drivers see their own trips and distance.
- The sidebar shows only the menu items each role may use, with a light and dark theme toggle.

---

Roles

| Role | Access |
|---|---|
| Manager | Dashboard, Vehicles, Funeral Jobs, Trip Management, Invoices, Users |
| Driver | Dashboard, My Jobs, and their own trips |
| Employee (decorator) | Dashboard and My Jobs, and can confirm completion of assigned jobs |

---

Business rules

| Rule | Value |
|---|---|
| Transportation rate | R3.60 per kilometre |
| Distance per trip | ending odometer minus starting odometer |
| Trip charge | distance multiplied by the rate, rounded to 2 decimals |
| Invoice total | decoration fees plus transportation charges for the included jobs |
| Invoiceable jobs | status **Completed**, billed once |
| Invoice number | `INV-YYYYMM-001` |
| Vehicles with trips | marked inactive instead of deleted, to keep mileage history |

---

Tech stack

- C# / ASP.NET Core MVC (.NET 8)** with Razor views
- Entity Framework Core** with **SQL Server** (code-first migrations)
- ASP.NET Core Identity** for authentication and roles
- Bootstrap and a custom responsive layout
- Visual Studio , Git and GitHub
- Hosting target: **MonsterASP.NET** (free plan) with an MSSQL database

---

 Project structure

```
MakhabeOperations
|-- Controllers/     Home, Vehicles, Jobs, Trips, Invoices, Users, MyJobs
|-- Data/            ApplicationDbContext and EF Core migrations
|-- Models/          Job, Trip, Vehicle, Invoice (and InvoiceLine)
|-- Views/           Razor pages for each controller, plus Shared layout
|-- wwwroot/         Static files
|-- appsettings.json Configuration (connection string)
|-- Program.cs       Startup, Identity, role and demo data seeding
```

 Data model

- Vehicle: name, registration number (unique), make, model, current odometer, active flag
- Job: job reference (unique), parlour, location, dates, type, fee, status, assigned driver and decorators, completion details
- Trip: job, vehicle, driver, trip type, date, starting and ending odometer, rate per km
- Invoice and **InvoiceLine**: monthly bill for a parlour and the jobs on it
- ASP.NET Core Identity tables for users and roles

A job has many trips, a trip belongs to one vehicle, and an invoice has many invoice lines.

---
Getting started

Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download)
- SQL Server or SQL Server LocalDB
- Visual Studio 2022 (optional, but recommended)

Run locally

1. Clone the repository:

   ```bash
   git clone https://github.com/lethudlomo17/MakhabeOperations.git
   cd MakhabeOperations
   ```

2. Open `appsettings.json` and set `ConnectionStrings:DefaultConnection` to your SQL Server instance.

3. Run the app:

   ```bash
   dotnet run
   ```

   Or press the green **https** button in Visual Studio.

4. On first start the app automatically:
   - applies the database migrations
   - creates the Manager, Driver and Employee roles
   - creates a demonstration manager account, `manager@makhabela.demo`
   - adds a sample job, `DEC-0001`

5. Log in as the manager and create Driver and Employee accounts on the **Users** page.

> **Security note:** the demo manager password is set in `Program.cs` for first-run convenience. Change it after your first login, and move it to configuration or a secret store before using the app with real data.

### Changing the database

If you change a model, create and apply a migration:

```bash
dotnet ef migrations add YourMigrationName
dotnet ef database update
```

---

## Try the full workflow

1. Manager:add a vehicle with a current odometer of `12000`, then create a job and assign a driver and a decorator.
2. Driver: open My Jobs, choose Record trip, and save an Outbound trip (12000 to 12045) and a Return trip (12045 to 12090). Expected result: 90 km and R324.00.
3. Driver: try invalid readings (end below start, start below the vehicle's last reading, a trip over 500 km) and confirm they are rejected.
4. Decorator: open My Jobs and choose Confirm job complete.
5. Manager: open Invoices, choose New invoice, pick the parlour and month. Expected total for a R3,200 job: R3,524.00. Mark it Sent, then Paid.
6. Manager: check the dashboard shows the paid revenue.

---

## Deployment

The app is deployed with Visual Studio Web Deploy to MonsterASP.NET:

1. Create a website and an MSSQL database in the hosting panel.
2. Download the website's publish profile.
3. In Visual Studio: right-click the project, Publish, Import Profile, then paste the database connection string under Show all settings > Databases > DefaultConnection.
4. Publish. The database tables, roles and demo data are created on first start.

Target address: `https://makhabela-ops.runasp.net`

---

Requirements status

| ID | Requirement | Status |
|---|---|---|
| FR01 | Users log in with assigned accounts | Done |
| FR02 | Managers create and edit decoration jobs | Done |
| FR03 | Managers assign employees and vehicles | Done |
| FR04 | Employees view their assigned jobs | Done |
| FR05 | Drivers enter trip odometer readings | Done |
| FR06 | Distance calculated per trip and per job | Done |
| FR07 | Managers review mileage records | Done |
| FR08 | Managers generate monthly billing summaries | Done |
| FR09 | Managers track invoice status | Done |
| FR10 | Decorators confirm completed jobs | Done |
| FR11 | Employees upload completion photographs | Planned (optional) |
| FR12 | Live vehicle GPS positions | Future |

---
 Known limitations and roadmap

- Completion and odometer photographs are not stored yet.
- Live GPS tracking is a future feature.
- The Reports and Settings menu items are placeholders.
- There is no email-based password reset yet.
- Odometer readings and fees are whole numbers, to avoid regional decimal-separator problems.
- Funeral parlours are typed on each job, not managed as a separate list with their own rates.
- Planned: mileage reports, Excel export, and managed parlours with their own rates.

---

Author

Built by Lethukuthula([@lethudlomo17](https://github.com/lethudlomo17)) as part of the Samsung Innovation Internship, November 2026.
