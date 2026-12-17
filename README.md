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

- [.NET SDK](https://dotnet.microsoft.com/download) (11.0)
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

**Status rules live in one place.** I stored the allowed transitions in a single dictionary in the service
instead of scattering `if` checks around, so the workflow is easy to read and change. The page only offers the
valid next statuses, but the service checks them again on the server, because a form can be edited in the
browser and hiding options is not enough. Closed has no allowed targets, so it becomes a final state without
any extra code.

**The duplicate check runs in two places.** The service checks for an open request with the same email and
title first, which lets me show a clear message on the form. That check alone is not safe: two identical
requests sent at the same moment can both pass it. So the database also has a unique filtered index on
(email, title) for Open and In Progress requests, and the service turns that index error into the same message.

**Filtering, sorting and paging happen in the database.** The list builds one query with optional `Where`
conditions and uses `Skip`/`Take`, so SQL Server returns only the 10 rows of the current page plus a count.
Loading every request into memory and filtering in C# would work with a small amount of sample data, but it would get slower as the data grows.

### Bugs I ran into

**EF Core: "entity type requires a primary key".**
EF Core threw this error because my key columns (`RequestId`, `HistoryId`) don't follow the default `Id` / `<ClassName>Id` naming convention. I fixed it by configuring `HasKey` explicitly in `OnModelCreating`.

**`sqlcmd` failing with a QUOTED_IDENTIFIER error.**
When I first ran the schema script, `CREATE TABLE` failed because `sqlcmd` runs with `QUOTED_IDENTIFIER OFF` by default, and my table has a computed column and a filtered index which need it ON. Adding the `-I` flag fixed it, and I documented it in the setup steps.

### What I would improve with more time

- **Authentication and roles.** Right now anyone can change a status. With more time I would add login, so
  requesters can only create and view their own requests and only staff can change statuses.
- **Unit tests.** The transition rules and the duplicate check are the core business logic, so I would cover
  them with automated tests instead of only testing them by hand.
- **Concurrency check.** If two staff members change the same request at the same time, the last save wins
  and the other change is lost silently. I would add a row version column so the second save is rejected.