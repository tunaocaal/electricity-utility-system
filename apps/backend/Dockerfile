# syntax=docker/dockerfile:1

# The API image. The same image also runs the migrations: `--migrate` (the "migrate" service in docker-compose).

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore from the project files alone first: a code change does not download every package again (layer cache).
COPY src/Api/Api.csproj src/Api/
COPY src/Modules/ src/Modules/
RUN find src/Modules -type f ! -name '*.csproj' -delete \
    && dotnet restore src/Api/Api.csproj

COPY src/Api/ src/Api/
COPY src/Modules/ src/Modules/

RUN dotnet publish src/Api/Api.csproj --configuration Release --no-restore --output /app -p:UseAppHost=false

# Chiseled: no shell, no package manager, a non-root user. "extra": ICU (tr-TR formatting: "499,96" in
# SMS texts and the invoice receipt) and time zone data.
FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled-extra
WORKDIR /app
COPY --from=build /app .

ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "Api.dll"]
