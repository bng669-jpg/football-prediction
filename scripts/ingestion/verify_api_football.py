"""
Verifica cobertura y límites de API-Football antes de implementar el importador.
Genera docs/api-football-coverage.md con los resultados reales.

Uso:
    pip install requests python-dotenv
    python scripts/ingestion/verify_api_football.py
"""

import json
import os
import sys
import time
from datetime import datetime
from pathlib import Path

import requests
from dotenv import load_dotenv

load_dotenv(Path(__file__).parents[2] / ".env")

API_KEY = os.environ.get("ApiFootball__ApiKey", "")
BASE_URL = os.environ.get("ApiFootball__BaseUrl", "https://v3.football.api-sports.io")

if not API_KEY or API_KEY == "replace_me":
    sys.exit("ERROR: ApiFootball__ApiKey no está configurada en .env")

HEADERS = {
    "x-apisports-key": API_KEY,
}

LEAGUES_OF_INTEREST = [
    {"name": "Liga MX",        "country": "Mexico"},
    {"name": "Premier League", "country": "England"},
    {"name": "La Liga",        "country": "Spain"},
]

CURRENT_SEASON = 2024


def get(endpoint: str, params: dict | None = None, _retry: int = 0) -> dict:
    url = f"{BASE_URL}/{endpoint}"
    time.sleep(7)  # Free plan: ~10 req/min → 7s entre llamadas
    r = requests.get(url, headers=HEADERS, params=params or {}, timeout=15)
    if r.status_code == 429:
        wait = 15 * (2 ** _retry)
        print(f"  [429] Rate limit. Esperando {wait}s...")
        time.sleep(wait)
        if _retry < 3:
            return get(endpoint, params, _retry + 1)
        r.raise_for_status()
    r.raise_for_status()
    data = r.json()
    if data.get("errors"):
        print(f"  [!] API errors: {data['errors']}")
    return data


def account_status() -> dict:
    return get("status")


def find_leagues(name_fragment: str, country: str) -> list[dict]:
    data = get("leagues", {"name": name_fragment, "country": country})
    return data.get("response", [])


def get_seasons() -> list[int]:
    data = get("leagues/seasons")
    return data.get("response", [])


def get_league_detail(league_id: int, season: int) -> dict:
    data = get("leagues", {"id": league_id, "season": season})
    resp = data.get("response", [])
    return resp[0] if resp else {}


def check_fixtures(league_id: int, season: int) -> dict:
    data = get("fixtures", {"league": league_id, "season": season})
    paging = data.get("paging", {})
    results = data.get("results", 0)
    return {"total": results, "pages": paging.get("total", 1)}


def check_standings(league_id: int, season: int) -> bool:
    data = get("standings", {"league": league_id, "season": season})
    return bool(data.get("response"))


def check_team_stats(team_id: int, league_id: int, season: int) -> bool:
    data = get("teams/statistics", {"team": team_id, "league": league_id, "season": season})
    return bool(data.get("response"))


def check_fixture_stats(fixture_id: int) -> bool:
    data = get("fixtures/statistics", {"fixture": fixture_id})
    return bool(data.get("response"))


def check_odds(fixture_id: int) -> bool:
    data = get("odds", {"fixture": fixture_id})
    return bool(data.get("response"))


