/* ============================================================
   Service Request Tracker - SQL Server schema + seed data
   Safe to re-run: it drops and recreates the three tables.
   ============================================================ */

IF DB_ID(N'ServiceRequestTracker') IS NULL
    CREATE DATABASE ServiceRequestTracker;
GO

USE ServiceRequestTracker;
GO

/* ---------- Drop in reverse dependency order ---------- */
DROP TABLE IF EXISTS dbo.RequestStatusHistory;
DROP TABLE IF EXISTS dbo.ServiceRequests;
DROP TABLE IF EXISTS dbo.Categories;
GO

/* ---------- 1. Categories (lookup) ---------- */
CREATE TABLE dbo.Categories (
    CategoryId  INT IDENTITY(1,1) NOT NULL,
    Name        NVARCHAR(50)      NOT NULL,
    CONSTRAINT PK_Categories      PRIMARY KEY (CategoryId),
    CONSTRAINT UQ_Categories_Name UNIQUE (Name)
);
GO

/* ---------- 2. ServiceRequests (core tickets) ---------- */
CREATE TABLE dbo.ServiceRequests (
    RequestId       INT IDENTITY(1,1) NOT NULL,

    -- Reference code is computed by the database from the identity value
    -- (SR-0001, SR-0002 ...), so two requests can never get the same code.
    ReferenceCode   AS (
        'SR-' + CASE WHEN RequestId < 10000
                     THEN RIGHT('0000' + CAST(RequestId AS VARCHAR(10)), 4)
                     ELSE CAST(RequestId AS VARCHAR(10)) END
    ) PERSISTED,

    RequesterName   NVARCHAR(100)  NOT NULL,
    RequesterEmail  NVARCHAR(200)  NOT NULL,
    CategoryId      INT            NOT NULL,
    Title           NVARCHAR(150)  NOT NULL,
    Description     NVARCHAR(2000) NOT NULL,
    Priority        NVARCHAR(10)   NOT NULL,
    Status          NVARCHAR(20)   NOT NULL
        CONSTRAINT DF_ServiceRequests_Status DEFAULT N'Open',
    CreatedAt       DATETIME2(0)   NOT NULL
        CONSTRAINT DF_ServiceRequests_CreatedAt DEFAULT SYSUTCDATETIME(),
    UpdatedAt       DATETIME2(0)   NULL,

    CONSTRAINT PK_ServiceRequests PRIMARY KEY (RequestId),
    CONSTRAINT FK_ServiceRequests_Categories
        FOREIGN KEY (CategoryId) REFERENCES dbo.Categories (CategoryId),
    CONSTRAINT CK_ServiceRequests_Priority
        CHECK (Priority IN (N'Low', N'Medium', N'High')),
    CONSTRAINT CK_ServiceRequests_Status
        CHECK (Status IN (N'Open', N'In Progress', N'Resolved', N'Closed')),
    CONSTRAINT CK_ServiceRequests_TitleLength
        CHECK (LEN(LTRIM(RTRIM(Title))) >= 5),
    CONSTRAINT CK_ServiceRequests_EmailFormat
        CHECK (RequesterEmail LIKE N'%_@_%._%')
);
GO

CREATE UNIQUE INDEX UQ_ServiceRequests_ReferenceCode
    ON dbo.ServiceRequests (ReferenceCode);

-- Duplicate guardrail at database level: the same email + title cannot have
-- two tickets that are still Open or In Progress. (Default collation is
-- case-insensitive, so "Printer broken" and "printer BROKEN" also clash.)
CREATE UNIQUE INDEX UQ_ServiceRequests_OpenDuplicate
    ON dbo.ServiceRequests (RequesterEmail, Title)
    WHERE Status <> N'Resolved' AND Status <> N'Closed';

-- Indexes that support the list page (filter, sort, summary counts)
CREATE INDEX IX_ServiceRequests_Status     ON dbo.ServiceRequests (Status);
CREATE INDEX IX_ServiceRequests_CategoryId ON dbo.ServiceRequests (CategoryId);
CREATE INDEX IX_ServiceRequests_Priority   ON dbo.ServiceRequests (Priority);
CREATE INDEX IX_ServiceRequests_CreatedAt  ON dbo.ServiceRequests (CreatedAt DESC);
GO

