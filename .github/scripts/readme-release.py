"""Puts a release in README.md's "Current Release" block: python readme-release.py v3.2.2-3B

Rewrites the version, its name and the worked example between the release-version markers. Everything else stays.
"""
import re
import sys

tag = re.fullmatch(r'v((\d+)\.(\d+)\.(\d+))-((\d+)([ABR]))', sys.argv[1])
if not tag:
    sys.exit(f'{sys.argv[1]} is not a release tag like v3.2.2-3B')
number, major, minor, patch, label, count, stage = tag.groups()
name = f"{ {'A': 'Alpha', 'B': 'Beta', 'R': 'Release'}[stage] } {count}"

with open('README.md', encoding='utf-8', newline='') as f:
    readme = f.read()
start = readme.index('<!-- release-version -->')
end = readme.index('<!-- /release-version -->')
block = readme[start:end]

for pattern, new in [
    (r'\*\*Version \[[^\]]+\]', f'**Version [{number}-{label}]'),
    (r'/releases/tag/[^)\s]+\)\*\* \([^)]+\)', f'/releases/tag/{tag[0]})** (UCU {number} {name})'),
    (r'\*\*\w+\*\*: Major', f'**{major}**: Major'),
    (r'\*\*\w+\*\*: Minor', f'**{minor}**: Minor'),
    (r'\*\*\w+\*\*: Patchlevel', f'**{patch}**: Patchlevel'),
    (r'\*\*\w+\*\*: Simplified', f'**{label}**: Simplified'),
    (r"\('[^']+' in this example\)", f"('{name}' in this example)"),
]:
    block, found = re.subn(pattern, lambda _: new, block)
    if found != 1:
        sys.exit(f'README.md release block: expected one match for {pattern}, found {found}')

with open('README.md', 'w', encoding='utf-8', newline='') as f:
    f.write(readme[:start] + block + readme[end:])