def main():
    print("=== Verificación de API-Football ===\n")
    report_lines = []
    report_lines.append("# Cobertura y límites de API-Football")
    report_lines.append(f"\n> Generado automáticamente el {datetime.utcnow().strftime('%Y-%m-%d %H:%M UTC')}")
    report_lines.append(f"> Base URL: {BASE_URL}\n")

    # ── Estado de la cuenta ─────────────────────────────────────────────────
    print("1. Estado de la cuenta...")
    status = account_status()
    sub = status.get("response", {}).get("subscription", {})
    req = status.get("response", {}).get("requests", {})

    plan_name = sub.get("plan", "desconocido")
    req_current = req.get("current", "?")
    req_limit_day = req.get("limit_day", "?")

    print(f"   Plan: {plan_name}")
    print(f"   Requests hoy: {req_current} / {req_limit_day}")

    report_lines.append("## 1. Estado de la cuenta\n")
    report_lines.append(f"| Campo | Valor |")
    report_lines.append(f"|---|---|")
    report_lines.append(f"| Plan | {plan_name} |")
    report_lines.append(f"| Requests usados hoy | {req_current} |")
    report_lines.append(f"| Límite diario | {req_limit_day} |")
    report_lines.append(f"| Estado suscripción | {sub.get('active', '?')} |")
    report_lines.append("")

    # ── Temporadas disponibles ───────────────────────────────────────────────
    print("\n2. Temporadas disponibles en el plan...")
    seasons = get_seasons()
    print(f"   Temporadas: {seasons}")
    report_lines.append("## 2. Temporadas disponibles\n")
    report_lines.append(f"`{seasons}`\n")

    # ── Ligas de interés ─────────────────────────────────────────────────────
    print("\n3. Buscando ligas de interés...")
    report_lines.append("## 3. IDs y cobertura por competición\n")
    report_lines.append("| Liga | País | leagueId | Tipo | Temporadas | Fixtures | Standings | Odds |")
    report_lines.append("|---|---|---|---|---|---|---|---|")

    found_leagues = []

    for target in LEAGUES_OF_INTEREST:
        print(f"\n   Buscando: {target['name']} ({target['country']})")
        results = find_leagues(target["name"], target["country"])
        if not results:
            print(f"   [!] No encontrada")
            report_lines.append(f"| {target['name']} | {target['country']} | NO ENCONTRADA | - | - | - | - | - |")
            continue

        for entry in results:
            league = entry.get("league", {})
            league_id = league.get("id")
            league_name = league.get("name")
            league_type = league.get("type")
            seasons_list = entry.get("seasons", [])
            season_years = [s["year"] for s in seasons_list]

            print(f"   ✓ {league_name} (id={league_id}, type={league_type})")
            print(f"     Temporadas: {season_years}")

            # Verificar cobertura en temporada objetivo
            detail = get_league_detail(league_id, CURRENT_SEASON)
            coverage = {}
            if detail:
                cov = detail.get("seasons", [{}])
                for s in cov:
                    if s.get("year") == CURRENT_SEASON:
                        coverage = s.get("coverage", {})
                        break

            fixtures_cov = coverage.get("fixtures", {})
            has_fixtures = fixtures_cov.get("events", False)
            has_standings = coverage.get("standings", False)
            has_odds = coverage.get("odds", False)

            # Contar fixtures reales
            fixture_info = check_fixtures(league_id, CURRENT_SEASON)
            print(f"     Fixtures {CURRENT_SEASON}: {fixture_info['total']} en {fixture_info['pages']} página(s)")

            found_leagues.append({
                "id": league_id,
                "name": league_name,
                "country": target["country"],
                "type": league_type,
                "seasons": season_years,
                "fixture_count": fixture_info["total"],
                "fixture_pages": fixture_info["pages"],
                "has_standings": has_standings,
                "has_odds": has_odds,
                "coverage": coverage,
            })

            report_lines.append(
                f"| {league_name} | {target['country']} | {league_id} | {league_type} "
                f"| {season_years} | {fixture_info['total']} ({fixture_info['pages']}p) "
                f"| {'✓' if has_standings else '✗'} | {'✓' if has_odds else '✗'} |"
            )

    # ── Liga MX: Apertura / Clausura ─────────────────────────────────────────
    print("\n4. Analizando Liga MX (Apertura/Clausura)...")
    report_lines.append("\n## 4. Liga MX — Apertura y Clausura\n")

    liga_mx = next((l for l in found_leagues if "Liga MX" in l["name"] or l["country"] == "Mexico"), None)
    if liga_mx:
        lid = liga_mx["id"]
        # Obtener algunos fixtures para ver si hay rondas separadas
        data = get("fixtures", {"league": lid, "season": CURRENT_SEASON, "from": "2024-01-01", "to": "2024-07-31"})
        fixtures_apertura = data.get("results", 0)

        data2 = get("fixtures", {"league": lid, "season": CURRENT_SEASON, "from": "2024-07-01", "to": "2024-12-31"})
        fixtures_clausura = data2.get("results", 0)

        # Ver si hay campo de round distintivo
        sample = data.get("response", [])
        rounds = {f.get("league", {}).get("round", "") for f in sample[:20]} if sample else set()

        print(f"   Fixtures ene-jul 2024 (Clausura): {fixtures_apertura}")
        print(f"   Fixtures jul-dic 2024 (Apertura): {fixtures_clausura}")
        print(f"   Rounds de muestra: {list(rounds)[:5]}")

        report_lines.append(f"Liga MX id={lid}, temporada={CURRENT_SEASON}:\n")
        report_lines.append(f"- Fixtures enero–julio 2024: **{fixtures_apertura}** (Clausura)")
        report_lines.append(f"- Fixtures julio–diciembre 2024: **{fixtures_clausura}** (Apertura)")
        report_lines.append(f"- Rounds de muestra: `{list(rounds)[:8]}`")
        report_lines.append("")
        report_lines.append("> **Conclusión:** API-Football agrupa Apertura y Clausura bajo una misma")
        report_lines.append("> temporada (`year`). Los torneos se distinguen por rango de fechas o por")
        report_lines.append("> el campo `round`. El campo `Season.Year` es suficiente para la ingesta inicial;")
        report_lines.append("> si se necesita distinguir torneos, agregar un campo `Tournament` a `Season` (ver P-003 en decisions.md).")
    else:
        report_lines.append("Liga MX no encontrada en la búsqueda anterior.\n")

    # ── Cobertura detallada ───────────────────────────────────────────────────
    print("\n5. Cobertura detallada de fixtures/stats/odds...")
    report_lines.append("\n## 5. Cobertura detallada por liga\n")

    for league in found_leagues:
        cov = league.get("coverage", {})
        fix_cov = cov.get("fixtures", {})
        report_lines.append(f"### {league['name']}\n")
        report_lines.append(f"| Endpoint | Disponible |")
        report_lines.append(f"|---|---|")
        report_lines.append(f"| fixtures/events | {'✓' if fix_cov.get('events') else '✗'} |")
        report_lines.append(f"| fixtures/lineups | {'✓' if fix_cov.get('lineups') else '✗'} |")
        report_lines.append(f"| fixtures/statistics | {'✓' if fix_cov.get('statistics_fixtures') else '✗'} |")
        report_lines.append(f"| teams/statistics | {'✓' if cov.get('players') else '✗'} |")
        report_lines.append(f"| standings | {'✓' if cov.get('standings') else '✗'} |")
        report_lines.append(f"| top_scorers | {'✓' if cov.get('top_scorers') else '✗'} |")
        report_lines.append(f"| odds | {'✓' if cov.get('odds') else '✗'} |")
        report_lines.append(f"| predictions | {'✓' if cov.get('predictions') else '✗'} |")
        report_lines.append("")

    # ── Estrategia de solicitudes ─────────────────────────────────────────────
    report_lines.append("## 6. Estrategia de uso de solicitudes\n")
    report_lines.append(f"- **Límite diario:** {req_limit_day} requests.")
    report_lines.append("- **Histórico (una sola vez):** importar fixtures de temporadas pasadas paginando por liga/temporada.")
    report_lines.append("- **Actualización incremental:** consultar solo partidos en estado `NS` (Not Started), `LIVE` o `HT`")
    report_lines.append("  y actualizar únicamente los que cambien de estado.")
    report_lines.append("- **Paginación:** leer `paging.total` antes de iterar. Cada página consume 1 request.")
    report_lines.append("- **No re-consultar histórico:** guardar `RawProviderResponse` para no repetir llamadas.")
    report_lines.append("")

    # ── Escribir archivo ──────────────────────────────────────────────────────
    out_path = Path(__file__).parents[2] / "docs" / "api-football-coverage.md"
    out_path.write_text("\n".join(report_lines), encoding="utf-8")
    print(f"\n✓ Reporte guardado en {out_path}")
    print(f"  Requests usados en esta verificación: ~{req_current} → ver estado actualizado en la cuenta")


if __name__ == "__main__":
    main()
