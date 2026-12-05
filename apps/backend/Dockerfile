# syntax=docker/dockerfile:1

# API imajı. Aynı imaj migration'ları da çalıştırır: `--migrate` (docker-compose'daki "migrate" servisi).

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Önce sadece proje dosyalarıyla restore: kod değişince paketler yeniden indirilmesin (katman önbelleği).
COPY src/Api/Api.csproj src/Api/
COPY src/Modules/ src/Modules/
RUN find src/Modules -type f ! -name '*.csproj' -delete \
    && dotnet restore src/Api/Api.csproj

COPY src/Api/ src/Api/
COPY src/Modules/ src/Modules/

RUN dotnet publish src/Api/Api.csproj --configuration Release --no-restore --output /app -p:UseAppHost=false

# Chiseled: kabuk yok, paket yöneticisi yok, root olmayan kullanıcı. "extra": ICU (tr-TR biçimlendirme:
# SMS ve fatura fişinde "499,96") ve saat dilimi verisi.
FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled-extra
WORKDIR /app
COPY --from=build /app .

ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "Api.dll"]
