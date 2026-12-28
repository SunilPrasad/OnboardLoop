# One file builds the three .NET images; choose with --target api | worker | migrator.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /repo

# Restore first, so changing code does not download every package again.
COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
COPY .config/ .config/
COPY src/App.Domain/App.Domain.csproj src/App.Domain/
COPY src/App.Infrastructure/App.Infrastructure.csproj src/App.Infrastructure/
COPY src/App.Api/App.Api.csproj src/App.Api/
COPY src/App.Worker/App.Worker.csproj src/App.Worker/
RUN dotnet restore src/App.Api/App.Api.csproj && dotnet restore src/App.Worker/App.Worker.csproj

COPY src/App.Domain/ src/App.Domain/
COPY src/App.Infrastructure/ src/App.Infrastructure/
COPY src/App.Api/ src/App.Api/
COPY src/App.Worker/ src/App.Worker/

FROM build AS publish-api
RUN dotnet publish src/App.Api/App.Api.csproj -c Release --no-restore -o /out

FROM build AS publish-worker
RUN dotnet publish src/App.Worker/App.Worker.csproj -c Release --no-restore -o /out

FROM build AS publish-migrator
RUN dotnet tool restore \
    && dotnet ef migrations bundle --project src/App.Infrastructure --startup-project src/App.Api \
       --configuration Release --output /out/migrate

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
USER $APP_UID

FROM runtime AS migrator
# The bundle unpacks itself when it starts, and in Kubernetes only /tmp is writable.
ENV DOTNET_BUNDLE_EXTRACT_BASE_DIR=/tmp/bundle
COPY --from=publish-migrator /out/ ./
ENTRYPOINT ["./migrate"]

FROM runtime AS worker
COPY --from=publish-worker /out/ ./
ENTRYPOINT ["dotnet", "App.Worker.dll"]

FROM runtime AS api
COPY --from=publish-api /out/ ./
EXPOSE 8080
ENTRYPOINT ["dotnet", "App.Api.dll"]
