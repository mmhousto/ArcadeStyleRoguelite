"""
Reads a bot balance sweep (Logs/Playtests/sweep-*.csv, written by the BotBalanceSweep PlayMode
test) and says whether the base game looks too easy, too hard or about right.

The bot is much better than a person: it checks 216 dashes every 0.04 s and never misreads the
screen. So the targets below are for the bot, set so that a game the bot finds "about right"
is still a real challenge for players:

    Clear rate        60-90 %   (above 90 with few hits: too easy; below 50: too hard)
    Deaths in Sector 1  <= 10 % of runs
    Winning run time  5-8 min   (design target about 6 min, GameDesign.md)
    Hits per win      2-6       (0-1 means nothing threatened it)

Usage (from the repository root):
    python3 Tools/analyze_playtests.py                 # newest sweep in Logs/Playtests
    python3 Tools/analyze_playtests.py path/to/sweep.csv
Prints a Markdown report and saves it next to the CSV as sweep-...-analysis.md.
"""
import csv
import glob
import math
import os
import statistics
import sys
from collections import Counter

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FOLDER = os.path.join(ROOT, "Logs", "Playtests")

CLEAR_TOO_EASY = 0.90
CLEAR_LOW = 0.60
CLEAR_TOO_HARD = 0.50
SECTOR1_DEATHS_MAX = 0.10
WIN_MINUTES = (5.0, 8.0)
WIN_HITS = (2.0, 6.0)


def newest_sweep():
    files = [f for f in glob.glob(os.path.join(FOLDER, "sweep-*.csv"))]
    if not files:
        sys.exit("No sweep CSV in Logs/Playtests. Run the BotBalanceSweep PlayMode test first.")
    return max(files, key=os.path.getmtime)


def numbers(cell):
    return [float(x) for x in cell.split(";") if x.strip()]


def load(path):
    with open(path, newline="", encoding="utf-8") as f:
        rows = list(csv.DictReader(f))
    for r in rows:
        r["victory"] = r["victory"] == "1"
        for key in ("sector_reached", "sectors_cleared", "wave", "boss_phase", "hits", "shields_at_boss",
                    "shield_ricochets", "sparks", "shop_purchases", "score", "kills", "best_combo"):
            r[key] = int(float(r[key] or 0))
        r["run_seconds"] = float(r["run_seconds"] or 0)
        r["boss_arrivals"] = numbers(r["boss_arrivals"])
        r["boss_defeats"] = numbers(r["boss_defeats"])
        r["hits_by_sector"] = [int(x) for x in numbers(r["hits_by_sector"])]
    return rows


def wilson(successes, n, z=1.96):
    """95% confidence interval for a rate, so 50 runs aren't over-read."""
    if n == 0:
        return 0.0, 0.0
    p = successes / n
    centre = (p + z * z / (2 * n)) / (1 + z * z / n)
    margin = z * math.sqrt(p * (1 - p) / n + z * z / (4 * n * n)) / (1 + z * z / n)
    return max(0.0, centre - margin), min(1.0, centre + margin)


