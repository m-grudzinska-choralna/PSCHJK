"""Kontrola „Plan rozwoju.md”: zgodność przeglądu, kolejki i opisów, linki, długość wierszy i dane osobowe.

    py narzedzia/sprawdz_plan.py
"""
import getpass, os, re, subprocess, sys
from wspolne import PROJEKT

PLAN = os.path.join(PROJEKT, 'Plan rozwoju.md')
QUEUE_ROW = r"\| \[(\d+)([a-e]?)\. (.+?)\]\(#(.+?)\) \| (.+?) \| (.+?) \|"


def slug(title):
    return re.sub(r"[^\w\- ]", "", re.sub(r"[`*]", "", title.strip().lower())).replace(" ", "-")


def check(text):
    problems = []
    lines = text.split("\n")
    slugs = [slug(match[2]) for line in lines if (match := re.match(r"(#+) (.*)", line))]
    problems += [f"powtórzony nagłówek {item}" for item in set(slugs) if slugs.count(item) > 1]
    problems += [f"link bez celu {item}" for item in re.findall(r"\]\(#([^)]+)\)", text) if item not in slugs]
    width = None
    for number, line in enumerate(lines, 1):
        if len(line) > 82 and not line.startswith(("|", "#")) and "](http" not in line:
            problems.append(f"długi wiersz {number}: {line[:60]}")
        if line != line.rstrip() or "\t" in line:
            problems.append(f"odstępy w wierszu {number}")
        if line.startswith("|"):
            width = width or line.count("|")
            if line.count("|") != width:
                problems.append(f"liczba kolumn w wierszu {number}")
        else:
            width = None

    overview = {}
    for line in lines:
        if match := re.match(r"\| (\d+) \| \[(.+?)\]\(#(.+?)\) \| ([\d–]+) \| (.*?) \| (.*?) ?\| (.*?) ?\|$", line):
            overview[int(match[1])] = dict(title=match[2], anchor=match[3], classes=match[4], state=match[5], effort=match[6], stage=match[7])
    if sorted(overview) != list(range(1, 26)):
        problems.append(f"przegląd: {sorted(overview)}")

    parts = {14: "ab", 18: "ab", 23: "abcde"}
    queue, stage = [], None
    for line in lines:
        if match := re.match(r"\| \*\*Etap (\d+)\. ", line):
            stage = match[1]
        elif match := re.match(QUEUE_ROW + "$", line):
            queue.append((int(match[1]), match[2], match[3], match[4], match[5], stage))
    codes = [f"{item[0]}{item[1]}" for item in queue]
    problems += [f"powtórzone w kolejce {code}" for code in set(codes) if codes.count(code) > 1]

    area, places = None, {}
    for line in lines:
        if line.startswith("## "):
            area = line[3:]
        elif match := re.match(r"### (\d+)\. (.*)", line):
            places[int(match[1])] = (area, match[2])
    if sorted(places) != list(range(1, 26)):
        problems.append(f"opisy: {sorted(places)}")
    for number, item in overview.items():
        waiting = [row for row in queue if row[0] == number]
        is_done = item["state"] == "zrobione"
        area, title = places.get(number, ("", ""))
        if title != item["title"]:
            problems.append(f"{number}: tytuł {title} != {item['title']}")
        if is_done and (waiting or item["effort"] or item["stage"] or area != "Zrobione"):
            problems.append(f"{number}: zrobiony, a kolejka {waiting}, część {area}")
        if not is_done and (not waiting or area == "Zrobione"):
            problems.append(f"{number}: niezrobiony, a kolejka {waiting}, część {area}")
        if not is_done and number not in parts and len(waiting) != 1:
            problems.append(f"{number}: w kolejce {len(waiting)} razy")
        for row in waiting:
            if row[3] != item["anchor"] or (not row[1] and (row[2] != item["title"] or row[4] != item["effort"])):
                problems.append(f"{number}: niezgodny wiersz kolejki {row}")
            if row[5] not in item["stage"]:
                problems.append(f"{number}: etap {row[5]} a w przeglądzie {item['stage']}")
    done = [number for number, item in overview.items() if item["state"] == "zrobione"]
    try:
        email = subprocess.run(['git', 'config', 'user.email'], cwd=PROJEKT, capture_output=True, text=True).stdout.strip()
    except OSError:
        email = ''
    private = [re.escape(item) for item in (getpass.getuser(), email) if len(item) > 2] + [r'[A-Za-z]:\\Users', r'[\w.]+@[\w.]+']
    secret = re.findall('(?i)' + '|'.join(private), text)
    if secret:
        problems.append(f"dane osobowe: {secret}")
    print("zrobione:", done, "\nkolejka:", codes, "\nwierszy:", len(lines), "problemy:", problems or "brak")
    return not problems


if __name__ == '__main__':
    with open(PLAN, encoding='utf-8', newline='') as plik:
        sys.exit(0 if check(plik.read().replace('\r\n', '\n')) else 1)
