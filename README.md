# OnboardLoop

OnboardLoop turns a company's documents into short lessons and quizzes for its employees. It uses
retrieval-augmented generation (RAG), so every lesson is written from the company's own material.

**Status:** project skeleton. The app starts, connects to its database and shows a status page.
Sign-in, projects, uploads and AI features come next.

## Folder structure

```
src/
  App.Domain/           business rules only: no database, no web, no AI calls
  App.Infrastructure/   database access and migrations; later file storage and AI clients
  App.Api/              web API: Platform/ for shared parts, Features/ with one folder per use case
  App.Worker/           slow background work: reading documents, embeddings, writing lessons
  App.Web/              Angular app: core/, shared/ and features/
tests/
  App.Domain.Tests/         fast tests of the rules
  App.Infrastructure.Tests/ reading PDFs and creating embeddings
  App.Api.Tests/            the API against a real PostgreSQL, started in Docker
  App.ArchitectureTests/    checks that the layers and endpoint rules are respected
deploy/
  docker/               Dockerfiles and the nginx configuration
  k8s/base/             Kubernetes files shared by every environment
  k8s/overlays/         what differs: local/ and server/
tools/
  ChunkViewer/          shows how a PDF is split into chunks, and searches them
docs/                   links to real documents for trying the app
specs/                  requirements, glossary and traceability
```

## Develop on your computer

You need the .NET 10 SDK and Node 22. The code runs directly on your computer, not in containers.
Docker is used only for the database, because it needs the pgvector extension.

```bash
cp .env.example .env                        # once; then choose your own passwords in .env
docker compose up -d postgres               # the database, on port 5433
```

Tell the API and the worker how to reach the database, once. Use `127.0.0.1`: on Windows, `localhost` can add
seconds to every connection. Use the `APP_DB_PASSWORD` from `.env`:

```bash
dotnet user-secrets set "ConnectionStrings:Database" "Host=127.0.0.1;Port=5433;Database=onboardloop;Username=app_user;Password=..." --project src/App.Api
```

Create or update the tables, using the owner and the `POSTGRES_PASSWORD` from `.env` (PowerShell):

```powershell
$env:ConnectionStrings__Database = "Host=127.0.0.1;Port=5433;Database=onboardloop;Username=onboardloop_owner;Password=..."
dotnet tool restore
dotnet ef database update --project src/App.Infrastructure --startup-project src/App.Api
Remove-Item Env:ConnectionStrings__Database
```

Then start the parts you are working on, each in its own terminal:

```bash
dotnet run --project src/App.Api            # http://localhost:5080
cd src/App.Web && npm ci && npm start       # http://localhost:4200, passes /api calls to the API
```

Checks to run before every commit:

```bash
dotnet format --verify-no-changes
dotnet test
cd src/App.Web && npm run lint && npm run format:check && npm test && npm run build
```

The API tests need Docker. If they say the client version is too new, your Docker is old: update Docker
Desktop, or set the environment variable `DOCKER_API_VERSION=1.41`.

Add a database migration:

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/App.Infrastructure --startup-project src/App.Api --output-dir Persistence/Migrations
```

## See how a PDF is split into chunks

Save a PDF from [the sample documents](docs/sample-documents.md) in a folder called `samples`, which Git ignores. Then:

```bash
dotnet run --project tools/ChunkViewer -- samples/medicare.pdf --page 31            # our chunks
dotnet run --project tools/ChunkViewer -- samples/medicare.pdf --page 31 --fixed    # cut every 300 words, to compare
dotnet run --project tools/ChunkViewer -- samples/medicare.pdf --headings           # the headings it found
```

These call no AI and save nothing.

To search the chunks by meaning, set the environment variable `OPENROUTER_API_KEY` to your
[OpenRouter key](https://openrouter.ai/keys). Then:

```bash
dotnet run --project tools/ChunkViewer -- samples/medicare.pdf --search "nursing home after three weeks"
```

This sends the document's text to OpenRouter on every search, so use only documents you may share.

To embed the document only once, save it in the local database and search there. The database must be
running, with its tables up to date:

```bash
dotnet run --project tools/ChunkViewer -- samples/medicare.pdf --save
dotnet run --project tools/ChunkViewer -- --search-saved "nursing home after three weeks"
```

## Run everything in containers

This is how the app runs on the server. Use it to check a release, not for daily work.

```bash
docker compose up --build                   # http://localhost:8080
```

## Deploy to Kubernetes

See [deploy/k8s/README.md](deploy/k8s/README.md).
