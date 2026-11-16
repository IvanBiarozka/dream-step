"""Mechanical checks of docs/code-style.md for C# sources: layout rules a script can decide without a compiler."""
from pathlib import Path
import re

MAX_LINE_LENGTH = 120
STRING = re.compile(r'\$?@?"(?:[^"\\]|\\.)*"|\'(?:[^\'\\]|\\.)\'')
ACCESSORS = re.compile(r'\{\s*(?:get|set|init)\s*;[^}]*\}')
INLINE_BLOCK = re.compile(r'\{[^{}]*;[^{}]*\}')
VAR = re.compile(r'\bvar\s+\w')
SEVERAL_STATEMENTS = re.compile(r';\s*\S')
MODIFIERS = r'(?:(?:public|private|protected|internal|static|readonly|const|volatile)\s+)*'
SEVERAL_DECLARATORS = re.compile(
    r'^' + MODIFIERS + r'[\w<>\[\].?]+\s+\w+(?:\s*=[^,;()]*)?\s*,\s*\w+(?:\s*=[^,;()]*)?\s*(?:,[^;()]*)?;$')
CONTROL = re.compile(r'^(?:else\s+if|if|while|foreach|for|lock)\b')


def strip_code(line):
    """Removes literals and comments so the layout checks only see code."""
    line = STRING.sub('""', line)
    index = line.find('//')
    return (line if index < 0 else line[:index]).strip()


def check_file(path, root):
    problems = []
    name = path.relative_to(root)
    in_block_comment = False

    for number, line in enumerate(path.read_text(encoding='utf-8').split('\n'), start=1):
        where = f'{name}:{number}'
        if line.rstrip() != line:
            problems.append(f'{where}: trailing whitespace')
        if len(line) > MAX_LINE_LENGTH:
            problems.append(f'{where}: line is longer than {MAX_LINE_LENGTH} characters')

        code = strip_code(line)
        if in_block_comment:
            in_block_comment = '*/' not in code
            continue
        if code.startswith('/*'):
            in_block_comment = '*/' not in code
            continue
        if not code:
            continue

        code = ACCESSORS.sub('', code)
        if VAR.search(code):
            problems.append(f'{where}: use an explicit type instead of var')
        if CONTROL.match(code) and code.endswith(';'):
            problems.append(f'{where}: put the body of the statement on its own line')
        if code.startswith('else ') and not code.startswith('else if') and code.endswith(';'):
            problems.append(f'{where}: put the body of else on its own line')
        if INLINE_BLOCK.search(code):
            problems.append(f'{where}: do not write a block with statements on one line')
        elif not code.startswith('for ') and SEVERAL_STATEMENTS.search(code):
            problems.append(f'{where}: one statement per line')
        if '{' not in code and SEVERAL_DECLARATORS.match(code):
            problems.append(f'{where}: one declaration per line')
    return problems


def check(root, folders):
    problems = []
    for folder in folders:
        for path in sorted((root / folder).rglob('*.cs')):
            if {'obj', 'bin', 'Library'} & set(path.parts):
                continue
            problems.extend(check_file(path, root))
    return problems