def minutes(seconds):
    return "%d:%02d" % (seconds // 60, seconds % 60)


def median(values):
    return statistics.median(values) if values else 0.0


def death_place(r):
    """Where a run ended: 'Sector N boss (NAME)' or 'Sector N waves'."""
    died_at_boss = r["outcome"].startswith("DIED AT ")
    return "Sector %d %s" % (r["sector_reached"], ("boss (%s)" % r["boss"].title()) if died_at_boss else "waves")


def hit_cause(entry):
    # "wave 3: dart shot (energy 1.0, decision ...)" -> "dart shot"
    text = entry.split(":", 1)[-1]
    return text.split("(")[0].strip() or "?"


def hit_place(entry):
    return entry.split(":", 1)[0].strip()


def analyze(rows):
    n = len(rows)
    wins = [r for r in rows if r["victory"]]
    losses = [r for r in rows if not r["victory"]]
    clear = len(wins) / n
    low, high = wilson(len(wins), n)
    sector1_deaths = sum(1 for r in losses if r["sector_reached"] == 1) / n
    win_minutes = median([r["run_seconds"] for r in wins]) / 60
    loss_minutes = median([r["run_seconds"] for r in losses]) / 60
    win_hits = statistics.mean([r["hits"] for r in wins]) if wins else 0.0

    out = []
    add = out.append
    add("# Ricomet balance sweep: %d bot runs" % n)
    add("")

    # Verdict first.
    reasons = []
    if clear < CLEAR_TOO_HARD or sector1_deaths > SECTOR1_DEATHS_MAX:
        verdict = "TOO HARD"
        if clear < CLEAR_TOO_HARD:
            reasons.append("the bot only clears %.0f%% of runs (target 60-90%%)" % (clear * 100))
        if sector1_deaths > SECTOR1_DEATHS_MAX:
            reasons.append("%.0f%% of runs end in Sector 1 (target 10%% or less)" % (sector1_deaths * 100))
    elif clear > CLEAR_TOO_EASY and win_hits < WIN_HITS[0]:
        verdict = "TOO EASY"
        reasons.append("the bot clears %.0f%% of runs and takes %.1f hits per win on average" % (clear * 100, win_hits))
    elif clear > CLEAR_TOO_EASY or win_hits < WIN_HITS[0]:
        verdict = "SLIGHTLY EASY"
        reasons.append("clear rate %.0f%%, %.1f hits per win" % (clear * 100, win_hits))
    elif clear < CLEAR_LOW:
        verdict = "SLIGHTLY HARD"
        reasons.append("clear rate %.0f%% is under the 60%% target" % (clear * 100))
    else:
        verdict = "ABOUT RIGHT"
        reasons.append("clear rate %.0f%% and %.1f hits per win are inside the targets" % (clear * 100, win_hits))
    if wins and not (WIN_MINUTES[0] <= win_minutes <= WIN_MINUTES[1]):
        reasons.append("winning runs take %s (target 5:00-8:00)" % minutes(win_minutes * 60))

    add("**Verdict: %s.** " % verdict + "; ".join(reasons).capitalize() + ".")
    add("")
    add("The bot plays far better than a person, so read this as: if the bot finds it about right, "
        "players will find it hard but fair; if the bot finds it too easy, skilled players will too.")
    add("")

    add("## Summary")
    add("")
    add("| | |")
    add("|---|---|")
    add("| Clear rate | %.0f%% (%d of %d; 95%% range %.0f-%.0f%%) |" % (clear * 100, len(wins), n, low * 100, high * 100))
    add("| Median winning run | %s |" % (minutes(win_minutes * 60) if wins else "-"))
    add("| Median losing run | %s |" % (minutes(loss_minutes * 60) if losses else "-"))
    add("| Hits per win (mean) | %.1f |" % win_hits)
    add("| Hits per loss (mean) | %s |" % ("%.1f" % statistics.mean([r["hits"] for r in losses]) if losses else "-"))
    add("| Shield ricochets per run | %.1f |" % statistics.mean([r["shield_ricochets"] for r in rows]))
    add("| Best combo (median) | %d |" % median([r["best_combo"] for r in rows]))
    add("| Score (median, wins) | %s |" % ("{:,}".format(int(median([r["score"] for r in wins]))) if wins else "-"))
    add("")

    add("## Where runs end")
    add("")
    places = Counter(death_place(r) for r in losses)
    add("| Ended at | Runs | Share of all runs |")
    add("|---|---|---|")
    add("| Cleared the run | %d | %.0f%% |" % (len(wins), clear * 100))
    for place, count in sorted(places.items(), key=lambda kv: (-kv[1], kv[0])):
        add("| %s | %d | %.0f%% |" % (place, count, count / n * 100))
    add("")

    # Survival per sector: of the runs that reached it, how many cleared it.
    add("## Sector by sector")
    add("")
    add("| Sector | Reached | Cleared | Survival | Hits per run there | Boss arrives (median) | Boss beaten (median) |")
    add("|---|---|---|---|---|---|---|")
    sectors = max(r["sector_reached"] for r in rows)
    for s in range(1, sectors + 1):
        reached = [r for r in rows if r["sector_reached"] >= s]
        cleared = [r for r in rows if r["sectors_cleared"] >= s]
        hits = [r["hits_by_sector"][s - 1] if len(r["hits_by_sector"]) >= s else 0 for r in reached]
        arrivals = [r["boss_arrivals"][s - 1] for r in reached if len(r["boss_arrivals"]) >= s]
        defeats = [r["boss_defeats"][s - 1] for r in cleared if len(r["boss_defeats"]) >= s]
        add("| %d | %d | %d | %.0f%% | %.1f | %s | %s |" % (
            s, len(reached), len(cleared), (len(cleared) / len(reached) * 100) if reached else 0,
            statistics.mean(hits) if hits else 0,
            minutes(median(arrivals)) if arrivals else "-", minutes(median(defeats)) if defeats else "-"))
    add("")

    add("## What hits the bot")
    add("")
    causes = Counter()
    places_hit = Counter()
    for r in rows:
        for entry in [e for e in r["hit_log"].split(" | ") if e.strip()]:
            causes[hit_cause(entry)] += 1
            places_hit[hit_place(entry)] += 1
    total_hits = sum(causes.values()) or 1
    add("| Cause | Hits | Share |")
    add("|---|---|---|")
    for cause, count in causes.most_common(10):
        add("| %s | %d | %.0f%% |" % (cause, count, count / total_hits * 100))
    add("")
    add("Most dangerous moments: " + ", ".join("%s (%d)" % kv for kv in places_hit.most_common(6)) + ".")
    add("")

    add("## Upgrades")
    add("")
    def pick_counts(group):
        c = Counter()
        for r in group:
            for p in {p.strip() for p in r["upgrades"].split(";") if p.strip() and not p.strip().startswith("shop:")}:
                c[p.split(" (")[0]] += 1
        return c
    win_picks, loss_picks = pick_counts(wins), pick_counts(losses)
    add("| Upgrade | In wins | In losses |")
    add("|---|---|---|")
    for name, _ in (win_picks + loss_picks).most_common(12):
        add("| %s | %.0f%% | %s |" % (name, win_picks[name] / max(1, len(wins)) * 100,
                                     "%.0f%%" % (loss_picks[name] / len(losses) * 100) if losses else "-"))
    add("")

    add("## Suggestions")
    add("")
    tips = []
    if verdict in ("TOO EASY", "SLIGHTLY EASY"):
        tips.append("Raise pressure where the bot coasts: more enemies or faster spawns in Sectors 2-3, "
                    "or more boss health, in `PrototypeTuning` / the sector definitions.")
    if verdict in ("TOO HARD", "SLIGHTLY HARD"):
        worst = places.most_common(1)[0][0] if places else None
        if worst:
            tips.append("Most deaths are at %s; soften that first (fewer or slower enemies, longer boss telegraphs, "
                        "an extra Repair in the shop before it)." % worst)
    if sector1_deaths > SECTOR1_DEATHS_MAX:
        tips.append("Sector 1 should almost never kill the bot: new players learn there. Ease its waves.")
    for s in range(1, sectors + 1):
        reached = [r for r in rows if r["sector_reached"] >= s]
        cleared = [r for r in rows if r["sectors_cleared"] >= s]
        if reached and len(cleared) / len(reached) < 0.6:
            tips.append("Sector %d is a wall (%.0f%% survival). Check its boss and last wave."
                        % (s, len(cleared) / len(reached) * 100))
    if wins and win_minutes < WIN_MINUTES[0]:
        tips.append("Wins are quick; longer waves or tougher bosses would bring runs toward 6 minutes.")
    if wins and win_minutes > WIN_MINUTES[1]:
        tips.append("Wins drag; shorter waves or less boss health would bring runs toward 6 minutes.")
    if causes:
        top, count = causes.most_common(1)[0]
        if count / total_hits > 0.35:
            tips.append("'%s' causes %.0f%% of all hits; check that it's readable and dodgeable." % (top, count / total_hits * 100))
    add("\n".join("- " + t for t in tips) if tips else "- Nothing stands out. Play a few runs yourself to confirm it feels right.")
    add("")
    return "\n".join(out)


def main():
    path = sys.argv[1] if len(sys.argv) > 1 else newest_sweep()
    rows = load(path)
    if not rows:
        sys.exit("The sweep file has no runs: " + path)
    report = analyze(rows)
    out_path = os.path.splitext(path)[0] + "-analysis.md"
    with open(out_path, "w", encoding="utf-8") as f:
        f.write(report)
    print(report)
    print("Saved " + os.path.relpath(out_path, ROOT))


if __name__ == "__main__":
    main()