/* ---------- 3. RequestStatusHistory (audit log) ---------- */
CREATE TABLE dbo.RequestStatusHistory (
    HistoryId   INT IDENTITY(1,1) NOT NULL,
    RequestId   INT               NOT NULL,
    OldStatus   NVARCHAR(20)      NULL,      -- NULL for the first "created" entry
    NewStatus   NVARCHAR(20)      NOT NULL,
    Note        NVARCHAR(500)     NULL,
    ChangedAt   DATETIME2(0)      NOT NULL
        CONSTRAINT DF_RequestStatusHistory_ChangedAt DEFAULT SYSUTCDATETIME(),

    CONSTRAINT PK_RequestStatusHistory PRIMARY KEY (HistoryId),
    CONSTRAINT FK_RequestStatusHistory_ServiceRequests
        FOREIGN KEY (RequestId) REFERENCES dbo.ServiceRequests (RequestId),
    CONSTRAINT CK_History_OldStatus
        CHECK (OldStatus IS NULL OR OldStatus IN (N'Open', N'In Progress', N'Resolved', N'Closed')),
    CONSTRAINT CK_History_NewStatus
        CHECK (NewStatus IN (N'Open', N'In Progress', N'Resolved', N'Closed')),
    -- A note is mandatory when moving to Resolved or Closed
    CONSTRAINT CK_History_NoteRequired
        CHECK (NewStatus NOT IN (N'Resolved', N'Closed')
               OR (Note IS NOT NULL AND LEN(LTRIM(RTRIM(Note))) > 0))
);
GO

CREATE INDEX IX_RequestStatusHistory_RequestId_ChangedAt
    ON dbo.RequestStatusHistory (RequestId, ChangedAt);
GO

/* ---------- Seed data ---------- */
INSERT INTO dbo.Categories (Name)
VALUES (N'Hardware'), (N'Software'), (N'Network'), (N'Other');
GO

DECLARE @now DATETIME2(0) = SYSUTCDATETIME();

INSERT INTO dbo.ServiceRequests
    (RequesterName, RequesterEmail, CategoryId, Title, Description, Priority, Status, CreatedAt, UpdatedAt)
VALUES
 (N'Nimal Perera',        N'nimal.perera@example.com',   1, N'Laptop will not power on',
  N'Laptop does not turn on even when connected to the charger.',            N'High',   N'Open',        DATEADD(HOUR,-20,@now),  NULL),
 (N'Kamala Silva',        N'kamala.silva@example.com',   2, N'Install Visual Studio license',
  N'Need Visual Studio Professional installed for the new project.',         N'Medium', N'In Progress', DATEADD(HOUR,-100,@now), DATEADD(HOUR,-80,@now)),
 (N'Sunil Fernando',      N'sunil.fernando@example.com', 3, N'Office WiFi keeps disconnecting',
  N'WiFi drops every 10 to 15 minutes on the second floor.',                 N'High',   N'In Progress', DATEADD(HOUR,-90,@now),  DATEADD(HOUR,-70,@now)),
 (N'Anushka Jayasuriya',  N'anushka.j@example.com',      2, N'Email client not syncing',
  N'New emails are not appearing in the desktop mail client.',               N'Medium', N'Resolved',    DATEADD(HOUR,-200,@now), DATEADD(HOUR,-150,@now)),
 (N'Ruwan Bandara',       N'ruwan.bandara@example.com',  1, N'Replace broken keyboard',
  N'Several keys on the keyboard have stopped working.',                     N'Low',    N'Closed',      DATEADD(HOUR,-300,@now), DATEADD(HOUR,-230,@now)),
 (N'Dilini Wickramasinghe', N'dilini.w@example.com',     4, N'Request access to shared drive',
  N'Please give me read and write access to the Finance shared drive.',      N'Low',    N'Open',        DATEADD(HOUR,-10,@now),  NULL),
 (N'Chamara Gunasekara',  N'chamara.g@example.com',      3, N'VPN connection fails from home',
  N'VPN client shows a timeout error when working remotely.',                N'High',   N'Resolved',    DATEADD(HOUR,-150,@now), DATEADD(HOUR,-100,@now)),
 (N'Tharushi Senanayake', N'tharushi.s@example.com',     1, N'Monitor flickering intermittently',
  N'External monitor flickers a few times every hour.',                      N'Medium', N'Open',        DATEADD(HOUR,-30,@now),  NULL),
 (N'Pradeep Rajapaksha',  N'pradeep.r@example.com',      2, N'Antivirus update error',
  N'Antivirus shows an update failed message at every startup.',             N'Medium', N'Closed',      DATEADD(HOUR,-250,@now), DATEADD(HOUR,-240,@now)),
 (N'Hasini Dissanayake',  N'hasini.d@example.com',       4, N'New employee workstation setup',
  N'Set up a workstation and accounts for a new joiner starting Monday.',    N'High',   N'In Progress', DATEADD(HOUR,-60,@now),  DATEADD(HOUR,-40,@now)),
 (N'Kasun Madushanka',    N'kasun.m@example.com',        3, N'Printer not reachable on network',
  N'Cannot print to the first floor printer since this morning.',            N'Low',    N'Open',        DATEADD(HOUR,-5,@now),   NULL),
 (N'Ishara Ranasinghe',   N'ishara.r@example.com',       2, N'Excel crashes when opening large files',
  N'Excel closes unexpectedly when opening workbooks over 50 MB.',           N'Medium', N'In Progress', DATEADD(HOUR,-120,@now), DATEADD(HOUR,-20,@now));

