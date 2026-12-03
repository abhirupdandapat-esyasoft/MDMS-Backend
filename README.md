# MDMS Backend

Meter Data Management System — Phase 2

Developed by Team 12.

## Overview

This repository contains the independent ASP.NET Core Web API backend for the MDMS application. The existing React frontend is maintained in a separate repository.

The backend will provide database persistence, authentication, authorization, business logic, meter management, user management, reports and notification services.

## Technology Stack

- ASP.NET Core Web API (.NET 10)
- C#
- Swagger / OpenAPI
- PostgreSQL (planned)
- Entity Framework Core (planned)
- JWT Authentication (planned)
- Gmail SMTP with MailKit (planned)
- TextBee SMS Gateway (planned)

## Architecture

React Frontend → Controllers → Services → Repositories → Entity Framework Core → PostgreSQL

The backend follows a layered architecture with responsibilities separated across controllers, services and repositories.

## Prerequisites

- .NET 10 SDK
- Git
- PostgreSQL for subsequent development stages
- Node.js for running the separate frontend application

## Running the Backend

Execute the following commands from the repository root.

`dotnet restore MDMS.slnx`

`dotnet build MDMS.slnx`

`dotnet run --project src/MDMS.Api/MDMS.Api.csproj --launch-profile http`

## Local Development URLs

| Service               | URL                              |
| --------------------- | -------------------------------- |
| React frontend        | http://localhost:5173            |
| ASP.NET Core backend  | http://localhost:5000            |
| Swagger UI            | http://localhost:5000/swagger    |
| Health endpoint       | http://localhost:5000/api/health |
| Temporary JSON Server | http://localhost:3000            |

## Configuration and Security

Local sensitive configuration must be stored using .NET User Secrets or environment variables.

Database credentials, SMTP passwords, JWT signing keys and SMS API credentials must never be committed to GitHub.

The .env.example file documents environment variable names. It is not automatically loaded by ASP.NET Core.

## Current Development Status

Chunk 01 — Backend Foundation

- Independent backend repository
- ASP.NET Core Web API
- Controller-based routing
- Swagger documentation
- Development CORS configuration
- Dependency injection
- Health-check endpoint
- User Secrets initialization

The frontend continues using JSON Server until the database-backed APIs and authentication are implemented.

## Database Migrations and Demo Seeding

The database schema is managed through Entity Framework Core migrations.

### Apply Migrations

Run the following commands from the backend repository root:

```powershell
dotnet tool restore

$env:ASPNETCORE_ENVIRONMENT = "Development"

dotnet ef database update --project src/MDMS.Api/MDMS.Api.csproj --startup-project src/MDMS.Api/MDMS.Api.csproj
```

### Demo Data

The original synthetic Phase 1 dataset is available at:

`src/MDMS.Api/SeedData/phase1-db.json`

The database seeder imports zones, users, meters, bills, daily bill records, alerts, notifications, audit logs and settings.

It also generates hourly consumption readings, password hashes and user-status history.

Configure `Seed:DemoPassword` using .NET User Secrets before running the seeder. Use a development-only password of at least 12 characters.

### Execute Seeder

```powershell
dotnet run --project src/MDMS.Api/MDMS.Api.csproj --no-launch-profile -- --seed
```

The seeder is restricted to the Development environment and executes inside a database transaction. It skips an already initialized database.

The original dataset contains 4 zones, 53 users, 60 meters, 720 bills and 21,900 daily bill records. The seeder generates 525,600 historical hourly readings and additional recent simulated readings for active meters.

Account creation and deactivation dates and zone coordinates are synthetic demonstration additions.

### Security

Database credentials and demo passwords must not be committed to GitHub. Passwords are stored using ASP.NET Core PasswordHasher.

### Development Status

Chunk 03 — Database Migrations and Phase 1 Data Seeding.
Database schema, initial migration and development data seeding are implemented. Repository and service architecture will be implemented in Chunk 04.

## Backend Architecture

The application follows a layered architecture:

Controller -> Service -> Unit of Work
-> Repository -> EF Core -> PostgreSQL

The repository layer provides reusable database
operations and entity-specific queries.

The service layer handles business logic,
validation and DTO mapping.

