# MDMS Docker Deployment

## Architecture

MDMS runs as five Docker Compose services on a shared network:

- `mdms-web`: React application served by Nginx
- `mdms-api`: ASP.NET Core API
- `mdms-worker`: independent .NET command worker
- `postgres`: PostgreSQL database with persistent storage
- `rabbitmq`: RabbitMQ with persistent storage

The browser uses `http://localhost:8080`. Nginx proxies API and SignalR traffic to the API container. PostgreSQL and RabbitMQ are not published to the host; RabbitMQ Management is bound to loopback.

## Prerequisites

- Docker Desktop with the Linux container engine and Docker Compose
- `MDMS` and `MDMS-Backend` repositories in the same parent directory

## Configuration

Copy `.env.example` to `.env`. Set unique strong PostgreSQL and RabbitMQ passwords. Set `JWT_KEY` to Base64 encoding of at least 32 random bytes, and preserve the configured issuer and audience if existing tokens must remain valid. Add integration credentials only when enabling those integrations. The `.env` file is ignored by Git.

PowerShell can generate a JWT key with:

```powershell
[Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
```

## Start the application

```powershell
docker compose up --build -d --wait --wait-timeout 300
docker compose ps
```

Open the app at `http://localhost:8080` and RabbitMQ Management at `http://localhost:15672`.

## Database migrations and initial seeding

The API applies pending EF Core migrations before starting its HTTP server when `DatabaseInitialization:ApplyMigrationsOnStartup` is enabled. Compose enables this setting; normal local API startup leaves it disabled.

For a fresh demonstration database only, inspect the existing seeder first and then run:

```powershell
docker compose run --rm --no-deps -e ASPNETCORE_ENVIRONMENT=Development -e DOTNET_ENVIRONMENT=Development mdms-api --seed
```

Do not run the demonstration seeder against an existing or imported database unless its behavior has been reviewed.

## Health and logs

```powershell
docker compose ps
docker compose logs -f mdms-api mdms-worker
docker compose exec mdms-api curl -fsS http://127.0.0.1:8080/health/live
docker compose exec mdms-api curl -fsS http://127.0.0.1:8080/health/ready
```

## Persistence, backup, and restore

PostgreSQL and RabbitMQ use named volumes. `docker compose down` removes containers and the Compose network while keeping those volumes. Do not use `docker compose down -v` when data must remain.

Create a PostgreSQL custom-format backup:

```powershell
New-Item -ItemType Directory -Force backups
$Stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
docker compose exec -T postgres pg_dump -U mdms -d mdms -Fc -f /tmp/mdms-backup.dump
docker compose cp postgres:/tmp/mdms-backup.dump "./backups/mdms-$Stamp.dump"
docker compose exec postgres rm /tmp/mdms-backup.dump
```

Backups are ignored by Git. Restore into a separate database first and verify its records before changing application configuration; never overwrite the active database merely to test a backup.

```powershell
docker compose exec postgres createdb -U mdms mdms_restore_test
docker compose cp "./backups/mdms-$Stamp.dump" postgres:/tmp/mdms-restore.dump
docker compose exec -T postgres pg_restore -U mdms -d mdms_restore_test --no-owner --no-privileges --exit-on-error /tmp/mdms-restore.dump
docker compose exec postgres psql -U mdms -d mdms_restore_test -c 'SELECT COUNT(*) FROM users;'
docker compose exec postgres dropdb -U mdms mdms_restore_test
docker compose exec postgres rm /tmp/mdms-restore.dump
```

## Worker independence

The command worker can be stopped while the API and frontend remain available:

```powershell
docker compose stop mdms-worker
docker compose start mdms-worker
```

## External integrations and security

Razorpay Test Mode, Gmail SMTP, and TextBee configuration are passed through environment variables matching the existing API options. Notification dispatch and SMS remain disabled unless explicitly enabled. The local deployment binds published ports to loopback. Public deployment requires HTTPS, secure secret management, trusted proxy configuration, and additional production hardening.
