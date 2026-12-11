#!/usr/bin/env python3
"""Validação das folhas R24, ordem de carregamento e cache PWA."""
from pathlib import Path
import re
root=Path(__file__).resolve().parents[1]/'src/CallMed.Web'
css=root/'wwwroot/css'
expected=['structure.css','clinic-premium.css','role-experience.css','header-command.css','compact-workflows.css','component-quality.css','refinamento-r21.css','refinamento-r23.css','central-workspace.css','teleconsulta.css','refinamento-r24.css']
assert sorted(p.name for p in css.glob('*.css'))==sorted(expected)
head=(root/'Views/Shared/_DocumentHead.cshtml').read_text()
assert re.findall(r'href="~/css/([\w-]+\.css)"',head)==expected
sw=(root/'wwwroot/service-worker.js').read_text()
for name in expected:
    assert f'/css/{name}' in sw, name
    assert not re.search(r'@import\b',(css/name).read_text(),re.I), name
for page in ['offline.html','contingencia.html']:
    source=(root/'wwwroot'/page).read_text()
    for name in re.findall(r'href="/css/([^"?]+)"',source): assert name in expected, name
for selector in ['.cm-confirm-mini-actions','.cm-flow-consultation-detail details.j-card>summary','.cm91-a11y-option']:
    assert selector in (css/'refinamento-r21.css').read_text(),selector
print('CSS R24: ordem, arquivos, cache e seletores OK')
