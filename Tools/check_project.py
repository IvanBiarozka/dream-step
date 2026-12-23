#!/usr/bin/env python3
"""Validate scaffold/docs and limited runtime source conventions; no Unity execution."""
from pathlib import Path
import argparse
import json
import re
import sys
from urllib.parse import unquote

sys.path.insert(0, str(Path(__file__).resolve().parent))
import code_style

ROOT = Path(__file__).resolve().parents[1]
errors = []
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--unity-contents', type=Path)
args = parser.parse_args()
required = [
    'AGENTS.md', 'README.md', 'docs/GDD.md', 'docs/architecture.md',
    'docs/project-structure.md', 'docs/persistence.md',
    'docs/agents/workflow.md', 'docs/agents/verification.md',
    'Assets/Game/Core/Bootstrap', 'Assets/Game/Core/Loop', 'Assets/Game/Gameplay/Player',
    'Backend/src', 'Backend/tests', 'Backend/migrations', 'Deployment',
    'ProjectSettings/ProjectVersion.txt', 'Packages/manifest.json',
]
for name in required:
    if not (ROOT / name).exists():
        errors.append(f'Missing: {name}')
try:
    manifest = json.loads((ROOT / 'Packages/manifest.json').read_text())
    if not isinstance(manifest.get('dependencies'), dict):
        errors.append('Manifest dependencies must be an object')
except (OSError, ValueError) as exc:
    errors.append(f'Manifest: {exc}')
# A cached package descriptor is not an installed embedded package.
for descriptor in (ROOT / 'Packages').glob('*/package.json'):
    payload = [p for p in descriptor.parent.rglob('*')
               if p.is_file() and p.name not in ('package.json', 'package.json.meta')]
    if not payload:
        errors.append(f'Embedded package contains only its descriptor: {descriptor.parent.name}')
try:
    if not re.search(r'^m_EditorVersion: 6000\.', (ROOT / 'ProjectSettings/ProjectVersion.txt').read_text(), re.M):
        errors.append('Expected Unity 6 editor version')
except OSError as exc:
    errors.append(str(exc))

documents = [ROOT / 'AGENTS.md', ROOT / 'README.md', *sorted((ROOT / 'docs').rglob('*.md'))]
for path in documents:
    if not path.exists():
        continue
    content = path.read_text()
    if content.count('```') % 2:
        errors.append(f'Unbalanced code fence: {path.relative_to(ROOT)}')
    # Local inline links only; external URLs and anchors are not fetched.
    for target in re.findall(r'\]\(([^)]+)\)', content):
        if target.startswith(('https:', 'http:', 'mailto:', '#')):
            continue
        destination = unquote(target.split('#', 1)[0].strip('<>'))
        if destination and not (path.parent / destination).exists():
            errors.append(f'Broken link in {path.relative_to(ROOT)}: {target}')

NON_RUNTIME = ('Editor', 'Tests')
sources = [path for path in (ROOT / 'Assets/Game').rglob('*.cs') if path.relative_to(ROOT / 'Assets/Game').parts[0] not in NON_RUNTIME]
tick_sources = []
for path in sources:
    text = path.read_text()
    if re.search(r'\bvoid\s+(Update|FixedUpdate|LateUpdate)\s*\(', text):
        errors.append(f'Own frame callback: {path.relative_to(ROOT)}')
    if re.search(r'\bITickable\b', text):
        tick_sources.append(path)
        if path.name != 'AppEntryPoint.cs':
            errors.append(f'ITickable outside AppEntryPoint: {path.relative_to(ROOT)}')
    if re.search(r'\b(I(?:Post)?FixedTickable|I(?:Post)?LateTickable|IPostTickable)\b', text):
        errors.append(f'Additional tick entry: {path.relative_to(ROOT)}')
if len(tick_sources) > 1:
    errors.append('Multiple files reference ITickable; inspect manually')
# Every own C# script must be owned by an explicit, auto-reference-free assembly.
assembly_paths = list((ROOT / 'Assets/Game').rglob('*.asmdef'))
assemblies = {}
for path in assembly_paths:
    definition = json.loads(path.read_text())
    name = definition['name']
    if name in assemblies:
        errors.append(f'Duplicate own assembly: {name}')
    assemblies[name] = (path, definition)
    if definition.get('autoReferenced', True):
        errors.append(f'Own assembly must use explicit references: {name}')
for source in (ROOT / 'Assets/Game').rglob('*.cs'):
    parents = source.parents
    owner = next((p for p in assembly_paths if p.parent in parents), None)
    if owner is None:
        errors.append(f'Source without asmdef: {source.relative_to(ROOT)}')
    if not Path(str(source) + '.meta').exists():
        errors.append(f'Source without stable metadata: {source.relative_to(ROOT)}')

# Validate names against installed source packages/editor package definitions.
editor_version = (ROOT / 'ProjectSettings/ProjectVersion.txt').read_text().splitlines()[0].split(': ')[1]
unity_contents = args.unity_contents or Path('/Applications/Unity/Hub/Editor') / editor_version / 'Unity.app/Contents'
builtin = unity_contents / 'Resources/PackageManager/BuiltInPackages'
external_names = set()
for base in (ROOT / 'Packages', ROOT / 'Library/PackageCache', ROOT / 'Assets/Plugins', builtin):
    for path in base.rglob('*.asmdef'):
        if any(part.endswith('~') for part in path.parts):
            continue
        external_names.add(json.loads(path.read_text(encoding='utf-8-sig'))['name'])
# Without Unity and its package cache (CI) the package assemblies are unknown: only our own names are checked.
has_packages = (ROOT / 'Library/PackageCache').is_dir() and builtin.is_dir()
if not has_packages:
    print('NOTE: no Library/PackageCache or Unity install; references to package assemblies are not checked.')
for name, (path, definition) in assemblies.items():
    for reference in definition.get('references', []):
        is_own = reference.startswith('DreamDuelArena.')
        is_known = reference in assemblies or reference in external_names
        if not is_known and (has_packages or is_own):
            errors.append(f'{name}: unknown assembly reference {reference}')
        if path.relative_to(ROOT / 'Assets/Game').parts[0] not in NON_RUNTIME and ('.Tests.' in reference or reference.endswith('.Editor')):
            errors.append(f'{name}: runtime references test/editor assembly {reference}')
visiting, visited = set(), set()
def visit(name):
    if name in visiting:
        errors.append(f'Assembly dependency cycle at {name}')
        return
    if name in visited:
        return
    visiting.add(name)
    for dependency in assemblies[name][1].get('references', []):
        if dependency in assemblies:
            visit(dependency)
    visiting.remove(name)
    visited.add(name)
for name in assemblies:
    visit(name)

errors.extend(code_style.check(ROOT, ['Assets/Game', 'Tools/PortableTests']))

if errors:
    print('\n'.join(errors), file=sys.stderr)
    sys.exit(1)
print(f'PASS: scaffold, {len(documents)} Markdown files, local links, manifest, editor version.')
print(f'Game sources: {len(sources)}; own asmdefs: {len(assemblies)}; graph/ownership checked. Unity execution is separate.')
