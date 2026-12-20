"""
Verifica cobertura y estructura de la API de Sportmonks v3.
Genera docs/sportmonks-coverage.md con los resultados reales.

Uso:
    source .venv/bin/activate
    python scripts/ingestion/verify_sportmonks.py
"""

import json
import os
import sys
from datetime import datetime, timezone
from pathlib import Path

import requests
from dotenv import load_dotenv

load_dotenv(Path(__file__).parents[2] / ".env")

API_KEY  = os.environ.get("Sportmonks__ApiKey", "")
BASE_URL = os.environ.get("Sportmonks__BaseUrl", "https://api.sportmonks.com/v3/football").rstrip("/")

if not API_KEY or API_KEY == "replace_me":
    sys.exit("ERROR: Sportmonks__ApiKey no está configurada en .env")

HEADERS = {"Authorization": API_KEY}

LEAGUES_OF_INTEREST = [
    {"name": "Premier League", "country": "England"},
    {"name": "La Liga",        "country": "Spain"},
    {"name": "Liga MX",        "country": "Mexico"},
    {"name": "Serie A",        "country": "Italy"},
]


def get(path: str, params: dict | None = None) -> dict:
    r = requests.get(f"{BASE_URL}/{path.lstrip('/')}", headers=HEADERS, params=params or {}, timeout=15)
    r.raise_for_status()
    return r.json()


def main():
    print("=== Verificación de Sportmonks v3 ===\n")
    report = []
    report.append("# Cobertura Sportmonks v3")
    report.append(f"\n> Generado el {datetime.now(timezone.utc).strftime('%Y-%m-%d %H:%M UTC')}\n")

    # ── Suscripción ─────────────────────────────────────────────────────────
    print("1. Estado de la suscripción...")
    sub = get("my-plan")
    plan_data = sub.get("data", {})
    plan_name = plan_data.get("plan", "desconocido") if isinstance(plan_data, dict) else str(plan_data)
    print(f"   Respuesta: {json.dumps(sub, indent=2)[:500]}")

    report.append("## 1. Suscripción\n")
    report.append(f"```json\n{json.dumps(sub, indent=2)[:800]}\n```\n")

    # ── Temporadas disponibles ───────────────────────────────────────────────
    print("\n2. Temporadas disponibles...")
    seasons_resp = get("seasons", {"per_page": 50})
    seasons_data = seasons_resp.get("data", [])
    seasons_years = sorted(set(s.get("name", "")[:4] for s in seasons_data if s.get("name")))
    print(f"   Total temporadas: {len(seasons_data)}")
    print(f"   Años encontrados: {seasons_years[-10:]}")

    report.append("## 2. Temporadas\n")
    report.append(f"- Total en respuesta: {len(seasons_data)}")
    report.append(f"- Años recientes: `{seasons_years[-10:]}`\n")

    # Paginación de temporadas
    pagination = seasons_resp.get("pagination", {})
    total_seasons = pagination.get("total", len(seasons_data))
    report.append(f"- Total (paginación): {total_seasons}\n")

    # ── Buscar ligas de interés ──────────────────────────────────────────────
    print("\n3. Buscando ligas de interés...")
    report.append("## 3. Ligas de interés\n")
    report.append("| Liga | País | league_id | Cobertura |")
    report.append("|---|---|---|---|")

    found_leagues = []
    leagues_resp = get("leagues", {"per_page": 100})
    all_leagues  = leagues_resp.get("data", [])

    # Si hay más páginas, traer todo
    total_pages = leagues_resp.get("pagination", {}).get("last_page", 1)
    for page in range(2, total_pages + 1):
        more = get("leagues", {"per_page": 100, "page": page})
        all_leagues.extend(more.get("data", []))

    print(f"   Total ligas disponibles: {len(all_leagues)}")

    for target in LEAGUES_OF_INTEREST:
        matches = [
            l for l in all_leagues
            if target["name"].lower() in l.get("name", "").lower()
            or (target.get("country") and
                target["country"].lower() in l.get("country", {}).get("name", "").lower()
                if isinstance(l.get("country"), dict)
                else target["country"].lower() in str(l.get("country", "")).lower())
        ]
        if not matches:
            print(f"   ✗ {target['name']} — no encontrada")
            report.append(f"| {target['name']} | {target['country']} | NO ENCONTRADA | — |")
        else:
            for l in matches[:2]:
                lid = l.get("id")
                lname = l.get("name")
                print(f"   ✓ {lname} (id={lid})")
                found_leagues.append({"id": lid, "name": lname, "country": target["country"]})
                report.append(f"| {lname} | {target['country']} | {lid} | ver sección 4 |")

    # ── Fixtures de temporada actual ─────────────────────────────────────────
    print("\n4. Verificando fixtures de temporadas recientes...")
    report.append("\n## 4. Fixtures por liga y temporada\n")

    # Buscar seasons de 2025 y 2026
    seasons_2526 = [
        s for s in seasons_data
        if str(s.get("name", "")).startswith(("2025", "2026", "2024/2025", "2025/2026"))
    ]
    print(f"   Temporadas 2025/2026 encontradas: {[s.get('name') for s in seasons_2526[:10]]}")
    report.append(f"**Temporadas 2025/2026 disponibles:** `{[s.get('name') for s in seasons_2526[:10]]}`\n")

    for league in found_leagues[:3]:
        lid = league["id"]
        # Buscar fixtures de este league en temporadas recientes
        fix_resp = get("fixtures", {
            "filters": f"leagueId:{lid}",
            "per_page": 3,
            "include": "participants;scores;state"
        })
        fix_count = fix_resp.get("pagination", {}).get("total", 0)
        fix_sample = fix_resp.get("data", [])[:1]

        print(f"   {league['name']}: {fix_count} fixtures en la API")
        report.append(f"### {league['name']} (id={lid})\n")
        report.append(f"- Total fixtures en API: {fix_count}")

        if fix_sample:
            f = fix_sample[0]
            report.append(f"- Muestra de fixture: `{json.dumps(f, indent=2)[:400]}`")

        report.append("")

    # ── Estructura de un fixture ─────────────────────────────────────────────
    print("\n5. Estructura de fixture (sample)...")
    if found_leagues:
        fix_resp = get("fixtures", {
            "filters": f"leagueId:{found_leagues[0]['id']}",
            "per_page": 1,
            "include": "participants;scores;state;league;season"
        })
        sample = fix_resp.get("data", [])
        if sample:
            report.append("## 5. Estructura de un fixture (muestra)\n")
            report.append(f"```json\n{json.dumps(sample[0], indent=2)[:1500]}\n```\n")
            print(f"   Campos del fixture: {list(sample[0].keys())}")

    # ── Límites ──────────────────────────────────────────────────────────────
    report.append("## 6. Notas de integración\n")
    report.append("- Autenticación: header `Authorization: <API_KEY>`")
    report.append("- Paginación: campo `pagination.current_page` / `pagination.last_page`")
    report.append("- Includes: usar `?include=participants;scores;state` para obtener equipos y resultado en un solo request")
    report.append("- Filtros: `?filters=leagueId:X;seasonId:Y`")

    out = Path(__file__).parents[2] / "docs" / "sportmonks-coverage.md"
    out.write_text("\n".join(report), encoding="utf-8")
    print(f"\n✓ Reporte guardado en {out}")


if __name__ == "__main__":
    main()
