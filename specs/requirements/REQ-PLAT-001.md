# REQ-PLAT-001: Project skeleton

The app can be built, tested and deployed before any feature exists.

- **AC-PLAT-001.1** The status page says whether the API and the database are running.
- **AC-PLAT-001.2** The API reports "live" and "ready" separately; it is live but not ready when the database is down.
- **AC-PLAT-001.3** Migrations prepare an empty database, including the pgvector extension.
- **AC-PLAT-001.4** Every part runs in Docker, as a user that is not root (PostgreSQL uses its official image).
- **AC-PLAT-001.5** Kubernetes files exist for a local cluster and for the server.
