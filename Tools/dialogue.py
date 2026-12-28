"""The companion's lines: what there is, what is recorded, and a script to record from. Spends nothing and connects to nothing.

usage: python Tools/dialogue.py                 counts, and which lines have a recording
       python Tools/dialogue.py script file.csv  recording script: line id, category, urgency, text, performance, file name

The lines are in Assets/HumanityScattered/Data/Dialogue/companion.txt; the voice is described at the top of that file.
A recording is one file per line, named after the line id, in Assets/HumanityScattered/Audio/Voice, for example
fold_arrived.2.ogg (wav, ogg or mp3; mono, dry, about -20 LUFS). The next build uses it by itself. Git ignores the folder.
"""
import csv, pathlib, sys

ROOT = pathlib.Path(__file__).resolve().parent.parent
LINES, VOICE = ROOT / "Assets/HumanityScattered/Data/Dialogue/companion.txt", ROOT / "Assets/HumanityScattered/Audio/Voice"


def lines():
    event = None
    for l in LINES.read_text(encoding="utf8").splitlines():
        l = l.strip()
        if not l or l.startswith("#"): continue
        f = [x.strip() for x in l.lstrip("@").split("|")]
        if l.startswith("@"): event = f
        else: yield dict(id=f"{event[0]}.{f[0]}", category=event[1], urgency=event[2], text=f[1], performance=f[2])


def main():
    all_ = list(lines()); have = {p.stem for p in VOICE.glob("*") if p.suffix in (".wav", ".ogg", ".mp3")} if VOICE.is_dir() else set()
    if len(sys.argv) == 3 and sys.argv[1] == "script":
        with open(sys.argv[2], "w", newline="", encoding="utf-8-sig") as f:
            w = csv.writer(f, delimiter=";"); w.writerow(["line", "category", "urgency", "text", "performance", "file", "recorded"])
            for l in all_: w.writerow([l["id"], l["category"], l["urgency"], l["text"], l["performance"], l["id"] + ".ogg", "yes" if l["id"] in have else ""])
        print(f"{len(all_)} lines written to {sys.argv[2]}"); return
    if len(sys.argv) > 1: sys.exit(__doc__)
    known = {l["id"] for l in all_}; todo = [l for l in all_ if l["id"] not in have]
    print(f"{len(all_)} lines, {len(all_) - len(todo)} recorded, {len(todo)} to record ({sum(len(l['text']) for l in todo)} characters)")
    for c in sorted({l["category"] for l in all_}): print(f"  {c:12} {sum(l['category'] == c for l in all_):4}")
    if have - known: print("Files that belong to no line:", ", ".join(sorted(have - known)))


main()
