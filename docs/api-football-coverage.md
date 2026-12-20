# Cobertura y límites de API-Football

> Generado automáticamente el 2026-12-20 04:08 UTC
> Base URL: https://v3.football.api-sports.io

## 1. Estado de la cuenta

| Campo | Valor |
|---|---|
| Plan | Free |
| Requests usados hoy | 9 |
| Límite diario | 100 |
| Estado suscripción | True |

## 2. Temporadas disponibles

`[2008, 2009, 2010, 2011, 2012, 2013, 2014, 2015, 2016, 2017, 2018, 2019, 2020, 2021, 2022, 2023, 2024, 2025, 2026, 2027, 2028]`

## 3. IDs y cobertura por competición

| Liga | País | leagueId | Tipo | Temporadas | Fixtures | Standings | Odds |
|---|---|---|---|---|---|---|---|
| Liga MX | Mexico | 262 | League | [2016, 2017, 2018, 2019, 2020, 2021, 2022, 2023, 2024, 2025, 2026] | 340 (1p) | ✓ | ✗ |
| Premier League | England | 39 | League | [2010, 2011, 2012, 2013, 2014, 2015, 2016, 2017, 2018, 2019, 2020, 2021, 2022, 2023, 2024, 2025, 2026] | 380 (1p) | ✓ | ✗ |
| La Liga | Spain | 140 | League | [2010, 2011, 2012, 2013, 2014, 2015, 2016, 2017, 2018, 2019, 2020, 2021, 2022, 2023, 2024, 2025, 2026] | 380 (1p) | ✓ | ✗ |

## 4. Liga MX — Apertura y Clausura

Liga MX id=262, temporada=2024:

- Fixtures enero–julio 2024: **36** (Clausura)
- Fixtures julio–diciembre 2024: **170** (Apertura)
- Rounds de muestra: `['Apertura - 1', 'Apertura - 3', 'Apertura - 2']`

> **Conclusión:** API-Football agrupa Apertura y Clausura bajo una misma
> temporada (`year`). Los torneos se distinguen por rango de fechas o por
> el campo `round`. El campo `Season.Year` es suficiente para la ingesta inicial;
> si se necesita distinguir torneos, agregar un campo `Tournament` a `Season` (ver P-003 en decisions.md).

## 5. Cobertura detallada por liga

### Liga MX

| Endpoint | Disponible |
|---|---|
| fixtures/events | ✓ |
| fixtures/lineups | ✓ |
| fixtures/statistics | ✓ |
| teams/statistics | ✓ |
| standings | ✓ |
| top_scorers | ✓ |
| odds | ✗ |
| predictions | ✓ |

### Premier League

| Endpoint | Disponible |
|---|---|
| fixtures/events | ✓ |
| fixtures/lineups | ✓ |
| fixtures/statistics | ✓ |
| teams/statistics | ✓ |
| standings | ✓ |
| top_scorers | ✓ |
| odds | ✗ |
| predictions | ✓ |

### La Liga

| Endpoint | Disponible |
|---|---|
| fixtures/events | ✓ |
| fixtures/lineups | ✓ |
| fixtures/statistics | ✓ |
| teams/statistics | ✓ |
| standings | ✓ |
| top_scorers | ✓ |
| odds | ✗ |
| predictions | ✓ |

## 6. Estrategia de uso de solicitudes

- **Límite diario:** 100 requests.
- **Histórico (una sola vez):** importar fixtures de temporadas pasadas paginando por liga/temporada.
- **Actualización incremental:** consultar solo partidos en estado `NS` (Not Started), `LIVE` o `HT`
  y actualizar únicamente los que cambien de estado.
- **Paginación:** leer `paging.total` antes de iterar. Cada página consume 1 request.
- **No re-consultar histórico:** guardar `RawProviderResponse` para no repetir llamadas.
