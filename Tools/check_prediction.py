#!/usr/bin/env python3
"""Checks the logs of one Tools/run_spike.sh run against the T07 prediction criteria.

Usage: Tools/check_prediction.py [run-dir ...]   (default: every directory in Logs/spike)
Criteria (RTT about 100 ms, loss 1%):
  - at most 1% of reconciles above EPSILON and no single error above MAX_ERROR;
  - after the bots stop, the owner's own state and the server state agree within EPSILON;
  - every mechanic was exercised through the network (coverage counters above zero).
Exit code 0 when all runs pass.
"""
import glob
import os
import re
import sys

EPSILON = 0.01
MAX_ERROR = 0.25
MAX_OVER_EPSILON_FRACTION = 0.01
EVEN_OWNER_COVERAGE = ("dash", "slide", "block", "swing")
ODD_OWNER_COVERAGE = ("wallRun",)

RECONCILES = re.compile(r"reconciles=(\d+) overEpsilon\([^)]*\)=(\d+) noHistory=\d+ meanError=[\d.]+m maxError=([\d.]+)m")
FINAL = re.compile(r"\[Spike\] final role=(\w+) owner=(\d+) pos=(-?[\d.]+),(-?[\d.]+),(-?[\d.]+)")
ADAPTER = re.compile(r"^adapter owner=(\d+) isOwner=(\w+)")
COVERAGE = re.compile(r"^coverage (.*)$")


def read(path):
    with open(path, errors="replace") as handle:
        return handle.read()


def parse_finals(text):
    return {int(m.group(2)): tuple(float(m.group(i)) for i in (3, 4, 5)) for m in FINAL.finditer(text)}


def owner_coverage(text):
    """Coverage counters of the adapter the client owns."""
    owner = None
    result = {}
    for line in text.splitlines():
        adapter = ADAPTER.match(line)
        if adapter:
            owner = int(adapter.group(1)) if adapter.group(2) == "True" else None
            continue
        coverage = COVERAGE.match(line)
        if coverage and owner is not None:
            result[owner] = {k: int(v) for k, v in (pair.split("=") for pair in coverage.group(1).split())}
    return result


def check_run(directory):
    problems = []
    server = parse_finals(read(os.path.join(directory, "server.log")))
    clients = sorted(glob.glob(os.path.join(directory, "client*.log")))
    if not server:
        problems.append("server log has no final positions")
    for path in clients:
        name = os.path.basename(path)
        text = read(path)
        match = RECONCILES.search(text)
        if not match:
            problems.append(f"{name}: no reconcile report")
            continue
        total, over, worst = int(match.group(1)), int(match.group(2)), float(match.group(3))
        if total == 0 or over / total > MAX_OVER_EPSILON_FRACTION or worst > MAX_ERROR:
            problems.append(f"{name}: reconciles={total} over={over} max={worst:.4f}m")
        finals = parse_finals(text)
        coverage = owner_coverage(text)
        for owner, position in finals.items():
            if owner not in server:
                problems.append(f"{name}: server has no final position for owner {owner}")
                continue
            gap = max(abs(a - b) for a, b in zip(position, server[owner]))
            if gap > EPSILON:
                problems.append(f"{name}: owner {owner} client/server final gap {gap:.4f}m")
            needed = EVEN_OWNER_COVERAGE if owner % 2 == 0 else ODD_OWNER_COVERAGE
            for key in needed:
                if coverage.get(owner, {}).get(key, 0) == 0:
                    problems.append(f"{name}: owner {owner} never exercised {key}")
        if not finals:
            problems.append(f"{name}: no final position logged")
    return problems


def main(argv):
    directories = argv[1:] or sorted(glob.glob(os.path.join("Logs", "spike", "*")))
    failed = False
    for directory in directories:
        problems = check_run(directory)
        status = "PASS" if not problems else "FAIL"
        print(f"{status}: {directory}")
        for problem in problems:
            print("  " + problem)
        failed = failed or bool(problems)
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv))
