# Decisiones técnicas

## DEC-001 — Versión de .NET: 9.0

**Estado:** decidido  
**Fecha:** 2026-12-19

**Opciones evaluadas:**
- .NET 9 (STS, soporte hasta mayo 2026) — disponible como 9.0.308
- .NET 10 (LTS, soporte hasta mayo 2028) — disponible como 10.0.202

**Decisión:** .NET 9.

**Motivo:** el plan fue escrito con .NET 9 como referencia; EF Core 9 y Npgsql 9 son la combinación más probada para esta versión. .NET 10 acaba de salir (noviembre 2025) y puede tener casos borde en librerías de ecosistema. Se podrá migrar a .NET 10 en cuanto las dependencias clave publiquen versiones estables.

---

## DEC-002 — Acceso de Python a PostgreSQL: esquema analytics con vistas

**Estado:** decidido  
**Fecha:** 2026-12-19

**Decisión:** Python accede a PostgreSQL mediante un usuario de solo lectura restringido al esquema `analytics`. Las vistas exponen datos estables y desacoplados de las tablas internas de EF Core.

**Vistas planificadas:**
- `analytics.v_matches` — disponible desde Fase 1
- `analytics.v_team_match_stats` — disponible desde Fase 3 (tras ingesta de estadísticas)

**Motivo:** evita que cambios en el esquema operacional rompan los pipelines de Python y cumple la regla de no-leakage (las vistas solo exponen columnas con datos disponibles antes del kickoff).

---

## DEC-003 — Comunicación .NET ↔ Python: HTTP

**Estado:** decidido  
**Fecha:** 2026-12-19

**Decisión:** HTTP interno. Python expone endpoints FastAPI; .NET los consume con un cliente HTTP tipado.

**Motivo:** mínima complejidad para el MVP. No se introduce mensajería distribuida (Kafka, RabbitMQ, etc.) hasta que exista una necesidad demostrada.

---

## DEC-004 — Proveedor de datos: Sportmonks en paralelo con API-Football

**Estado:** en evaluación  
**Fecha:** 2026-12-19

**Contexto:** API-Football Free solo cubre temporadas 2022-2024. Para obtener datos de la temporada actual (2026/2027) se está evaluando Sportmonks v3.

**Hallazgos de Sportmonks Free:**
- Autenticación: header `Authorization: <API_KEY>`
- 6 ligas disponibles: Premier League, Bundesliga, Superliga (DK), Premiership (SC)
- La Liga, Serie A y Liga MX **no incluidas** en el plan Free
- Premier League 2026/2027 (season actual) tiene fixtures y datos de hoy
- Rate limit: ~170 req/hora en plan Free

**Limitación encontrada:** `season_id` en Sportmonks es global (no por liga), devuelve fixtures de todas las ligas del plan. El filtro correcto usa el endpoint `/fixtures/between/{from}/{to}` filtrando por `league_id` en cliente.

**Próximo paso:** re-ejecutar importador tras reset del rate limit (~1 hora).

---

## Pendientes

| ID | Pregunta | Bloquea |
|----|----------|---------|
| P-001 | ~~¿Qué plan de API-Football?~~ Resuelto: Free, 100 req/día, solo 2022-2024. | — |
| P-002 | ~~Liga MX Apertura/Clausura~~ Resuelto: mismo `year`, se distingue por campo `round`. | — |
| P-003 | ¿Se usará un único `LeagueExternalId` por torneo de Liga MX o se necesita un campo `Tournament`? | Fase 1 (Season) |
| P-004 | Versiones exactas de EF Core y Npgsql a fijar. | Fase 1 |
| P-005 | ¿Las cuotas (Fase 8) provienen de API-Football, Sportmonks u otro proveedor? | Fase 8 |
| P-006 | ¿Sportmonks sustituye a API-Football o coexisten? ¿Se unifican ExternalIds de ambos? | Fases 3+ |