-- Every ticket gets a "created" entry, followed by its valid transitions
INSERT INTO dbo.RequestStatusHistory (RequestId, OldStatus, NewStatus, Note, ChangedAt)
VALUES
 (1,  NULL,          N'Open',        N'Request created', DATEADD(HOUR,-20,@now)),

 (2,  NULL,          N'Open',        N'Request created', DATEADD(HOUR,-100,@now)),
 (2,  N'Open',       N'In Progress', N'Assigned to desktop support team', DATEADD(HOUR,-80,@now)),

 (3,  NULL,          N'Open',        N'Request created', DATEADD(HOUR,-90,@now)),
 (3,  N'Open',       N'In Progress', N'Investigating access point logs', DATEADD(HOUR,-70,@now)),

 (4,  NULL,          N'Open',        N'Request created', DATEADD(HOUR,-200,@now)),
 (4,  N'Open',       N'In Progress', N'Checking mail profile settings', DATEADD(HOUR,-180,@now)),
 (4,  N'In Progress',N'Resolved',    N'Recreated the mail profile; sync is working again', DATEADD(HOUR,-150,@now)),

 (5,  NULL,          N'Open',        N'Request created', DATEADD(HOUR,-300,@now)),
 (5,  N'Open',       N'In Progress', N'Replacement keyboard ordered', DATEADD(HOUR,-280,@now)),
 (5,  N'In Progress',N'Resolved',    N'New keyboard delivered and installed', DATEADD(HOUR,-250,@now)),
 (5,  N'Resolved',   N'Closed',      N'Requester confirmed everything works', DATEADD(HOUR,-230,@now)),

 (6,  NULL,          N'Open',        N'Request created', DATEADD(HOUR,-10,@now)),

 (7,  NULL,          N'Open',        N'Request created', DATEADD(HOUR,-150,@now)),
 (7,  N'Open',       N'In Progress', N'Reviewing VPN configuration', DATEADD(HOUR,-130,@now)),
 (7,  N'In Progress',N'Resolved',    N'VPN client updated and profile reset', DATEADD(HOUR,-100,@now)),

 (8,  NULL,          N'Open',        N'Request created', DATEADD(HOUR,-30,@now)),

 (9,  NULL,          N'Open',        N'Request created', DATEADD(HOUR,-250,@now)),
 (9,  N'Open',       N'Closed',      N'Closed as a duplicate of an earlier ticket', DATEADD(HOUR,-240,@now)),

 (10, NULL,          N'Open',        N'Request created', DATEADD(HOUR,-60,@now)),
 (10, N'Open',       N'In Progress', N'Hardware and accounts are being prepared', DATEADD(HOUR,-40,@now)),

 (11, NULL,          N'Open',        N'Request created', DATEADD(HOUR,-5,@now)),

 (12, NULL,          N'Open',        N'Request created', DATEADD(HOUR,-120,@now)),
 (12, N'Open',       N'In Progress', N'Testing with sample files', DATEADD(HOUR,-100,@now)),
 (12, N'In Progress',N'Resolved',    N'Increased memory allocation for Excel', DATEADD(HOUR,-80,@now)),
 (12, N'Resolved',   N'In Progress', N'Issue returned after restart; reopened', DATEADD(HOUR,-20,@now));
GO