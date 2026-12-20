FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copiar archivos de proyecto para aprovechar el caché de capas en restore.
COPY global.json Directory.Build.props Football.sln ./
COPY src/backend/Football.Domain/Football.Domain.csproj             src/backend/Football.Domain/
COPY src/backend/Football.Application/Football.Application.csproj   src/backend/Football.Application/
COPY src/backend/Football.Infrastructure/Football.Infrastructure.csproj src/backend/Football.Infrastructure/
COPY src/backend/Football.Api/Football.Api.csproj                   src/backend/Football.Api/

RUN dotnet restore src/backend/Football.Api/Football.Api.csproj

COPY src/backend/ src/backend/

RUN dotnet publish src/backend/Football.Api/Football.Api.csproj \
    --configuration Release \
    --output /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "Football.Api.dll"]
