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
  backend/          # Proyectos .NET (Api, Domain, Application, Infrastructure, Worker)
  prediction-engine/ # Motor Python (features, modelos, evaluación)
tests/              # Tests .NET de integración y unitarios
infrastructure/     # Dockerfiles y docker-compose
docs/               # Decisiones técnicas, contratos, cobertura de API
data/               # raw/ y processed/ ignorados por Git
scripts/            # Scripts de ingesta puntuales
```

## Inicio rápido

> Documentación completa disponible tras completar la Fase 2 (Docker).

```bash
# Copiar variables de entorno
cp .env.example .env
# Editar .env con tus credenciales

# Levantar PostgreSQL
docker compose -f infrastructure/docker-compose.yml up -d postgres

# Aplicar migraciones
dotnet ef database update \
  --project src/backend/Football.Infrastructure \
  --startup-project src/backend/Football.Api

# Iniciar API
dotnet run --project src/backend/Football.Api
```

## Documentación

- [`docs/decisions.md`](docs/decisions.md) — decisiones técnicas y pendientes
- [`docs/analytics-schema.md`](docs/analytics-schema.md) — esquema analytics y vistas para Python _(disponible tras Fase 1)_
- [`docs/prediction-contract.md`](docs/prediction-contract.md) — contrato HTTP .NET ↔ Python _(disponible tras Fase 10)_
- [`docs/api-football-coverage.md`](docs/api-football-coverage.md) — cobertura y límites de API-Football _(disponible tras Fase 3)_

## Aviso

Las probabilidades estimadas y el valor esperado son indicadores estadísticos condicionados a los datos disponibles. No implican rentabilidad sostenida ni garantía de ganancia.
