# Esquema analytics

Esquema de solo lectura expuesto a Python. Las vistas desacoplan el motor predictivo
de las tablas internas de EF Core. Crear en PostgreSQL con el usuario `football_app`
y otorgar permisos de `SELECT` al usuario `football_readonly`.

## Creación del esquema y permisos

```sql
CREATE SCHEMA IF NOT EXISTS analytics;

-- Usuario de solo lectura para Python
CREATE USER football_readonly WITH PASSWORD 'change_me_readonly';
GRANT CONNECT ON DATABASE football TO football_readonly;
GRANT USAGE ON SCHEMA analytics TO football_readonly;
ALTER DEFAULT PRIVILEGES IN SCHEMA analytics
  GRANT SELECT ON TABLES TO football_readonly;
```

---

## Vista: `analytics.v_matches`

Disponible desde: **Fase 1** (tras migración inicial).

Propósito: expone partidos finalizados con toda la información necesaria para
construir features. Python nunca debe usar columnas generadas después del kickoff.

```sql
CREATE OR REPLACE VIEW analytics.v_matches AS
SELECT
    m."Id"             AS match_id,
    m."ExternalId"     AS external_id,
    s."Year"           AS season_year,
    l."Id"             AS league_id,
    l."ExternalId"     AS league_external_id,
    l."Name"           AS league_name,
    l."Country"        AS league_country,
    ht."Id"            AS home_team_id,
    ht."ExternalId"    AS home_team_external_id,
    ht."Name"          AS home_team_name,
    at."Id"            AS away_team_id,
    at."ExternalId"    AS away_team_external_id,
    at."Name"          AS away_team_name,
    m."Kickoff"        AS kickoff_utc,
    m."HomeScore"      AS home_score,
    m."AwayScore"      AS away_score,
    m."Status"         AS status
FROM public."Matches" m
JOIN public."Seasons"  s  ON s."Id" = m."SeasonId"
JOIN public."Leagues"  l  ON l."Id" = s."LeagueId"
JOIN public."Teams"    ht ON ht."Id" = m."HomeTeamId"
JOIN public."Teams"    at ON at."Id" = m."AwayTeamId"
WHERE m."Status" = 'Finished';
```

### Columnas

| Columna | Tipo | Descripción |
|---|---|---|
| `match_id` | uuid | ID interno |
| `external_id` | int | ID del proveedor (API-Football) |
| `season_year` | int | Año inicial de la temporada |
| `league_id` | uuid | ID interno de la liga |
| `league_external_id` | int | ID del proveedor |
| `league_name` | text | Nombre de la liga |
| `league_country` | text | País |
| `home_team_id` | uuid | ID interno del equipo local |
| `home_team_external_id` | int | ID del proveedor |
| `home_team_name` | text | Nombre |
| `away_team_id` | uuid | ID interno del equipo visitante |
| `away_team_external_id` | int | ID del proveedor |
| `away_team_name` | text | Nombre |
| `kickoff_utc` | timestamptz | Inicio del partido en UTC |
| `home_score` | int | Goles local (null si no Finished) |
| `away_score` | int | Goles visitante (null si no Finished) |
| `status` | text | Estado del partido |

---

## Vista: `analytics.v_team_match_stats`

Disponible desde: **Fase 3** (tras importación de estadísticas de equipos por partido).

> Pendiente de implementación. Se definirá en Fase 3 cuando se confirme
> qué campos expone API-Football para `teams/statistics` y `fixtures/statistics`.

Columna clave: `available_from` — indica el momento en que el dato estuvo
disponible. Python no debe usar ninguna columna con `available_from > kickoff_utc`
del partido que se está evaluando.

---

## Conexión desde Python

```python
import psycopg2

conn = psycopg2.connect(
    host=os.environ["DB_HOST"],
    port=os.environ.get("DB_PORT", 5432),
    dbname=os.environ["DB_NAME"],
    user=os.environ["DB_USER_READONLY"],
    password=os.environ["DB_PASSWORD_READONLY"],
)
```

Variables de entorno requeridas: `DB_HOST`, `DB_NAME`, `DB_USER_READONLY`,
`DB_PASSWORD_READONLY`. Ver `.env.example`.
