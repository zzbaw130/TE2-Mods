"""Compare current routing with the pre-optimization Git baseline, offline.

Runs real routing sources against the same instrumented engine boundary. The
allocation figures describe this .NET harness, not Unity/Mono frame times.
Only writes ignored work/TE2_ModMenu/input-performance; never reads player CFG.
"""
import json
import os
from pathlib import Path
import subprocess
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[4]
WORK = ROOT / 'work/TE2_ModMenu/input-performance'
BASELINE = '4df308c'
GAME = os.environ.get('TE2_GAME_DIR', r'D:\SteamLibrary\steamapps\common\The Escapists 2')
ENV = dict(os.environ, DOTNET_TieredCompilation='0', DOTNET_ReadyToRun='0')


def historical(relative):
    return subprocess.check_output(['git', 'show', BASELINE + ':' + relative.as_posix()], cwd=ROOT)


def prepare():
    WORK.mkdir(parents=True, exist_ok=True)
    stub = (ROOT / 'tests/TE2_ModMenu/Input/Stubs.cs').read_text(encoding='utf-8-sig')
    substitutions = {
        'InputTestCounters.Raycasts++;': 'InputTestCounters.Raycasts++;AuditCounters.Raycasts++;',
        'InputTestCounters.NativeReads++;': 'InputTestCounters.NativeReads++;AuditCounters.NativePolls++;',
        'InputTestCounters.PlayerArrays++;': 'InputTestCounters.PlayerArrays++;AuditCounters.PlayerLists++;',
        'public IEnumerable<ControllerMap> GetAllMaps(){return All.ToArray();}':
        'public IEnumerable<ControllerMap> GetAllMaps(){AuditCounters.MapScans++;return All.ToArray();}',
    }
    for old, new in substitutions.items():
        if old not in stub:
            raise RuntimeError('Counter instrumentation no longer matches test stubs: ' + old)
        stub = stub.replace(old, new)
    (WORK / 'Stubs.cs').write_text(stub, encoding='utf-8')
    # OwnerId is cached in the real plugin in both revisions. Match that detail
    # here instead of attributing a fixture-only Substring allocation to routing.
    unified = historical(Path('tests/TE2_ModMenu/Input/UnifiedStubs.cs')).decode('utf-8-sig')
    unified = unified.replace("internal string OwnerId=>Id.Substring(0,Id.IndexOf('/'));",
                              "private string ownerId;internal string OwnerId=>ownerId??(ownerId=Id.Substring(0,Id.IndexOf('/')));")
    (WORK / 'UnifiedStubs.cs').write_text(unified, encoding='utf-8')
    template = ET.parse(ROOT / 'tests/TE2_ModMenu/Input/BindingGroupsChecks.csproj').getroot()
    fixture_paths = [Path(p) for p in subprocess.check_output(
        ['git', 'ls-tree', '-r', '--name-only', BASELINE, 'tests/TE2_ModMenu/Input'], cwd=ROOT,
        text=True).splitlines() if Path(p).parent == Path('tests/TE2_ModMenu/Input') and p.endswith('.cs')]
    fixture_paths.append(Path('tests/Shared/TestPaths.cs'))
    for mode in ('before_optimization', 'after_optimization'):
        project = ET.Element('Project', Sdk='Microsoft.NET.Sdk')
        props = ET.SubElement(project, 'PropertyGroup')
        for name, value in {
            'OutputType': 'Exe', 'TargetFramework': 'net10.0', 'ImplicitUsings': 'enable',
            'EnableDefaultCompileItems': 'false', 'RepoRoot': str(ROOT) + os.sep,
            'GameDir': GAME, 'OutputPath': str(WORK / mode / 'bin') + os.sep,
        }.items():
            ET.SubElement(props, name).text = value
        group = ET.SubElement(project, 'ItemGroup')
        paths = []
        for item in template.findall('.//Compile'):
            if 'Include' in item.attrib:
                source = Path(item.attrib['Include'].replace('$(RepoRoot)', str(ROOT) + os.sep))
                if mode == 'before_optimization':
                    relative = source.relative_to(ROOT)
                    source = WORK / 'baseline' / relative
                    source.parent.mkdir(parents=True, exist_ok=True)
                    source.write_bytes(historical(relative))
                paths.append(source)
        for relative in fixture_paths:
            if relative.name in ('Program.cs', 'Stubs.cs', 'UnifiedStubs.cs'):
                continue
            target = WORK / 'baseline' / relative
            target.parent.mkdir(parents=True, exist_ok=True)
            target.write_bytes(historical(relative))
            paths.append(target)
        paths += [WORK / 'Stubs.cs', WORK / 'UnifiedStubs.cs',
                  Path(__file__).parent / 'Audit.cs', Path(__file__).parent / 'TraceAudit.cs']
        for source in paths:
            ET.SubElement(group, 'Compile', Include=str(source))
        for reference in template.findall('.//Reference'):
            group.append(reference)
        folder = WORK / mode
        folder.mkdir(parents=True, exist_ok=True)
        ET.ElementTree(project).write(folder / 'Audit.csproj', encoding='utf-8')


