# Service Request Tracker

A small internal IT helpdesk portal. Users submit service requests, and staff can search, filter and manage them through a structured status workflow with a full audit trail.

Built with ASP.NET Core MVC (C#), Entity Framework Core and SQL Server.

## Features

- Create a request with server-side validation (required fields, email format, title of at least 5 characters)
- Duplicate guard: the same requester email and title cannot be open twice (Open or In Progress)
- Automatic reference codes (`SR-0001`, `SR-0002`, ...) and default status `Open`
- Request list with search (title, reference code, requester name), combined filters (status, category, priority), sorting (newest, oldest, priority) and pagination (10 per page)
- Summary bar with live counts per status, and an empty-state message
- Details page with the full status history (timestamp, previous and new status, note)
- Enforced status workflow, with a mandatory note for Resolved and Closed

## Architecture & Tech Stack

| Layer | Technology |
|---|---|
| UI | Razor views (HTML5, CSS3, Bootstrap, jQuery validation) |
| Web | ASP.NET Core MVC controllers |
| Business logic | Service layer (`ServiceRequestService`) |
| Data access | Entity Framework Core (`AppDbContext`) |
| Database | SQL Server (Express) |

```
Browser  ->  Controller  ->  Service  ->  DbContext (EF Core)  ->  SQL Server
 (Razor        (HTTP,         (validation,   (parameterized          (3 tables,
  views)        routing)       duplicate      queries)                constraints,
                               check,                                 indexes)
                               workflow)
```

- **Controllers** (`Controllers/RequestsController.cs`) only handle HTTP: read the request, call the service and choose the view.
- **Services** (`Services/`) hold all business rules: the duplicate check, the allowed status transitions, the mandatory note and the history entries.
- **Data** (`Data/AppDbContext.cs`) maps the entities to the tables. All queries go through EF Core, so they are parameterized and no SQL is built from strings.
- **Models / ViewModels** separate the database entities from what the forms and pages need.

### Database

Three related tables (see `sql/schema.sql`):

- `Categories`: lookup table of request categories
- `ServiceRequests`: the tickets (foreign key to `Categories`), with a computed reference code
- `RequestStatusHistory`: audit log of every status change (foreign key to `ServiceRequests`)

The script also creates CHECK constraints (allowed priority and status values, minimum title length, email format, note required for Resolved/Closed), a unique filtered index for the duplicate guard, and indexes for the list page.

## Setup & Run Instructions

### Prerequisites

- [.NET SDK](https://dotnet.microsoft.com/download) (X.0)
- SQL Server (this project was developed with SQL Server 2022 Express, instance `.\SQLEXPRESS`)
- `sqlcmd` command-line tool
- Git

### 1. Clone the repository

```bash
git clone https://github.com/NadeeshaKarunasingha/ServiceRequestTracker.git
cd ServiceRequestTracker
```

### 2. Create the database

Run the script from the repository root. It creates the `ServiceRequestTracker` database, the tables, constraints, indexes and sample data. It is safe to run again (it drops and recreates the three tables).

```bash
sqlcmd -S .\SQLEXPRESS -E -C -I -i sql\schema.sql
```

- `-E` uses Windows authentication
- `-C` trusts the local server certificate
- `-I` is required: the script uses a computed column and a filtered index, which need `QUOTED_IDENTIFIER` to be ON (it is OFF by default in `sqlcmd`)

If your SQL Server instance has a different name, replace `.\SQLEXPRESS`.

### 3. Configure the connection string

Edit `src/ServiceRequestTracker.Web/appsettings.json`:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=.\\SQLEXPRESS;Database=ServiceRequestTracker;Trusted_Connection=True;TrustServerCertificate=True;"
}
```

Change `Server=` if your instance has a different name.

### 4. Run the application

```bash
dotnet run --project src/ServiceRequestTracker.Web
```

Open the URL shown in the console (by default `http://localhost:5231`).

## Status workflow

| From | Allowed next status |
|---|---|
| Open | In Progress, Closed |
| In Progress | Resolved, Open |
| Resolved | Closed, In Progress (reopen) |
| Closed | none (final state) |

A note is required when moving a request to Resolved or Closed.

## Design & Trade-off Notes

### Technical decisions

[Write 2 or 3 decisions in your own words. See the prompts below.]

### A bug I ran into

**EF Core: "entity type requires a primary key".**
EF Core threw this error because my key columns (`RequestId`, `HistoryId`) don't follow the default `Id` / `<ClassName>Id` naming convention. I fixed it by configuring `HasKey` explicitly in `OnModelCreating`.

[Optionally add the `sqlcmd` `-I` flag problem from the Setup section here as a second challenge.]

### What I would improve with more time

[Write 2 or 3 points in your own words. See the prompts below.]