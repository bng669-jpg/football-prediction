"""
Predicción de partido en consola usando modelo Poisson.

Uso:
    python scripts/predict_console.py "Arsenal" "Manchester United"
    python scripts/predict_console.py "Real Madrid" "Barcelona"
    python scripts/predict_console.py          # corre demos predefinidos
"""

import sys
from pathlib import Path
import os
import numpy as np
from scipy.stats import poisson
import psycopg2
from dotenv import load_dotenv

load_dotenv(Path(__file__).parents[1] / ".env")

DB = dict(
    host=os.environ.get("DB_HOST", "localhost"),
    port=int(os.environ.get("DB_PORT", 5432)),
    dbname=os.environ.get("DB_NAME", "football"),
    user=os.environ.get("DB_USER", "football_app"),
    password=os.environ.get("DB_PASSWORD", "change_me"),
)

LAST_N = 15     # partidos históricos a considerar por equipo
MAX_GOALS = 8   # máximo goles en la matriz de probabilidades

PRIORITY_DEMOS = [
    ("Arsenal",           "Manchester United"),
    ("Manchester United", "Arsenal"),
    ("Real Madrid",       "Barcelona"),
    ("Barcelona",         "Real Madrid"),
    ("Atletico Madrid",   "Real Madrid"),
]


def get_team_home_stats(cur, team_name: str, league_name: str | None = None) -> dict | None:
    """Últimos LAST_N partidos como LOCAL del equipo."""
    cur.execute("""
        SELECT home_score, away_score
        FROM analytics.v_matches
        WHERE home_team_name ILIKE %s
          AND status = 'Finished'
          AND home_score IS NOT NULL
          AND (%s IS NULL OR league_name ILIKE %s)
        ORDER BY kickoff_utc DESC
        LIMIT %s
    """, (team_name, league_name, f"%{league_name}%" if league_name else None, LAST_N))
    rows = cur.fetchall()
    if not rows:
        return None
    scored  = [r[0] for r in rows]
    conceded = [r[1] for r in rows]
    return {
        "matches": len(rows),
        "avg_scored":   np.mean(scored),
        "avg_conceded": np.mean(conceded),
    }


def get_team_away_stats(cur, team_name: str, league_name: str | None = None) -> dict | None:
    """Últimos LAST_N partidos como VISITANTE del equipo."""
    cur.execute("""
        SELECT home_score, away_score
        FROM analytics.v_matches
        WHERE away_team_name ILIKE %s
          AND status = 'Finished'
          AND away_score IS NOT NULL
          AND (%s IS NULL OR league_name ILIKE %s)
        ORDER BY kickoff_utc DESC
        LIMIT %s
    """, (team_name, league_name, f"%{league_name}%" if league_name else None, LAST_N))
    rows = cur.fetchall()
    if not rows:
        return None
    scored   = [r[1] for r in rows]
    conceded = [r[0] for r in rows]
    return {
        "matches": len(rows),
        "avg_scored":   np.mean(scored),
        "avg_conceded": np.mean(conceded),
    }


def get_league_averages(cur, league_name: str) -> dict:
    """Promedio de goles del torneo completo (referencia del modelo)."""
    cur.execute("""
        SELECT AVG(home_score), AVG(away_score)
        FROM analytics.v_matches
        WHERE league_name ILIKE %s
          AND status = 'Finished'
          AND home_score IS NOT NULL
    """, (f"%{league_name}%",))
    row = cur.fetchone()
    return {
        "home_avg": float(row[0]) if row[0] else 1.5,
        "away_avg": float(row[1]) if row[1] else 1.2,
    }


def find_team_league(cur, team_name: str) -> str | None:
    """Detecta en qué liga jugó el equipo la mayoría de partidos."""
    cur.execute("""
        SELECT league_name, COUNT(*) AS n
        FROM analytics.v_matches
        WHERE (home_team_name ILIKE %s OR away_team_name ILIKE %s)
          AND status = 'Finished'
        GROUP BY league_name
        ORDER BY n DESC
        LIMIT 1
    """, (team_name, team_name))
    row = cur.fetchone()
    return row[0] if row else None


def poisson_matrix(lambda_home: float, lambda_away: float) -> np.ndarray:
    goals = np.arange(MAX_GOALS)
    home_probs = poisson.pmf(goals, lambda_home)
    away_probs = poisson.pmf(goals, lambda_away)
    return np.outer(home_probs, away_probs)


