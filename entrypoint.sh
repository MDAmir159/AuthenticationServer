#!/bin/sh
set -e

echo "Starting Authentication Server..."

# Wait for database to be ready
echo "Waiting for PostgreSQL to be ready..."
until PGPASSWORD=$POSTGRES_PASSWORD psql -h "authserver_postgres" -U "$POSTGRES_USER" -d "$POSTGRES_DB" -c '\q'; do
  >&2 echo "PostgreSQL is unavailable - sleeping"
  sleep 1
done

>&2 echo "PostgreSQL is up - executing command"

# Run database migrations
echo "Running database migrations..."
cd /app
dotnet AuthenticationServer.Api.dll --migrate-database

echo "Starting application..."
exec "$@"