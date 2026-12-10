"""The setup's translation table, Installer\\SETUPTX.TXT, checked against the lines the code shows (Installer\\Tx.cs).

    python tools\\setup_tx.py check     every line the code gives Tx.T / Tx.F (and LBA Assembler's TrackWords.Say, its track pieces' and
                                       starters' names and tips, the islands' names) has a row; each row has six cells, the same {0} {1} in
                                       each; exit code 1 on a fault
    python tools\\setup_tx.py missing   the lines with no row yet, one a line

The LBA Assembler repo is looked for beside this one (-Lba <folder> as build.ps1 has it: LBA_REPO=<folder>)."""
import io
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
LBA = os.environ.get('LBA_REPO') or os.path.join(os.path.dirname(ROOT), 'LBAAssembler')
TABLE = os.path.join(ROOT, 'Installer', 'SETUPTX.TXT')

LITERAL = r'"(?:[^"\\]|\\.)*"'


def unescape(s):
    return s[1:-1].replace('\\"', '"').replace('\\\\', '\\').replace('\\n', '\n').replace('\\r', '\r')


def joined(text, at):
    """The string made by "..." + "..." + ... starting at `at` (spaces and new lines between), or None"""
    parts = []
    pos = at
    while True:
        m = re.compile(r'\s*(' + LITERAL + r')').match(text, pos)
        if not m:
            break
        parts.append(unescape(m.group(1)))
        pos = m.end()
        plus = re.compile(r'\s*\+').match(text, pos)
        if not plus:
            break
        pos = plus.end()
    return ''.join(parts) if parts else None


def calls(text, names):
    found = []
    for m in re.finditer(r'\b(?:' + '|'.join(re.escape(n) for n in names) + r')\(', text):
        s = joined(text, m.end())
        if s is not None:
            found.append(s)
    return found


def read(path):
    return io.open(path, encoding='utf-8-sig').read()


def wanted():
    lines = {}
    inst = os.path.join(ROOT, 'Installer')
    for name in sorted(os.listdir(inst)):
        if name.endswith('.cs'):
            for s in calls(read(os.path.join(inst, name)), ['Tx.T', 'Tx.F']):
                lines.setdefault(s, 'Installer/' + name)
    terrain = os.path.join(LBA, 'Terrain')
    for name in ('TrackPieces.cs', 'RaceTrackShare.cs'):
        for s in calls(read(os.path.join(terrain, name)), ['W', 'TrackWords.Say']):
            lines.setdefault(s, 'LBAAssembler/Terrain/' + name)
    # the pieces laid (TrackSection.Laid: their names and tips) and the starters'
    sections = read(os.path.join(terrain, 'TrackSections.cs'))
    for m in re.finditer(r'new\((' + LITERAL + r'),\s*(' + LITERAL + r'),', sections):
        for g in (1, 2):
            lines.setdefault(unescape(m.group(g)), 'LBAAssembler/Terrain/TrackSections.cs')
    for m in re.finditer(r'new\(RampName,\s*(' + LITERAL + r'),', sections):
        lines.setdefault(unescape(m.group(1)), 'LBAAssembler/Terrain/TrackSections.cs')
    ramp = re.search(r'RampName = (' + LITERAL + r')', sections)
    if ramp:
        lines.setdefault(unescape(ramp.group(1)), 'LBAAssembler/Terrain/TrackSections.cs')
    # the languages' names in the language in use (Tx.Name: VoicePacks.All's English names)
    for m in re.finditer(r'new\("[A-Z]{2}", (' + LITERAL + r'),', read(os.path.join(inst, 'VoicePacks.cs'))):
        lines.setdefault(unescape(m.group(1)), 'Installer/VoicePacks.cs (Tx.Name)')
    pieces = read(os.path.join(terrain, 'TrackPieces.cs'))
    start = pieces.index('Starters =')
    for m in re.finditer(r'\((' + LITERAL + r'),\s*(' + LITERAL + r'),', pieces[start:start + 3000]):
        for g in (1, 2):
            lines.setdefault(unescape(m.group(g)), 'LBAAssembler/Terrain/TrackPieces.cs (starters)')
    # the islands as the track maker and the shared tracks' list name them (RaceTrackIsland.Shown: its Title, else its name)
    islands = read(os.path.join(terrain, 'RaceTrackIsland.cs'))
    for m in re.finditer(r'public static readonly RaceTrackIsland (\w+) = new\((' + LITERAL + r')', islands):
        body = islands[m.end():m.end() + 2500]
        nxt = body.find('public static readonly RaceTrackIsland')
        body = body if nxt < 0 else body[:nxt]
        title = re.search(r'\bTitle = (' + LITERAL + r')', body)
        lines.setdefault(unescape(title.group(1)) if title else unescape(m.group(2)), 'LBAAssembler/Terrain/RaceTrackIsland.cs')
    for m in re.finditer(r'public static readonly RaceTrackIsland (\w+) = \w+ with\s*\{', islands):
        body = islands[m.end():m.end() + 1500]
        title = re.search(r'\bTitle = (' + LITERAL + r')', body)
        if title:
            lines.setdefault(unescape(title.group(1)), 'LBAAssembler/Terrain/RaceTrackIsland.cs')
    return lines


def table():
    rows, faults = {}, []
    for n, line in enumerate(io.open(TABLE, encoding='utf-8-sig').read().split('\n'), 1):
        line = line.rstrip('\r')
        if not line.strip() or line.startswith('#'):
            continue
        cells = [c.strip().replace('\\n', '\n') for c in line.split(' | ')]
        if len(cells) != 6:
            faults.append(f'line {n}: {len(cells)} cells, not 6: {line[:80]}')
            continue
        fields = [sorted(re.findall(r'\{\d+(?::[^}]*)?\}', c)) for c in cells]
        for lang, f in zip(('FR', 'DE', 'SP', 'IT', 'PO'), fields[1:]):
            if [x.split(':')[0] for x in f] != [x.split(':')[0] for x in fields[0]]:
                faults.append(f'line {n} ({lang}): its {{}} fields differ from the English: {line[:80]}')
        if any(not c for c in cells):
            faults.append(f'line {n}: an empty cell: {line[:80]}')
        if cells[0] in rows:
            faults.append(f'line {n}: the English twice: {cells[0][:80]}')
        rows[cells[0]] = cells
    return rows, faults


def main():
    what = sys.argv[1] if len(sys.argv) > 1 else 'check'
    want = wanted()
    rows, faults = table() if os.path.exists(TABLE) else ({}, [])
    missing = [s for s in want if s not in rows]
    if what == 'missing':
        for s in missing:
            print(s.replace('\n', '\\n'))
        return 0
    for s in missing:
        faults.append(f'no row: {s[:100]!r} ({want[s]})')
    unused = [s for s in rows if s not in want]
    for f in faults:
        print(f)
    print(f'{len(rows)} rows, {len(want)} lines asked for by the code, {len(unused)} rows not asked for by name; {len(faults)} faults')
    return 1 if faults else 0


if __name__ == '__main__':
    sys.exit(main())
