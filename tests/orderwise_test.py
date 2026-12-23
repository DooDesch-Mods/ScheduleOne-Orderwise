"""In-game checks for Orderwise. Needs a test slot with save 5 loaded and the Debug DLL.

    python -I tests/orderwise_test.py <slot> [--shots <folder>]

Every check prints PASS or FAIL; exit 1 when one failed. The deals are written offers accepted through the game,
so the run changes the loaded save in memory only.
"""
import os
import re
import shutil
import subprocess
import sys
import time

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
# check048.ps1 points this at s1beta.py, which knows the 0.4.8 slot.
S1 = os.environ.get("ORDERWISE_S1") or os.path.join(ROOT, "Workspace", "tools", "bridge", "s1.py")
SLOT = sys.argv[1]
SHOTS = sys.argv[sys.argv.index("--shots") + 1] if "--shots" in sys.argv else None
RESULTS = []


def s1(*args, timeout=90):
    proc = subprocess.run([sys.executable, "-I", "-X", "utf8", S1, "--slot", SLOT, *args], capture_output=True, text=True,
                          encoding="utf-8", errors="replace", timeout=timeout)
    return (proc.stdout or "") + (proc.stderr or "")


def run(command, settle=0.8):
    out = s1("run", "orderwise " + command)
    time.sleep(settle)
    return out


def dump():
    out = s1("run", "orderwise dump")
    lines = [l for l in out.splitlines() if "[Dev]" in l and "[Unity]" not in l]
    state = {}
    for line in lines:
        if "state " in line:
            state = dict(re.findall(r"(\w+)=([\w.]+)", line.split("state ", 1)[1]))
    block = [m.group(1) for m in (re.search(r'\[Dev\] block "(.*)"', l) for l in lines) if m]
    return state, block, out


def plain(text):
    return re.sub(r"<[^>]+>", "", text)


def check(name, ok, detail=""):
    RESULTS.append(bool(ok))
    print(("PASS  " if ok else "FAIL  ") + name + ("  - " + detail if detail else ""), flush=True)


def log(pattern):
    return [l for l in s1("log", "-n", "100000").splitlines() if re.search(pattern, l)]


def shot(name):
    if not SHOTS:
        return
    out = s1("shot")
    found = re.findall(r"[A-Za-z]:[^\r\n\"]+\.(?:png|jpg)", out)
    if found:
        os.makedirs(SHOTS, exist_ok=True)
        shutil.copy(found[-1].strip(), os.path.join(SHOTS, name + ".png"))
        print("shot  " + name)
    else:
        print("warn  no screenshot for " + name + ": " + out.strip()[:200])


run("reset", 6)
run("set enabled on")
run("set threshold 4")
run("set carried on")
run("set sounds on")
run("set animations on")

run("deals 3", 2.5)
state, block, out = dump()
check("three deals keep the normal list", state.get("bundled") == "False" and state.get("parked") == "0"
      and state.get("deals") == "3", str(state) or out[-400:])
shot("1-three-deals")

run("deals 4", 2.5)
state, block, out = dump()
check("seven deals become one block", state.get("bundled") == "True" and state.get("parked") == state.get("deals") == "7",
      str(state) or out[-400:])
text = [plain(t) for t in block]
check("block has title, product lines, next deal and the rest",
      any(t.startswith("7 ") for t in text) and any(re.match(r"0 / \d+ ", t) for t in text)
      and any("Next:" in t or "Nächstes" in t for t in text) and any("+6 " in t for t in text), " | ".join(text))
shot("2-bundled")

run("give 0", 1.5)
state, block, out = dump()
text = [plain(t) for t in block]
full = [t for t in text if re.match(r"(\d+) / \1 ", t)]
check("carried product fills its line", len(full) >= 1, " | ".join(text))
check("a filled line plays its sound", log(r"\[Sound\] done"))
shot("3-filled")

run("key", 1.5)
state, block, out = dump()
check("the key unfolds the normal list", state.get("expanded") == "True" and state.get("bundled") == "False"
      and state.get("parked") == "0", str(state))
shot("4-unfolded")

run("key", 1.5)
state, block, out = dump()
check("the key folds it again", state.get("bundled") == "True" and state.get("parked") == state.get("deals"), str(state))

pops = len(log(r"\[Sound\] pop"))
run("deals 1", 2.5)
state, block, out = dump()
check("a new deal joins the block", state.get("parked") == "8" and any("+7 " in plain(t) for t in block), str(state))
check("a new deal plays its sound", len(log(r"\[Sound\] pop")) > pops)

run("set carried off")
state, block, out = dump()
check("without the carried setting lines show amounts only",
      any(re.match(r"\d+x ", plain(t)) for t in block) and not any(re.match(r"\d+ / \d+ ", plain(t)) for t in block),
      " | ".join(plain(t) for t in block))
run("set carried on")

run("set animations off")
run("set carried off")
run("set carried on", 1.5)
state, block, out = dump()
check("with animations off the block is unchanged", state.get("bundled") == "True" and state.get("parked") == state.get("deals"),
      str(state))
run("set animations on")

run("set enabled off")
state, block, out = dump()
check("switched off restores every entry", state.get("bundled") == "False" and state.get("parked") == "0", str(state))
run("set enabled on")

run("deals 25", 4)
state, block, out = dump()
check("many deals stay cheap to read", state.get("bundled") == "True" and float(state.get("refresh", "99ms")[:-2]) < 8.0,
      str(state))
shot("5-many")

run("done %d" % (int(state.get("deals", "3")) - 3), 6)
state, block, out = dump()
check("below the threshold the normal list is back", state.get("deals") == "3" and state.get("bundled") == "False"
      and state.get("parked") == "0", str(state))
shot("6-back-to-list")

errors = log(r"\[Orderwise\].*(stopped|could not|no display name|FAILED|Exception)")
check("no Orderwise errors in the log", not errors, "\n".join(errors[:5]))

failed = RESULTS.count(False)
print("===== %d PASS, %d FAIL" % (len(RESULTS) - failed, failed))
sys.exit(1 if failed else 0)
