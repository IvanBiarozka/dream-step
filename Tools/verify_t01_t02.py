#!/usr/bin/env python3
"""Offline checks for bootstrap code. Does not launch Unity or claim PlayMode coverage."""
from pathlib import Path
import argparse
import subprocess
import sys
import tempfile

root = Path(__file__).resolve().parents[1]
version = (root / 'ProjectSettings/ProjectVersion.txt').read_text().splitlines()[0].split(': ')[1]
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--unity-contents', type=Path, default=Path('/Applications/Unity/Hub/Editor') / version / 'Unity.app/Contents')
args = parser.parse_args()
if not (args.unity_contents / 'Resources/Scripting/Managed/UnityEngine/UnityEngine.CoreModule.dll').exists():
    parser.error('Unity reference assemblies not found; supply --unity-contents')

try:
    subprocess.run([sys.executable, str(root / 'Tools/check_project.py'), '--unity-contents', str(args.unity_contents)], cwd=root, check=True)
    with tempfile.TemporaryDirectory(prefix='dream-duel-empty-nuget-') as source:
        for project in ['Tools/PortableTests/PortableTests.csproj', 'Tools/CompileChecks/UnityCompile.csproj']:
            subprocess.run(['dotnet', 'restore', project, '--source', source, '-p:NuGetAudit=false'], cwd=root, check=True)
        common = ['--no-restore', '--disable-build-servers', '-p:UseSharedCompilation=false', f'-p:UnityContents={args.unity_contents}']
        subprocess.run(['dotnet', 'run', '--project', 'Tools/PortableTests/PortableTests.csproj', *common], cwd=root, check=True)
        subprocess.run(['dotnet', 'build', 'Tools/CompileChecks/UnityCompile.csproj', *common], cwd=root, check=True)
except (subprocess.CalledProcessError, FileNotFoundError) as error:
    print(f'FAIL: {error}', file=sys.stderr)
    sys.exit(1)
print('PASS: portable behavior tests + C# API type-check. Unity import/PlayMode/asmdef compilation still require Unity.')
