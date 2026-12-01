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