def predict(cur, home_name: str, away_name: str) -> dict | None:
    league_home = find_team_league(cur, home_name)
    league_away = find_team_league(cur, away_name)

    if not league_home and not league_away:
        return None

    league = league_home or league_away
    avgs   = get_league_averages(cur, league)

    home_stats = get_team_home_stats(cur, home_name, league)
    away_stats = get_team_away_stats(cur, away_name, league)

    if not home_stats or not away_stats:
        return None

    # Fuerzas relativas al promedio del torneo
    home_attack  = home_stats["avg_scored"]   / avgs["home_avg"]
    home_defense = home_stats["avg_conceded"] / avgs["away_avg"]
    away_attack  = away_stats["avg_scored"]   / avgs["away_avg"]
    away_defense = away_stats["avg_conceded"] / avgs["home_avg"]

    lambda_home = home_attack  * away_defense  * avgs["home_avg"]
    lambda_away = away_attack  * home_defense  * avgs["away_avg"]

    matrix = poisson_matrix(lambda_home, lambda_away)

    p_home = float(np.sum(np.tril(matrix, -1)))
    p_draw = float(np.sum(np.diag(matrix)))
    p_away = float(np.sum(np.triu(matrix, 1)))
    p_over = float(1 - np.sum([matrix[i, j]
                                for i in range(MAX_GOALS)
                                for j in range(MAX_GOALS)
                                if i + j <= 2]))
    p_btts = float(1 - np.sum(matrix[0, :]) - np.sum(matrix[:, 0]) + matrix[0, 0])

    # Marcadores más probables
    top_scores = sorted(
        [(i, j, matrix[i, j]) for i in range(5) for j in range(5)],
        key=lambda x: x[2], reverse=True
    )[:5]

    return {
        "home":        home_name.title(),
        "away":        away_name.title(),
        "league":      league,
        "lambda_home": lambda_home,
        "lambda_away": lambda_away,
        "home_matches": home_stats["matches"],
        "away_matches": away_stats["matches"],
        "p_home":      p_home,
        "p_draw":      p_draw,
        "p_away":      p_away,
        "p_over25":    p_over,
        "p_btts":      p_btts,
        "top_scores":  top_scores,
    }


def print_prediction(r: dict):
    bar = "─" * 54
    print(f"\n╔{bar}╗")
    print(f"║  {r['league']:<52}║")
    print(f"╠{bar}╣")
    print(f"║  {r['home']:>22}  vs  {r['away']:<22}  ║")
    print(f"║  {'Goles esperados':>22}  {'':4}  "
          f"{r['lambda_home']:.2f} - {r['lambda_away']:.2f}{'':14}║")
    print(f"╠{bar}╣")
    print(f"║  {'RESULTADO':^52}║")
    print(f"║  {'Victoria local':>22}       {r['p_home']*100:>5.1f}%            ║")
    print(f"║  {'Empate':>22}       {r['p_draw']*100:>5.1f}%            ║")
    print(f"║  {'Victoria visitante':>22}       {r['p_away']*100:>5.1f}%            ║")
    print(f"╠{bar}╣")
    print(f"║  {'MERCADOS':^52}║")
    print(f"║  {'Over 2.5 goles':>22}       {r['p_over25']*100:>5.1f}%            ║")
    print(f"║  {'Ambos anotan':>22}       {r['p_btts']*100:>5.1f}%            ║")
    print(f"╠{bar}╣")
    print(f"║  {'MARCADORES MÁS PROBABLES':^52}║")
    for h, a, p in r["top_scores"]:
        label = f"{h} - {a}"
        print(f"║  {label:>22}       {p*100:>5.1f}%            ║")
    print(f"║  {'(basado en últimos ' + str(LAST_N) + ' partidos)':^52}║")
    print(f"╚{bar}╝")


def main():
    args = sys.argv[1:]

    if len(args) == 2:
        pairs = [(args[0], args[1])]
    else:
        pairs = PRIORITY_DEMOS

    conn = psycopg2.connect(**DB)
    cur  = conn.cursor()

    found = 0
    for home, away in pairs:
        result = predict(cur, home, away)
        if result:
            print_prediction(result)
            found += 1
        else:
            print(f"\n  ⚠  Sin datos suficientes: {home} vs {away}")

    cur.close()
    conn.close()

    if found == 0:
        print("\nNo se encontraron equipos con datos históricos suficientes.")
        print("Verifica que los partidos estén importados (dotnet run Worker).")


if __name__ == "__main__":
    main()