def run(mode):
    project = WORK / mode / 'Audit.csproj'
    build = subprocess.run(['dotnet', 'build', str(project), '-c', 'Release', '--nologo'],
                           cwd=ROOT, env=ENV, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, encoding='utf-8', errors='replace')
    if build.returncode:
        print(build.stdout)
        build.check_returncode()
    prefix = ['dotnet', 'run', '--project', str(project), '-c', 'Release', '--no-build', '--']
    for name, args in [('metrics', []), ('trace', ['--trace'])]:
        with (WORK / mode / (name + '.txt')).open('w', encoding='utf-8') as output:
            subprocess.run(prefix + args, cwd=ROOT, env=ENV, check=True, stdout=output)


def main():
    prepare()
    for mode in ('before_optimization', 'after_optimization'):
        run(mode)
    before = (WORK / 'before_optimization/trace.txt').read_bytes()
    after = (WORK / 'after_optimization/trace.txt').read_bytes()
    if before != after:
        raise RuntimeError('Input output traces differ. Inspect before/after trace.txt before accepting changes.')
    print('PASS: ' + str(len(before.splitlines())) + ' input output observations match ' + BASELINE + ' exactly.')
    def metrics(mode):
        lines = (WORK / mode / 'metrics.txt').read_text(encoding='utf-8').splitlines()
        return {(v['device'], v['action'], v['actionCount']): v for line in lines if line.startswith('{') for v in [json.loads(line)]}
    old, new = metrics('before_optimization'), metrics('after_optimization')
    for key in old:
        if key[2] != 7:
            continue
        a, b = old[key], new[key]
        print(key[0] + '/' + key[1] + ': rays/frame ' + str(a['raycastsPerFrame']) + ' -> ' + str(b['raycastsPerFrame'])
              + ', extra raw reads/frame ' + str(a['rawButtonPollsPerRead'] * 40) + ' -> ' + str(b['rawButtonPollsPerRead'] * 40)
              + ', player arrays/frame ' + str(a['playerArrayCallsPerFrame']) + ' -> ' + str(b['playerArrayCallsPerFrame'])
              + ', harness bytes/frame ' + str(a['boundaryHarnessBytesPerFrame']) + ' -> ' + str(b['boundaryHarnessBytesPerFrame']))
    print('40 idle reads/frame, 7 registered custom actions; synthetic .NET boundary metrics, no Unity/FPS measurement.')
    print('Before: ' + (WORK / 'before_optimization/metrics.txt').read_text(encoding='utf-8').splitlines()[-1])
    print('After: ' + (WORK / 'after_optimization/metrics.txt').read_text(encoding='utf-8').splitlines()[-1])


if __name__ == '__main__':
    main()
