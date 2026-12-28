#!/bin/bash
# Runs once, when the database is first created.
# The app connects as app_user, which cannot bypass row-level security or change tables.
set -e
psql -v ON_ERROR_STOP=1 -v app_password="$APP_DB_PASSWORD" \
  --username "$POSTGRES_USER" --dbname "$POSTGRES_DB" <<'SQL'
create role app_user login password :'app_password' nosuperuser nobypassrls nocreatedb nocreaterole;
grant usage on schema public to app_user;
SQL
