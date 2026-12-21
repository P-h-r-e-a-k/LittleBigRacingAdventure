"""Names the frames of a crash or hang block in a game log: every "CRASH frame NN LBRA.exe+0x..." line (or lba2cc.exe+0x...)
with the function it fell in, from the engine kept with its symbols when that release was built (build.ps1: out\\symbols\\).

    python tools\\resolve_crash.py <log or saved issue text> [engine exe]

Without the exe, the log's "Version" line (a bug report's) or its build's version picks out\\symbols\\lba2cc-<version>.exe. The
setup's own LBRA.exe has no symbols (its icon goes in with UpdateResource, GameIcon.cs, which drops them), so only the kept copy
names anything. Needs MSYS2's binutils (C:\\msys64\\ucrt64\\bin: nm, objdump). 2026-12-21, LBRA #36: the hang watch.
"""
import bisect
import os
import re
import subprocess
import sys

BIN = r'C:\msys64\ucrt64\bin'


def tool(name):
    path = os.path.join(BIN, name + '.exe')
    return path if os.path.exists(path) else name


def symbols(exe):
    base = None
    for line in subprocess.run([tool('objdump'), '-p', exe], capture_output=True, text=True).stdout.splitlines():
        if line.startswith('ImageBase'):
            base = int(line.split()[1], 16)
            break
    if base is None:
        raise SystemExit(f'{exe}: no ImageBase (not a PE file?)')
    table = []
    for line in subprocess.run([tool('nm'), '-C', '-n', exe], capture_output=True, text=True, errors='replace').stdout.splitlines():
        m = re.match(r'^([0-9a-f]{16}) [Tt] (.+)$', line)
        if m:
            table.append((int(m.group(1), 16), m.group(2)))
    if not table:
        raise SystemExit(f'{exe}: no symbols -- the setup\'s own copy has none; use the one build.ps1 kept in out\\symbols\\')
    return base, table


def main():
    if len(sys.argv) < 2:
        raise SystemExit(__doc__)
    text = open(sys.argv[1], encoding='utf-8', errors='replace').read()
    exe = sys.argv[2] if len(sys.argv) > 2 else None
    if not exe:
        m = re.search(r'\*\*Version\*\*\s+(\S+)', text) or re.search(r'^Version\s+(\S+)', text, re.M)
        if not m:
            raise SystemExit('No version in the log: name the engine exe')
        exe = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'out', 'symbols', f'lba2cc-{m.group(1)}.exe')
        if not os.path.exists(exe):
            raise SystemExit(f'{exe} is not there: that release was built before build.ps1 kept its engine (2026-12-21)')
    base, table = symbols(exe)
    addresses = [a for a, _ in table]
    for line in text.splitlines():
        line = line.rstrip()
        m = re.match(r'^(CRASH frame \d+ )(?:LBRA|lba2cc)\.exe\+0x([0-9a-f]+)', line, re.I)
        if m:
            at = base + int(m.group(2), 16)
            i = bisect.bisect_right(addresses, at) - 1
            name = f'{table[i][1]} +0x{at - table[i][0]:x}' if i >= 0 else '?'
            print(f'{line}  {name}')
        elif line.startswith('CRASH '):
            print(line)


if __name__ == '__main__':
    main()