The Unit of Work coordinates database changes
and explicit transactions using a shared DbContext.

Read-only queries use AsNoTracking by default.

API exceptions are converted into standardized
Problem Details responses by GlobalExceptionHandler.

## Architecture Verification

After applying migrations and seeding the
development database, execute:

dotnet run --project src/MDMS.Api/MDMS.Api.csproj --no-launch-profile -- --verify-architecture

Run in the Development environment.

The verifier checks repository queries, DTO
mapping, pagination, custom exceptions and
transaction rollback.

Chunk 04: Repository and Service Architecture.

## Read APIs

The API provides collection and individual record
endpoints for users, zones, meters, bills, billDays,
alerts, notifications, auditLogs and settings.

Collection requests support:

- Exact filtering
- ne, contains, gte, lte, gt and lt operators
- \_page and \_per_page pagination
- \_sort ascending and descending sorting

The response format is compatible with the
existing Phase 1 JSON Server API.

Page size is limited to 100 records.
Unpaginated collections are limited to 2000 records.

Read endpoints are restricted to local Development
requests until authentication and role-based
authorization are implemented.

Chunk 05: PostgreSQL-backed Read APIs.

## Authentication

MDMS uses JWT Bearer authentication with
ASP.NET Core Identity password hashing.

Configure the JWT signing key through
.NET User Secrets or environment variables.

Authentication endpoints:

POST /api/auth/login
GET /api/auth/me

Access tokens are signed using HS256 and
expire after 60 minutes by default.

Every authenticated request validates the
token signature, issuer, audience and lifetime.

The current account status, role and zone
assignment are also verified against PostgreSQL.

Login requests are limited to 10 requests
per IP address per minute.

Read APIs remain development-only and
enterprise-admin restricted until resource-level
authorization is implemented.

Chunk 06: JWT Authentication.

## Role-Based Authorization

MDMS supports three authenticated roles:

- Customer (user)
- Zone administrator (zone)
- Enterprise administrator (enterprise)

Authorization policies restrict administrative
endpoints according to the authenticated role.

ReadAccessScope applies database-level filtering
using the authenticated user's ID and zone ID.

Customers can access their own profiles, meters,
bills, readings and notifications.

Zone administrators can access customers, meters,
bills, readings and alerts within their assigned zone.

Enterprise administrators can access administrative
resources across all zones.

Personal notifications and user settings remain
restricted to their respective owners.

Authorization is applied before searching,
filtering, counting and pagination.

HTTP status codes:

- 401: Missing, invalid or expired authentication
- 403: Insufficient role permissions
- 404: Resource not found within authorized scope

Chunk 07: Role-Based Authorization and Data Isolation.

## Email Integration

MDMS uses Gmail SMTP through MailKit.

SMTP configuration:

- Host: smtp.gmail.com
- Port: 587
- Encryption: STARTTLS
- Authentication: Google App Password

The SMTP email address and app password are stored
using ASP.NET Core User Secrets during development.

Required secret keys:

- Smtp:Email
- Smtp:Password
- Smtp:TestRecipient

Never commit real SMTP credentials.

The IEmailService abstraction provides reusable
email delivery functionality.

EmailTemplates provides:

- Account credentials emails
- Password-reset emails
- SMTP verification emails

Delivery metadata is stored in PostgreSQL in the
notification_delivery_logs table.

Email bodies, passwords and reset tokens are not
stored in delivery logs.

### Test SMTP

Set ASPNETCORE_ENVIRONMENT to Development.

Run:

```powershell
dotnet run --project src/MDMS.Api/MDMS.Api.csproj --no-launch-profile -- --test-email
```

Check the recipient inbox and PostgreSQL delivery log.

SMTP acceptance does not guarantee inbox delivery.

Chunk 09: Gmail SMTP Integration.

## Password Recovery

The frontend provides real forgot-password and reset-password
pages connected to the ASP.NET Core backend.

Routes:

- /forgot-password
- /reset-password/:token

Forms use React Hook Form and display validation,
loading states and backend errors.

After a successful password reset, the existing
authentication session is cleared and the user is
redirected to Login.

No SMTP credentials or password-reset tokens are
stored in frontend storage.
