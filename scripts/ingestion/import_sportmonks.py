"""
Importa fixtures de Sportmonks v3 a la DB existente.
Usa los mismos modelos de datos (League, Season, Team, Match).

Temporadas importadas:
  - Premier League 2025/2026 (id=25583) — histórico para entrenar el modelo
  - Premier League 2026/2027 (id=28083) — temporada actual con partidos próximos

Uso:
    source .venv/bin/activate
    python scripts/ingestion/import_sportmonks.py
"""

import os
import sys
import uuid
import time
from pathlib import Path
from dataclasses import dataclass

import requests
import psycopg2
import psycopg2.extras
from dotenv import load_dotenv

load_dotenv(Path(__file__).parents[2] / ".env")

API_KEY  = os.environ.get("Sportmonks__ApiKey", "")
BASE_URL = os.environ.get("Sportmonks__BaseUrl", "https://api.sportmonks.com/v3/football").rstrip("/")
HEADERS  = {"Authorization": API_KEY}

DB = dict(
    host=os.environ.get("DB_HOST", "localhost"),
    port=int(os.environ.get("DB_PORT", 5432)),
    dbname=os.environ.get("DB_NAME", "football"),
    user=os.environ.get("DB_USER", "football_app"),
    password=os.environ.get("DB_PASSWORD", "change_me"),
)

# Rangos a importar: (league_id_sportmonks, league_name, country, season_year, date_from, date_to)
SEASONS_TO_IMPORT = [
    (8, "Premier League", "England", 2025, "2025-08-01", "2026-06-30"),  # 2025/2026 histórico
    (8, "Premier League", "England", 2026, "2026-08-01", "2027-07-31"),  # 2026/2027 actual
]

STATUS_MAP = {
    "NS":   "Scheduled",
    "TBD":  "Scheduled",
    "1H":   "Live",
    "HT":   "Live",
    "2H":   "Live",
    "ET":   "Live",
    "BT":   "Live",
    "LIVE": "Live",
    "FT":   "Finished",
    "AET":  "Finished",
    "PEN":  "Finished",
    "AWD":  "Finished",
    "WO":   "Finished",
    "PST":  "Postponed",
    "CANC": "Cancelled",
    "ABD":  "Abandoned",
}


def get(path: str, params: dict | None = None, _retry: int = 0) -> dict:
    time.sleep(1.5)  # ~40 req/min — conservador para plan Free
    url = f"{BASE_URL}/{path.lstrip('/')}"
    r = requests.get(url, headers=HEADERS, params=params or {}, timeout=15)
    if r.status_code == 429:
        wait = 60 * (2 ** _retry)
        print(f"  [429] Rate limit. Esperando {wait}s...")
        time.sleep(wait)
        if _retry < 3:
            return get(path, params, _retry + 1)
    r.raise_for_status()
    return r.json()


def date_chunks(date_from: str, date_to: str, weeks: int = 4):
    """Divide un rango de fechas en sub-rangos de N semanas."""
    from datetime import date, timedelta
    start = date.fromisoformat(date_from)
    end   = date.fromisoformat(date_to)
    delta = timedelta(weeks=weeks)
    current = start
    while current < end:
        chunk_end = min(current + delta - timedelta(days=1), end)
        yield current.isoformat(), chunk_end.isoformat()
        current = chunk_end + timedelta(days=1)


def get_fixtures_in_range(league_id: int, date_from: str, date_to: str) -> list[dict]:
    """Fixtures de una liga en un rango de hasta 4 semanas (límite del endpoint)."""
    fixtures = []
    page = 1
    while True:
        resp = get(f"fixtures/between/{date_from}/{date_to}", {
            "include": "participants;scores;state",
            "per_page": 100,
            "page": page,
        })
        batch = [f for f in resp.get("data", []) if f.get("league_id") == league_id]
        fixtures.extend(batch)
        pag = resp.get("pagination", {})
        if not pag.get("has_more"):
            break
        page += 1
    return fixtures


def get_all_fixtures(league_id: int, date_from: str, date_to: str) -> list[dict]:
    """Obtiene todos los fixtures iterando en chunks de 4 semanas."""
    all_fixtures = []
    for chunk_from, chunk_to in date_chunks(date_from, date_to, weeks=4):
        print(f"    Rango {chunk_from} → {chunk_to} ...", end=" ", flush=True)
        batch = get_fixtures_in_range(league_id, chunk_from, chunk_to)
        print(f"{len(batch)} fixtures de liga {league_id}")
        all_fixtures.extend(batch)
    return all_fixtures


def extract_score(fixture: dict, participant_id: int) -> int | None:
    """Extrae el gol final (CURRENT) del equipo indicado."""
    for s in fixture.get("scores", []):
        if s.get("description") == "CURRENT" and s.get("participant_id") == participant_id:
            return s["score"].get("goals")
    return None


def map_status(state: dict | None) -> str:
    if not state:
        return "Unknown"
    short = state.get("short_name") or state.get("state") or ""
    return STATUS_MAP.get(short.upper(), "Unknown")


def upsert_league(cur, external_id: int, name: str, country: str) -> str:
    cur.execute('SELECT "Id" FROM "Leagues" WHERE "ExternalId" = %s', (external_id,))
    row = cur.fetchone()
    if row:
        return str(row[0])
    new_id = str(uuid.uuid4())
    cur.execute(
        'INSERT INTO "Leagues" ("Id","ExternalId","Name","Country") VALUES (%s,%s,%s,%s)',
        (new_id, external_id, name, country)
    )
    return new_id


