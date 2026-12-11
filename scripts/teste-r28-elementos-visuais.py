#!/usr/bin/env python3
"""Verificações dos elementos visuais próprios da CallMed R28."""
from pathlib import Path
import re
import tinycss2
from lxml import etree

ROOT = Path(__file__).resolve().parents[1]
WEB = ROOT / 'src/CallMed.Web'
CSS_DIR = WEB / 'wwwroot/css'
IMG_DIR = WEB / 'wwwroot/images'
head = (WEB / 'Views/Shared/_DocumentHead.cshtml').read_text(encoding='utf-8')
worker = (WEB / 'wwwroot/service-worker.js').read_text(encoding='utf-8')
css_path = CSS_DIR / 'refinamento-r28.css'
css = css_path.read_text(encoding='utf-8')

checks = {}
parsed = tinycss2.parse_stylesheet(css, skip_comments=True, skip_whitespace=True)
checks['R28 CSS sem erros de sintaxe'] = not any(node.type == 'error' for node in parsed)
checks['R28 CSS carregado depois da paleta R27'] = head.index('refinamento-r27.css') < head.index('refinamento-r28.css')
checks['Versão visual identificada como R28'] = 'v54.1.17-visual-r28' in head
checks['Cache do PWA atualizado para R28'] = 'callmed-static-v54117-visual-r28' in worker
checks['Folha R28 incluída no cache do PWA'] = "'/css/refinamento-r28.css'" in worker
checks['Assinatura gráfica CallMed incluída no cache'] = "'/images/callmed-assinatura.svg'" in worker
checks['Foto de acolhimento continua incluída no cache'] = "'/images/callmed-clinic-patient-hero.webp'" in worker
checks['Foto aplicada apenas como fundo do painel do paciente'] = "url('../images/callmed-clinic-patient-hero.webp')" in css and '.nova-patient .patient-hero' in css
checks['Assinatura C + cruz + pulso usada nos cabeçalhos'] = "url('../images/callmed-assinatura.svg')" in css and '.portal-hero:not(.patient-hero)::after' in css
checks['Ilustração clínica harmonizada com a paleta R27'] = "url('../images/ilustracao-cuidado-clinico.svg')" in css
checks['Alto contraste remove grafismos decorativos'] = ':root.callmed-high-contrast' in css and 'display: none !important' in css
checks['Layout móvel reduz ou oculta grafismos'] = '@media (max-width: 760px)' in css and '@media (max-width: 480px)' in css
for filename in ['callmed-assinatura.svg', 'ilustracao-cuidado-clinico.svg']:
    try:
        etree.parse(str(IMG_DIR / filename))
        checks[f'{filename} válido como SVG/XML'] = True
    except Exception:
        checks[f'{filename} válido como SVG/XML'] = False

for name, passed in checks.items():
    print(f"{'PASS' if passed else 'FAIL'} {name}")
print(f"{sum(checks.values())}/{len(checks)} verificações aprovadas")
if not all(checks.values()):
    raise SystemExit(1)
