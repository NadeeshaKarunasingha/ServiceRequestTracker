### A bug I ran into

EF Core: "entity type requires a primary key".
EF Core threw "entity type requires a primary key" because my key columns (`RequestId`, `HistoryId`) don't follow the default `Id` / `<ClassName>Id` naming convention. Fixed by configuring `HasKey` explicitly in `OnModelCreating`.# ServiceRequestTracker
Service Request Tracker (ASP.NET Core MVC + SQL)