def upsert_season(cur, league_id: str, year: int) -> str:
    cur.execute('SELECT "Id" FROM "Seasons" WHERE "LeagueId"=%s AND "Year"=%s',
                (league_id, year))
    row = cur.fetchone()
    if row:
        return str(row[0])
    new_id = str(uuid.uuid4())
    cur.execute(
        'INSERT INTO "Seasons" ("Id","LeagueId","Year","IsCurrent") VALUES (%s,%s,%s,%s)',
        (new_id, league_id, year, False)
    )
    return new_id


def upsert_team(cur, external_id: int, name: str) -> str:
    cur.execute('SELECT "Id" FROM "Teams" WHERE "ExternalId" = %s', (external_id,))
    row = cur.fetchone()
    if row:
        return str(row[0])
    new_id = str(uuid.uuid4())
    cur.execute(
        'INSERT INTO "Teams" ("Id","ExternalId","Name","Country") VALUES (%s,%s,%s,%s)',
        (new_id, external_id, name, None)
    )
    return new_id


def upsert_match(cur, external_id: int, season_id: str, home_id: str, away_id: str,
                 kickoff: str, status: str, home_goals: int | None, away_goals: int | None):
    cur.execute('SELECT "Id","Status" FROM "Matches" WHERE "ExternalId" = %s', (external_id,))
    row = cur.fetchone()

    if row:
        match_id, current_status = str(row[0]), row[1]
        if current_status == "Finished":
            return "skipped"
        # Actualizar estado y resultado si cambió
        if status == "Finished" and home_goals is not None and away_goals is not None:
            cur.execute(
                'UPDATE "Matches" SET "Status"=%s,"HomeScore"=%s,"AwayScore"=%s WHERE "Id"=%s',
                (status, home_goals, away_goals, match_id)
            )
        else:
            cur.execute('UPDATE "Matches" SET "Status"=%s WHERE "Id"=%s', (status, match_id))
        return "updated"
    else:
        new_id = str(uuid.uuid4())
        h_score = home_goals if status == "Finished" else None
        a_score = away_goals if status == "Finished" else None
        cur.execute(
            '''INSERT INTO "Matches"
               ("Id","ExternalId","SeasonId","HomeTeamId","AwayTeamId",
                "Kickoff","HomeScore","AwayScore","Status")
               VALUES (%s,%s,%s,%s,%s,%s,%s,%s,%s)''',
            (new_id, external_id, season_id, home_id, away_id,
             kickoff, h_score, a_score, status)
        )
        return "created"


def import_season(cur, league_ext_id: int, league_name: str, country: str,
                  year: int, date_from: str, date_to: str):
    print(f"\n  Importando {league_name} {year}/{year+1} ({date_from} → {date_to})...")

    league_db_id = upsert_league(cur, league_ext_id, league_name, country)
    season_db_id = upsert_season(cur, league_db_id, year)

    fixtures = get_all_fixtures(league_ext_id, date_from, date_to)
    created = updated = skipped = failed = 0

    for f in fixtures:
        try:
            parts = f.get("participants", [])
            home_part = next((p for p in parts if p.get("meta", {}).get("location") == "home"), None)
            away_part = next((p for p in parts if p.get("meta", {}).get("location") == "away"), None)

            if not home_part or not away_part:
                skipped += 1
                continue

            home_db_id = upsert_team(cur, home_part["id"], home_part["name"])
            away_db_id = upsert_team(cur, away_part["id"], away_part["name"])

            status     = map_status(f.get("state"))
            home_goals = extract_score(f, home_part["id"])
            away_goals = extract_score(f, away_part["id"])
            kickoff    = f.get("starting_at", "")

            result = upsert_match(
                cur, f["id"], season_db_id, home_db_id, away_db_id,
                kickoff, status, home_goals, away_goals
            )
            if result == "created":    created += 1
            elif result == "updated":  updated += 1
            else:                      skipped += 1

        except Exception as e:
            failed += 1
            print(f"    [!] Error en fixture {f.get('id')}: {e}")

    print(f"  Resultado: created={created} updated={updated} skipped={skipped} failed={failed}")
    return created, updated, skipped, failed


def main():
    if not API_KEY or API_KEY == "replace_me":
        sys.exit("ERROR: Sportmonks__ApiKey no está configurada en .env")

    print("=== Importador Sportmonks → PostgreSQL ===\n")
    conn = psycopg2.connect(**DB)
    conn.autocommit = False

    try:
        with conn.cursor() as cur:
            total = {"created": 0, "updated": 0, "skipped": 0, "failed": 0}
            for (league_ext_id, league_name, country, year, date_from, date_to) in SEASONS_TO_IMPORT:
                c, u, s, f = import_season(cur, league_ext_id, league_name, country, year, date_from, date_to)
                total["created"]  += c
                total["updated"]  += u
                total["skipped"]  += s
                total["failed"]   += f

            conn.commit()
            print(f"\n✓ Importación completada: {total}")

    except Exception as e:
        conn.rollback()
        print(f"\n✗ Error — rollback: {e}")
        raise
    finally:
        conn.close()


if __name__ == "__main__":
    main()
