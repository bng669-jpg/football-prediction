# Football Prediction Platform

MVP para importar datos históricos de fútbol, generar probabilidades de resultados y mercados, evaluar modelos con backtesting temporal y exponer oportunidades estadísticas.

**Competiciones iniciales:** Liga MX · Premier League · LaLiga

## Stack

| Componente | Tecnología |
|---|---|
| Backend y orquestación | C# / ASP.NET Core 9 |
| Persistencia | PostgreSQL |
| ORM | Entity Framework Core 9 + Npgsql |
| Importación | .NET Worker |
| Motor predictivo | Python 3.12 + FastAPI |
| Modelado | Poisson, Elo, Gradient Boosting |
| Contenedores | Docker Compose |
| Frontend (futuro) | Vue / Nuxt |

## Estructura

```
src/
  backend/            # Proyectos .NET (Api, Domain, Application, Infrastructure, Worker)
  prediction-engine/  # Motor Python (features, modelos, evaluación)
tests/                # Tests .NET de integración y unitarios
infrastructure/       # docker-compose.yml y Dockerfiles
docs/                 # Decisiones técnicas, contratos, cobertura de API
data/                 # raw/ y processed/ ignorados por Git
scripts/              # Scripts de utilidad (verificación, ingesta puntual)
```

---

## Configuración inicial (una sola vez)

**1. Copia el archivo de variables de entorno**

```bash
cp .env.example .env
```

**2. Edita `.env` y completa los valores reales**

```bash
# Mínimo necesario para arrancar:
DB_PASSWORD=una_contraseña_segura
ApiFootball__ApiKey=tu_api_key_de_api_football
```

---

## Base de datos

La base de datos es PostgreSQL corriendo en Docker. No necesita Dockerfile propio — usa la imagen oficial `postgres:16-alpine`.

**3. Levanta PostgreSQL**

```bash
docker compose -f infrastructure/docker-compose.yml up -d postgres
```

**4. Verifica que está healthy**

```bash
docker compose -f infrastructure/docker-compose.yml ps
```

Espera a que el estado diga `healthy` antes de continuar.

**5. Aplica las migraciones**

```bash
ConnectionStrings__FootballDatabase="Host=localhost;Port=5432;Database=football;Username=football_app;Password=change_me" \
dotnet ef database update \
  --project src/backend/Football.Infrastructure \
  --startup-project src/backend/Football.Api
```

> Reemplaza `change_me` por el valor de `DB_PASSWORD` que pusiste en `.env`.

---

## Importar datos

**6. Ejecuta el Worker de ingesta**

Importa fixtures de Liga MX, Premier League y LaLiga (temporada 2024):

```bash
ConnectionStrings__FootballDatabase="Host=localhost;Port=5432;Database=football;Username=football_app;Password=change_me" \
ApiFootball__ApiKey="tu_api_key" \
dotnet run --project src/backend/Football.Worker
```

El Worker es idempotente: ejecutarlo dos veces no duplica datos.

---

## API

**7. Levanta la API**

```bash
ConnectionStrings__FootballDatabase="Host=localhost;Port=5432;Database=football;Username=football_app;Password=change_me" \
dotnet run --project src/backend/Football.Api
```

La API queda disponible en `http://localhost:5000`.

---

## Levantar todo con Docker Compose

Alternativa a los pasos anteriores: levantar postgres y API juntos.

```bash
docker compose -f infrastructure/docker-compose.yml up -d
```

Para el Worker (bajo demanda):

```bash
docker compose -f infrastructure/docker-compose.yml --profile worker up worker
```

Para el motor Python:

```bash
docker compose -f infrastructure/docker-compose.yml --profile prediction up prediction
```

Para apagar (los datos persisten en el volumen):

```bash
docker compose -f infrastructure/docker-compose.yml down
```

Para apagar y borrar todos los datos:

```bash
docker compose -f infrastructure/docker-compose.yml down -v
```

---

## Tests

```bash
# Unit tests
dotnet test tests/Football.UnitTests

# Integration tests (requiere Docker)
dotnet test tests/Football.IntegrationTests

# Todos
dotnet test Football.sln
```

---

## Documentación

- [`docs/decisions.md`](docs/decisions.md) — decisiones técnicas y pendientes
- [`docs/api-football-coverage.md`](docs/api-football-coverage.md) — cobertura y límites de API-Football
- [`docs/analytics-schema.md`](docs/analytics-schema.md) — vistas del esquema analytics para Python
- [`docs/prediction-contract.md`](docs/prediction-contract.md) — contrato HTTP .NET ↔ Python _(Fase 10)_

---

## Aviso

Las probabilidades estimadas y el valor esperado son indicadores estadísticos condicionados a los datos disponibles. No implican rentabilidad sostenida ni garantía de ganancia.
