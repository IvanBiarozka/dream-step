#!/usr/bin/env python3
"""T12a: turns the lag probe CSVs of Tools/run_lag_baseline.sh into one Markdown table.

Every profile directory holds server-*.csv (true positions, swings and throws as the server resolved them) and
client-*.csv (where each client drew the opponent, and what its own swings and throws met on its screen).
Positions carry the UTC wall clock in ms, so on one machine a drawn position can be compared with where the
server had that player at the same moment.

Usage: python3 Tools/lag_baseline.py Logs/lag
"""
import bisect
import csv
import glob
import math
import os
import sys

EDGE_MS = 2000.0          # skip the first and last seconds: spawn, connection, shutdown
MAX_GAP_MS = 100.0        # a drawn sample needs server samples around it
DELAY_SEARCH_MS = range(0, 401, 2)
PROFILE_ORDER = ["rtt0", "rtt50", "rtt100", "rtt150", "rtt100-clean", "rtt100-jitter30", "rtt100-loss3"]


def read(path):
    positions = {}
    swings = {}
    throws = {}

    with open(path, newline="") as handle:
        for row in csv.reader(handle):
            kind = row[0]

            if kind == "pos":
                owner = int(row[1])
                positions.setdefault(owner, []).append((float(row[2]), float(row[3]), float(row[4]), float(row[5])))
            elif kind == "swing":
                swings[(int(row[1]), int(row[2]))] = row[3] == "1"
            elif kind == "throw":
                throws[(int(row[1]), int(row[2]))] = float(row[3])

    for track in positions.values():
        track.sort()

    return positions, swings, throws


def server_at(track, times, at_ms):
    """Server position of one player at a wall-clock moment, blended between its tick samples."""
    i = bisect.bisect_left(times, at_ms)

    if i == 0 or i >= len(times):
        return None

    before = track[i - 1]
    after = track[i]

    if after[0] - before[0] > MAX_GAP_MS:
        return None

    t = (at_ms - before[0]) / (after[0] - before[0]) if after[0] > before[0] else 0.0
    return tuple(before[k] + (after[k] - before[k]) * t for k in (1, 2, 3))


def distance(a, b):
    return math.sqrt(sum((a[k] - b[k]) ** 2 for k in range(3)))


def percentile(values, share):
    if not values:
        return float("nan")

    ordered = sorted(values)
    return ordered[min(len(ordered) - 1, int(share * len(ordered)))]


def visual_errors(server_positions, client_positions, delay_ms):
    errors = []

    for owner, drawn in client_positions.items():
        track = server_positions.get(owner)

        if not track:
            continue

        times = [sample[0] for sample in track]
        start = times[0] + EDGE_MS
        end = times[-1] - EDGE_MS

        for sample in drawn:
            if not start <= sample[0] <= end:
                continue

            truth = server_at(track, times, sample[0] - delay_ms)

            if truth is not None:
                errors.append(distance(sample[1:], truth))

    return errors


def analyse(directory):
    servers = glob.glob(os.path.join(directory, "server-*.csv"))
    clients = glob.glob(os.path.join(directory, "client-*.csv"))

    if not servers or not clients:
        return None

    server_positions, server_swings, server_throws = read(servers[0])
    drawn_errors = []
    seen_delays = []
    swing_table = {"both": 0, "ghost": 0, "missed": 0, "neither": 0}
    throw_differences = []

    for path in clients:
        client_positions, client_swings, client_throws = read(path)
        drawn_errors += visual_errors(server_positions, client_positions, 0)
        mean_by_delay = []

        for delay in DELAY_SEARCH_MS:
            errors = visual_errors(server_positions, client_positions, delay)

            if errors:
                mean_by_delay.append((sum(errors) / len(errors), delay))

        if mean_by_delay:
            seen_delays.append(min(mean_by_delay)[1])

        for key, seen in client_swings.items():
            if key not in server_swings:
                continue

            real = server_swings[key]
            swing_table["both" if seen and real else "ghost" if seen else "missed" if real else "neither"] += 1

        for key, seen_offset in client_throws.items():
            if key in server_throws:
                throw_differences.append(abs(seen_offset - server_throws[key]))

    return {
        "drawn_mean_cm": 100 * sum(drawn_errors) / len(drawn_errors) if drawn_errors else float("nan"),
        "drawn_p95_cm": 100 * percentile(drawn_errors, 0.95),
        "samples": len(drawn_errors),
        "seen_delay_ms": sum(seen_delays) / len(seen_delays) if seen_delays else float("nan"),
        "swings": swing_table,
        "throw_mean_cm": 100 * sum(throw_differences) / len(throw_differences) if throw_differences else float("nan"),
        "throw_p95_cm": 100 * percentile(throw_differences, 0.95),
        "throws": len(throw_differences),
    }


def main():
    root = sys.argv[1] if len(sys.argv) > 1 else "Logs/lag"
    names = [name for name in PROFILE_ORDER if os.path.isdir(os.path.join(root, name))]
    names += sorted(n for n in os.listdir(root) if os.path.isdir(os.path.join(root, n)) and n not in names)

    print("| Профиль | Отставание видимого соперника, мс | Ошибка позиции, см (сред. / p95) | "
          "Удары: совпало / «на экране попал, сервер нет» / «на экране мимо, сервер попал» | "
          "Сюрикен: сдвиг прицела, см (сред. / p95) |")
    print("|---|---|---|---|---|")

    for name in names:
        result = analyse(os.path.join(root, name))

        if result is None:
            print(f"| {name} | нет данных | | | |")
            continue

        swings = result["swings"]
        total = sum(swings.values())
        agreed = swings["both"] + swings["neither"]
        swing_text = (f"{agreed}/{total} ({100 * agreed / total:.0f}%) / {swings['ghost']} / {swings['missed']}"
                      if total else "нет ударов")
        print(f"| {name} | {result['seen_delay_ms']:.0f} | {result['drawn_mean_cm']:.1f} / "
              f"{result['drawn_p95_cm']:.1f} ({result['samples']} точек) | {swing_text} | "
              f"{result['throw_mean_cm']:.1f} / {result['throw_p95_cm']:.1f} ({result['throws']}) |")


if __name__ == "__main__":
    main()
