# OnboardLoop

OnboardLoop turns a company's document, such as a security or food safety policy, into a training for its
employees: short lessons that teach the rules with situations from work, practice questions and a full quiz.
Every rule is checked against the document, and a person reviews the training before employees see it.

**Status:** testing the quality of the AI's trainings with a command-line tool. The app itself only starts,
connects to its database and shows a status page.

Search by meaning (RAG) is built but paused. Writing a training needs the whole document, not the best matches.
Search will be used later, for employees' questions about a document.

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
  TrainingMaker/        turns a PDF into a training, written to a file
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

## Turn a PDF into a training

Set the environment variable `OPENROUTER_API_KEY` to your [OpenRouter key](https://openrouter.ai/keys). Then:

```bash
dotnet run --project tools/TrainingMaker -- docs/samples/information-security-policy.pdf --for "All employees" --goal "Protect company information in everyday work"
```

It takes several minutes and saves the training next to the PDF: `.training.md` to read and `.training.json` for the
next step, which writes the storyboard of an animated lesson:

```bash
dotnet run --project tools/TrainingMaker -- docs/samples/information-security-policy.training.json --storyboard 3
```
The PDF is sent to an AI model through
OpenRouter, so use only documents you may share. Change how the AI teaches in
`src/App.Infrastructure/Trainings/Prompts.cs`.

## See an animated lesson

Download [`docs/samples/spot-and-stop-scams.html`](docs/samples/spot-and-stop-scams.html) and open it in a browser,
with the sound on. It shows how a lesson can look: pictures, a voice, subtitles and a question. AI models made the
pictures and the voice. The scenes were written by hand; next, AI will write them from an approved lesson.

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
