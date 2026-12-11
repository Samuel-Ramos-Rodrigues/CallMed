#!/usr/bin/env python3
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
WEB = ROOT / 'src/CallMed.Web'
CSS = (WEB / 'wwwroot/css/refinamento-r24.css').read_text(encoding='utf-8')
HEAD = (WEB / 'Views/Shared/_DocumentHead.cshtml').read_text(encoding='utf-8')
WORKER = (WEB / 'wwwroot/service-worker.js').read_text(encoding='utf-8')

checks = {
    'R24 is loaded after all shared and page-specific styles': HEAD.index('teleconsulta.css') < HEAD.index('refinamento-r24.css'),
    'Visual version identifies R24': 'v54.1.17-visual-r24' in HEAD,
    'Service worker has a new cache namespace': 'callmed-static-v54117-visual-r24' in WORKER,
    'Service worker pre-caches the R24 stylesheet': "'/css/refinamento-r24.css'" in WORKER,
    'Light and dark palettes are both defined': ':root {' in CSS and ':root[data-theme="dark"]' in CSS,
    'Primary and secondary actions share consistent finish': '.cm9-primary-btn' in CSS and '.cm9-secondary-btn' in CSS,
    'Dark hero actions retain high contrast': 'portal-action' in CSS and 'background: #f0eaff' in CSS and 'color: #302451' in CSS,
    'Forms have hover and keyboard-focus states': ':hover:not(:disabled):not(:focus)' in CSS and ':focus-visible' in CSS,
    'Tables receive consistent spacing without sticky action overlays': 'table thead th' in CSS and 'position: sticky' not in CSS,
    'High-contrast and reduced-motion modes are retained': 'callmed-high-contrast' in CSS and 'prefers-reduced-motion' in CSS,
    'Responsive refinements include phone widths': '@media (max-width: 760px)' in CSS and '@media (max-width: 520px)' in CSS,
    'CallMed core workflow routes remain present': all(x in (WEB/'Views/Shared/_RoleNavigation.cshtml').read_text() for x in ['Consulta', 'Jornada']),
}
for label, passed in checks.items():
    print(f"{'PASS' if passed else 'FAIL'} {label}")
if not all(checks.values()):
    raise SystemExit(1)
print(f'{sum(checks.values())}/{len(checks)} verificações aprovadas')
