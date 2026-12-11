#!/usr/bin/env python3
"""R11 responsive CSS smoke using representative HTML, not live authenticated Razor."""
from pathlib import Path
from playwright.sync_api import sync_playwright
import os
ROOT=Path(__file__).resolve().parents[2]
CSS=ROOT/'src/CallMed.Web/wwwroot/css'
styles='\n'.join((CSS/n).read_text() for n in ('structure.css','clinic-premium.css'))
nav=''.join(f'<a href="#" {"aria-current=page" if i==0 else ""}><svg></svg><span class="cm-nav-full-label">{t}</span></a>' for i,t in enumerate(('Início','Agenda','Consultas','Teleconsulta')))
header='<header class="app-header"><div class="app-header-inner"><a class="app-brand r11-mobile-brand">CallMed</a><div class="r11-header-context"><span>Perfil</span><strong>Visão geral</strong></div><div class="header-tools"><button class="cm-search-shortcut">Mais funções</button><button class="v18-icon-button">♧</button><button class="v18-icon-button">Aa</button><button class="v18-icon-button">◐</button><div class="v18-profile-wrap"><button class="profile-trigger"><span class="user-avatar">P</span><span class="profile-copy"><span>Usuário de teste</span><small>Paciente</small></span></button></div></div></div></header>'
sidebar=f'<aside class="r11-sidebar"><a class="r11-brand">CallMed</a><span class="r11-role">Área de trabalho</span><nav class="r11-nav"><span class="r11-nav-label">Principal</span><div class="primary-nav">{nav}</div><details class="r11-nav-group"><summary>Agenda inteligente</summary><a href="#">Lista de espera</a></details></nav><div class="r11-sidebar-end"><small>CallMed · R11</small></div></aside>'
heading=lambda text:f'<header class="r11-page-heading"><div><p class="r11-kicker">CallMed</p><h1>{text}</h1><p>Organize suas atividades.</p></div></header>'
patient='<section class="r11-patient"><div class="patient-standard r11-dashboard">'+heading('Olá, paciente')+'<nav class="r11-task-grid">'+''.join(f'<a class="r11-task {"r11-task-primary" if i==0 else ""}" href="#"><svg></svg><strong>{t}</strong><span>Consulte as informações do atendimento.</span><b>→</b></a>' for i,t in enumerate(('Agendar consulta','Fila de espera','Meus exames','Preciso de ajuda')))+'</nav><div class="r11-patient-columns"><section class="r11-panel"><header class="r11-panel-head"><h2>Próxima consulta</h2><a href="#">Ver consultas →</a></header><div class="r11-empty"><h3>Você não tem consultas marcadas</h3><p>Quando agendar, o atendimento aparecerá aqui.</p></div></section><section class="r11-panel"><header class="r11-panel-head"><h2>Solicitações recentes</h2></header><div class="r11-empty"><h3>Nenhuma solicitação recente</h3></div></section></div><section class="r11-panel r11-journey"><ol>'+''.join(f'<li><span>{i+1}</span><div><strong>{t}</strong><small>Próximos passos</small></div></li>' for i,t in enumerate(('Agendar','Confirmar','Fazer check-in','Ser atendido')))+'</ol></section></div></section>'
rows=''.join('<a href="#"><time>09:00</time><span><strong>Paciente de teste</strong><small>Consulta presencial</small></span><em>Confirmada</em><b>›</b></a>' for _ in range(18))
clinical='<section class="r11-clinician">'+heading('Minha agenda')+'<div class="r11-clinical-desk"><section class="cm9-doctor-list"><h2>Atendimentos de hoje</h2><ol class="cm9-appointment-list">'+''.join('<li><time>09:00</time><span class="cm9-appt-line"></span><a href="#"><span><strong>Paciente de teste</strong><small>Consulta presencial</small></span><em>Confirmada</em></a></li>' for _ in range(18))+'</ol></section><aside class="cm9-clinical-focus"><h2>Próximo paciente</h2><a class="btn" href="#">Iniciar atendimento</a></aside></div></section>'
metrics=lambda cls: f'<div class="{cls}">'+''.join(f'<a href="#"><span>{t}</span><strong>25</strong><em>Período atual</em></a>' for t in ('Consultas','Confirmações','Solicitações pendentes','Conversas abertas'))+'</div>'
reception='<section class="r11-reception">'+heading('Recepção de hoje')+metrics('r11-metrics')+'<div class="r11-reception-desk"><section class="cm9-staff-activity"><h2>Próximas consultas</h2><div class="cm9-activity-grid">'+rows+'</div></section><div class="cm9-staff-board">'+''.join(f'<section class="cm9-staff-lane"><header><div><h2>{t}</h2></div><strong>10</strong></header><nav>'+''.join('<a href="#"><span>Consultar registros</span><b>Ver ›</b></a>' for _ in range(3))+'</nav></section>' for t in ('Pendências','Confirmações','Atendimentos'))+'</div></div></section>'
admin='<section class="r11-management">'+heading('Visão geral da clínica')+metrics('cm9-admin-kpis')+'<div class="r11-admin-desk"><section class="cm9-admin-chart"><h2>Situação da agenda</h2><p>Distribuição das consultas</p></section><aside class="cm9-admin-priorities"><h2>Alertas e pendências</h2><a class="btn" href="#">Abrir gestão</a></aside></div></section>'
with sync_playwright() as p:
 browser=p.chromium.launch(executable_path=os.getenv('CHROMIUM_PATH') or '/usr/bin/chromium',headless=True,args=['--no-sandbox'])
 count=0
 for role,body in [('patient',patient),('doctor',clinical),('staff',reception),('admin',admin)]:
  for theme in ('light','dark'):
   for width in (360,390,768,1100,1440):
    page=browser.new_page(viewport={'width':width,'height':900})
    page.set_content(f'<!doctype html><html data-theme="{theme}"><head><style>{styles}</style></head><body class="callmed-app r11-app nova-{role}"><div class="r11-shell">{sidebar}<div class="r11-main-column">{header}<main class="app-main"><div class="r11-page-body">{body}</div></main></div></div><nav class="callmed-mobile-nav">{nav}</nav></body></html>')
    result=page.evaluate('''() => ({overflow:document.documentElement.scrollWidth>innerWidth+1,sidebar:getComputedStyle(document.querySelector('.r11-sidebar')).display!=='none',mobile:getComputedStyle(document.querySelector('.callmed-mobile-nav')).display!=='none'})''')
    assert not result['overflow'],(role,theme,width,result)
    assert result['sidebar']==(width>1050) and result['mobile']==(width<=1050),(role,theme,width,result)
    if role=='patient' and theme=='dark' and width==1440 and os.getenv('R11_PREVIEW'):page.screenshot(path=os.environ['R11_PREVIEW'],full_page=True)
    count+=1;page.close()
 browser.close()
 print(f'{count} combinações CSS/perfil/tema/largura aprovadas em HTML representativo (não Razor autenticado).')
