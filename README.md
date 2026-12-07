# MDMS Backend

Meter Data Management System

## Team 12

- Nikia Bhatia
- Abhirup Dandapat
- Aryan Rajan Patole

## Overview

MDMS is an electricity meter management application providing separate workspaces for customers, zone administrators and enterprise administrators.

This repository contains the ASP.NET Core backend for the React frontend.

## Technology Stack

- ASP.NET Core Web API (.NET 10)
- C#
- PostgreSQL
- Entity Framework Core
- JWT authentication
- ASP.NET Core PasswordHasher
- MailKit and Gmail SMTP
- CsvHelper
- PDFsharp and MigraDoc
- Swagger / OpenAPI

## Architecture

React → Controller → Service → Repository / Unit of Work → EF Core → PostgreSQL

Controllers expose HTTP endpoints. Services enforce business rules and authorization. Repositories provide reusable database operations. Unit of Work coordinates transactions, and DTOs define API request and response contracts.

## Features

- Authentication and role-based authorization
- Zone and customer data isolation
- User, zone and meter management
- Credentials and password reset emails
- Persistent profile and application settings
- Server-side filtering, sorting and pagination
- Validated CSV import and filtered exports
- Consumption reports and PDF generation
- Database-backed dashboard analytics
- Geographical zone analytics
- Notifications, alerts and audit logs

## Prerequisites

- .NET 10 SDK
- PostgreSQL
- Git
- Gmail SMTP credentials for email delivery

## Configuration

Sensitive configuration is stored in .NET User Secrets or environment variables. See `.env.example` for the configuration keys.

Required secrets include the PostgreSQL connection string, Base64-encoded JWT signing key containing at least 32 random bytes, SMTP email and app password, and a development seed password.

ASP.NET Core does not automatically load `.env` files.

## Database Setup

Create a PostgreSQL database named `mdms_db`.

From the repository root, configure the required User Secrets for `src/MDMS.Api/MDMS.Api.csproj`.

Run:

```powershell
dotnet restore MDMS.slnx
dotnet tool restore

$env:ASPNETCORE_ENVIRONMENT = "Development"

dotnet ef database update --project src/MDMS.Api/MDMS.Api.csproj --startup-project src/MDMS.Api/MDMS.Api.csproj
```

Initialize the development database:

```powershell
dotnet run --project src/MDMS.Api/MDMS.Api.csproj --no-launch-profile -- --seed
```

The seeder imports the original synthetic dataset from `SeedData/phase1-db.json` and generates hourly readings and account history. An already initialized database is not seeded again.

## Run the Backend

```powershell
dotnet build MDMS.slnx

dotnet run --project src/MDMS.Api/MDMS.Api.csproj --launch-profile http
```

API: http://localhost:5000/api

Swagger: http://localhost:5000/swagger

Database health: http://localhost:5000/api/health/database

## Demo Accounts

| Role       | Email                   |
| ---------- | ----------------------- |
| Enterprise | enterprise@mdms.example |
| Zone       | zone1@mdms.example      |
| Customer   | customer1@mdms.example  |

Initial passwords are configured through the development seed password. Existing accounts may have updated passwords.

The `.example` email addresses are synthetic accounts. Use a real email address when demonstrating SMTP delivery.

## Security

Passwords are hashed. JWT authentication and server-side authorization protect application resources. Sensitive configuration is excluded from version control. Password reset tokens expire and cannot be reused.

## Scope

Phase 2 uses synthetic historical readings. Live meter ingestion, payment processing, automatic bill calculation and automatic alert generation are outside the current scope.

## Frontend Repositories

.Net Razorpages- (https://github.com/nikitabhatia-esyasoft/MDMS-Frontend.git)
React- (https://github.com/nikitabhatia-esyasoft/MDMS.git)
