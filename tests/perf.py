"""Frame cost of Orderwise under load. Needs a test slot with save 5, the Debug DLL and the Snitch mod.

    python -I tests/perf.py <slot>

Measures the mod's own sections with Snitch while deals arrive, lines fill and the block folds, and compares the
frame times with the mod switched off. Exit 1 when a section is over budget or nothing was measured.
"""
import json
import os
import re
import subprocess
import sys
import time

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
S1 = os.path.join(ROOT, "Workspace", "tools", "bridge", "s1.py")
SLOT = sys.argv[1]
# Budgets in milliseconds: the mean a frame pays, and the worst single call (60 fps has 16.7 ms).
MEAN_BUDGET = 0.5
MAX_BUDGET = 8.0


def s1(*args, timeout=90):
    proc = subprocess.run([sys.executable, "-I", "-X", "utf8", S1, "--slot", SLOT, *args], capture_output=True,
                          text=True, encoding="utf-8", errors="replace", timeout=timeout)
    return (proc.stdout or "") + (proc.stderr or "")


def run(command, settle=0.0):
    out = s1("run", command)
    time.sleep(settle)
    return out


def frames(seconds, during=None):
    """Frame-time statistics over some seconds, with commands sent while they are taken."""
    proc = subprocess.Popen([sys.executable, "-I", "-X", "utf8", S1, "--slot", SLOT, "frames", str(seconds)],
                            stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, encoding="utf-8",
                            errors="replace")
    started = time.time()
    while during and time.time() - started < seconds - 1:
        for command in during:
            if time.time() - started >= seconds - 1:
                break
            run(command, 0.6)
    out = proc.communicate(timeout=120)[0]
    try:
        return json.loads(out[out.index("{"):])
    except ValueError:
        print("warn  no frame statistics: " + out.strip()[:300])
        return {}


def sections():
    out = run("snitch sections", 0.5)
    found = {}
    for label, mean, calls, worst in re.findall(
            r"(Orderwise\.\w+)\s+([\d.,]+) ms/f\s+[\d.,]+%\s+([\d.,]+) calls/f\s+\(max ([\d.,]+)\)", out):
        number = lambda text: float(text.replace(",", "."))
        found[label] = (number(mean), number(worst), number(calls))
    return found


run("orderwise set enabled on")
run("orderwise set threshold 4")
run("orderwise set sounds on")
run("orderwise set animations on")
run("settime 700")
run("orderwise deals 30", 4)
run("snitch start", 3)

# Everything that animates, again and again: a new deal, a filled line, unfolding and folding.
busy = ["orderwise deals 1", "orderwise give 0", "orderwise key", "orderwise key", "orderwise deals 1",
        "orderwise give 1"]
worst = {}
for round_number in (1, 2, 3):
    print("frames busy " + str(round_number) + "  " + json.dumps(frames(8, busy)), flush=True)
    for label, (mean, peak, calls) in sections().items():
        before = worst.get(label, (0.0, 0.0))
        worst[label] = (max(before[0], mean), max(before[1], peak))

print("frames block idle  " + json.dumps(frames(8)), flush=True)
print(run("snitch frame", 0.5).strip())
run("orderwise set animations off", 1)
print("frames block, animations off  " + json.dumps(frames(8)), flush=True)
run("orderwise set animations on")
run("orderwise set enabled off", 2)
print("frames mod off  " + json.dumps(frames(8)), flush=True)
run("orderwise set enabled on")
run("snitch stop")

ok = bool(worst)
if not worst:
    print("FAIL  no Orderwise section was measured")
for label, (mean, peak) in sorted(worst.items()):
    within = mean <= MEAN_BUDGET and peak <= MAX_BUDGET
    ok = ok and within
    print(("PASS  " if within else "FAIL  ") + f"{label}: worst mean {mean:.3f} ms/frame, worst call {peak:.3f} ms")
sys.exit(0 if ok else 1)
