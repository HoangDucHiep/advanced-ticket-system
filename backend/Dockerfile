# syntax=docker/dockerfile:1

# Build context: backend/. Tests are excluded by .dockerignore; CI runs them before this image is built.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet restore src/Host/TicketSystem.Api/TicketSystem.Api.csproj
RUN dotnet publish src/Host/TicketSystem.Api/TicketSystem.Api.csproj \
    --configuration Release --no-restore --output /app

# Chiseled image: no shell, no package manager, runs as non-root user "app" and listens on 8080.
FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled AS runtime
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "TicketSystem.Api.dll"]
