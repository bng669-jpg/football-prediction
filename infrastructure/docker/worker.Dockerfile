FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY global.json Directory.Build.props Football.sln ./
COPY src/backend/Football.Domain/Football.Domain.csproj             src/backend/Football.Domain/
COPY src/backend/Football.Application/Football.Application.csproj   src/backend/Football.Application/
COPY src/backend/Football.Infrastructure/Football.Infrastructure.csproj src/backend/Football.Infrastructure/
COPY src/backend/Football.Worker/Football.Worker.csproj             src/backend/Football.Worker/

RUN dotnet restore src/backend/Football.Worker/Football.Worker.csproj

COPY src/backend/ src/backend/

RUN dotnet publish src/backend/Football.Worker/Football.Worker.csproj \
    --configuration Release \
    --output /app/publish

FROM mcr.microsoft.com/dotnet/runtime:9.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Football.Worker.dll"]
