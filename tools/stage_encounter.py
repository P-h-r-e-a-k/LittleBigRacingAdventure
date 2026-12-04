"""Stage Encounter HD's data for the game: <dest>/ENCOUNTER/{EN,FR,NO}/ and <dest>/ENCOUNTER/files/.

  python stage_encounter.py <dest folder> [ref folder]

Mickael "Dbug" Pointier's Encounter HD (Defence Force, https://github.com/Dhebug/Encounter), shipped with LBRA by his permission (the
user, 2026-12-03: Dbug knows about the mod and is happy for it to ship with it, released free). The game itself runs as LBA
Assembler's native port (native/lba2-classic-community/SOURCES/ENCOUNTER), reading these, his own built files.

The installer ships <this repo>/Game/ENCOUNTER (LBRAInstaller.csproj: game/ENCOUNTER/...), so:  python tools/stage_encounter.py Game

From his own OSDK builds of v1.5.0 per language (ref folder, default E:/dump/TEMP/dec04/enc/ref -- build_ref.bat there): per language his programs (*.o), the symbol maps the port reads, the
disk's file list (floppybuilderscript.txt) and the loader's defines (floppy_description.h); shared, every non-program file the
disk list names (pictures, fonts, music). Fails if a file the disk list names is missing.
"""
import os, shutil, sys

REF = sys.argv[2] if len(sys.argv) > 2 else r'E:/dump/TEMP/dec04/enc/ref'
LANGS = ('EN', 'FR', 'NO')
SYMBOLS = ('symbols_Loader', 'symbols_Kernel', 'symbols_GameProgram', 'symbols_IntroProgram', 'symbols_OutroProgram',
           'symbols_SplashProgram', 'symbols_MonkeyKing')


def disk_files(lang):
    out = []
    for line in open(os.path.join(REF, lang, 'floppybuilderscript.txt'), encoding='latin-1'):
        s = line.strip()
        if not s.startswith('AddFile'):
            continue
        s = s[7:].split(';', 1)[0].strip()
        out.append(s.replace('\\', '/').split('/')[-1])
    return out


def main():
    dest = os.path.join(sys.argv[1], 'ENCOUNTER')
    os.makedirs(os.path.join(dest, 'files'), exist_ok=True)
    shared, total = set(), 0
    for lang in LANGS:
        ld = os.path.join(dest, lang)
        os.makedirs(ld, exist_ok=True)
        names = disk_files(lang)
        for n in names:
            if n.endswith('.o'):
                src = os.path.join(REF, lang, n)
                if not os.path.exists(src):
                    raise SystemExit('missing program %s/%s' % (lang, n))
                shutil.copyfile(src, os.path.join(ld, n))
                total += os.path.getsize(src)
            else:
                shared.add(n)
        for n in SYMBOLS + ('floppybuilderscript.txt', 'floppy_description.h'):
            src = os.path.join(REF, lang, n)
            if not os.path.exists(src):
                raise SystemExit('missing %s/%s' % (lang, n))
            shutil.copyfile(src, os.path.join(ld, n))
            total += os.path.getsize(src)
    for n in sorted(shared):
        src = os.path.join(REF, 'files', n)
        if not os.path.exists(src):
            raise SystemExit('missing shared file %s' % n)
        shutil.copyfile(src, os.path.join(dest, 'files', n))
        total += os.path.getsize(src)
    print('staged %s: %d shared files, %d KB' % (dest, len(shared), total // 1024))


if __name__ == '__main__':
    main()
