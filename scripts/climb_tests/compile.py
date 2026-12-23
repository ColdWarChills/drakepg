"""Compiles the Unity project's Rules, Game and EditMode tests outside the editor, into scripts/climb_tests/out.

Uses the compile commands Unity saved the last time it built the project (unity/Library/Bee), with the .cs files as they are
on disk now. About 6 s. The editor is not touched, so it can be in Play or in somebody else's hands.
"""
import glob, os, re, subprocess, sys

HERE = os.path.dirname(os.path.abspath(__file__)).replace('\\', '/')
UNITY = os.path.abspath(HERE + '/../../unity').replace('\\', '/')
# A second checkout has no Library of its own: CLIMB_UNITY names the unity folder of one that Unity has open.
BUILT = os.environ.get('CLIMB_UNITY', UNITY).replace('\\', '/')
OUT = HERE + '/out'
EDITOR = sorted(glob.glob('C:/Program Files/Unity/Hub/Editor/6000.3*/Editor/Data'))[-1]
PARTS = (('Drakepg.Rules', 'Assets/Scripts/Rules'), ('Drakepg.Game', 'Assets/Scripts/Game'), ('Drakepg.Tests.EditMode', 'Assets/Tests/EditMode'))


def sources(folder):
    return [os.path.join(d, f).replace('\\', '/') for d, _, names in os.walk(UNITY + '/' + folder) for f in names if f.endswith('.cs')]


def main():
    os.makedirs(OUT, exist_ok=True)
    saved = sorted(glob.glob(BUILT + '/Library/Bee/artifacts/*E.dag/Drakepg.Rules.rsp'), key=os.path.getmtime)
    if not saved:
        sys.exit('open the project in Unity once first: its saved compile commands are missing')
    dag, bad = os.path.dirname(saved[-1]), 0
    for name, folder in PARTS:
        keep = []
        for line in open(f'{dag}/{name}.rsp', encoding='utf-8-sig').read().split('\n'):
            line = line.strip()
            if not line or re.search(r'\.cs"?$', line) or line.startswith(('-out:', '-refout:')):
                continue
            for dep in ('Drakepg.Rules', 'Drakepg.Game'):
                if line.startswith('-r:') and line.replace('"', '').endswith(dep + '.ref.dll'):
                    line = f'-r:"{OUT}/{dep}.dll"'
            keep.append(line)
        files = sources(folder)
        keep.append(f'-out:"{OUT}/{name}.dll"')
        rsp = f'{OUT}/{name}.rsp'
        open(rsp, 'w', encoding='utf-8').write('\n'.join(keep + [f'"{f}"' for f in files]))
        ran = subprocess.run([EDITOR + '/NetCoreRuntime/dotnet.exe', EDITOR + '/DotNetSdkRoslyn/csc.dll', '/nologo', '@' + rsp],
                             cwd=BUILT, capture_output=True, text=True)
        errors = [e for e in (ran.stdout + ran.stderr).split('\n') if ' error ' in e or e.startswith('error')]
        print(f'{name}: {len(files)} files, {len(errors)} errors')
        for e in errors[:8]:
            print('   ' + e[-240:])
        bad += len(errors)
        if errors:
            break
    # Where the test runner finds what the tests use.
    dirs = [OUT]
    for line in open(f'{OUT}/Drakepg.Tests.EditMode.rsp', encoding='utf-8') if not bad else ():
        m = re.match(r'-r:"?([^"]+)"?', line.strip())
        if m:
            path = m.group(1) if re.match('[A-Za-z]:', m.group(1)) else BUILT + '/' + m.group(1)
            if 'netstandard' not in path.lower() and 'unityreferenceassemblies' not in path.lower():
                dirs.append(path)
    open(OUT + '/dirs.txt', 'w').write('\n'.join(dirs))
    sys.exit(1 if bad else 0)


main()
