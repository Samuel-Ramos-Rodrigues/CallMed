#!/usr/bin/env python3
"""R13 responsive CSS smoke using representative HTML, not live authenticated Razor."""
from pathlib import Path
import base64
from playwright.sync_api import sync_playwright
import os
ROOT=Path(__file__).resolve().parents[2]
CSS=ROOT/'src/CallMed.Web/wwwroot/css'
styles='\n'.join((CSS/n).read_text() for n in ('structure.css','clinic-premium.css','teleconsulta.css'))
logo=base64.b64encode((CSS.parent/'images/logo-callmed-horizontal.png').read_bytes()).decode()
brand=f'<span class="clinic-brand-lockup"><img class="clinic-brand-logo" src="data:image/png;base64,{logo}" alt="CallMed"><small>SAÚDE CONECTADA</small></span>'
sprite=(CSS.parent/'icons/callmed-ui.svg').read_text().replace('<svg ', '<svg style="position:absolute;width:0;height:0;overflow:hidden" ',1)
nav=''.join(f'<a href="#" {"aria-current=page" if i==0 else ""}><svg></svg><span class="cm-nav-full-label">{t}</span></a>' for i,t in enumerate(('Início','Agenda','Consultas','Teleconsulta')))
header='<header class="app-header"><div class="app-header-inner"><a class="app-brand care-mobile-brand">CallMed</a><div class="care-header-context"><span>Perfil</span><strong>Visão geral</strong></div><div class="header-tools"><button class="cm-search-shortcut">Mais funções</button><button class="v18-icon-button">♧</button><button class="v18-icon-button">Aa</button><button class="v18-icon-button">◐</button><div class="v18-profile-wrap"><button class="profile-trigger"><span class="user-avatar">P</span><span class="profile-copy"><span>Usuário de teste</span><small>Paciente</small></span></button></div></div></div></header>'
sidebar=f'<aside class="care-sidebar"><a class="care-brand">CallMed</a><span class="care-role">Área de trabalho</span><nav class="care-nav"><span class="care-nav-label">Principal</span><div class="care-main-links">{nav}</div><details class="care-nav-group"><summary>Agenda inteligente</summary><a href="#">Lista de espera</a></details></nav><div class="care-sidebar-end"><small>CallMed · R13</small></div></aside>'
heading=lambda text:f'<header class="r11-page-heading clinic-hero"><div><p class="r11-kicker">CallMed</p><h1>{text}</h1><p>Organize suas atividades.</p></div></header>'
patient='<section class="r11-patient"><div class="patient-standard r11-dashboard"><header class="care-welcome clinic-hero"><div><p class="care-eyebrow">Minha saúde</p><h1>Olá, paciente</h1><p>Organize seu atendimento, do agendamento à consulta.</p></div><span class="care-date">sexta-feira, 4 de dezembro</span></header><div class="care-patient-desk"><section class="care-next-visit"><div class="care-visit-heading"><span class="care-eyebrow">Seu atendimento</span><h2>Próxima consulta</h2></div><div class="care-appointment"><div class="care-calendar-tile"><strong>04</strong><span>dez</span></div><div><h3>Clínica geral</h3><p>Profissional de teste · 09:00</p><span class="care-status">Confirmada</span></div></div><a class="btn" href="#">Acompanhar e preparar consulta</a><p class="care-hint">Veja confirmação, orientações, check-in e acesso à sala.</p><a class="care-text-link" href="#">Ver todos os atendimentos</a></section><section class="care-quick"><h2>Como podemos ajudar?</h2><div class="clinic-action-grid">'+''.join(f'<a href="#"><svg></svg><span><strong>{t}</strong><small>Consulte as informações do atendimento.</small></span><b>›</b></a>' for t in ('Marcar outra consulta','Confirmações e ofertas','Fila de espera','Exames e documentos','Preciso de ajuda'))+'</div></section></div><section class="care-process"><h2>Seu atendimento em quatro etapas</h2><ol>'+''.join(f'<li><span>{i+1}</span><div><strong>{t}</strong><small>Próximos passos</small></div></li>' for i,t in enumerate(('Agendar','Confirmar','Preparar','Ser atendido')))+'</ol></section></div></section>'

rows=''.join('<a href="#"><time>09:00</time><span><strong>Paciente de teste</strong><small>Consulta presencial</small></span><em>Confirmada</em><b>›</b></a>' for _ in range(18))
clinical='<section class="r11-clinician">'+heading('Minha agenda')+'<div class="r11-clinical-desk"><section class="cm9-doctor-list"><h2>Atendimentos de hoje</h2><ol class="cm9-appointment-list">'+''.join('<li><time>09:00</time><span class="cm9-appt-line"></span><a href="#"><span><strong>Paciente de teste</strong><small>Consulta presencial</small></span><em>Confirmada</em></a></li>' for _ in range(18))+'</ol></section><aside class="cm9-clinical-focus"><h2>Próximo paciente</h2><a class="btn" href="#">Iniciar atendimento</a></aside></div></section>'
metrics=lambda cls: '<section class="care-outcomes">'+''.join(f'<article><span>{t}</span><strong>25</strong><small>Período atual</small></article>' for t in ('Taxa de faltas','Ocupação da agenda','Vagas recuperadas','Fila de espera'))+'</section>' 
reception='<section class="r11-reception">'+heading('Recepção de hoje')+metrics('r11-metrics')+'<div class="r11-reception-desk"><section class="cm9-staff-activity"><h2>Próximas consultas</h2><div class="cm9-activity-grid">'+rows+'</div></section><div class="cm9-staff-board">'+''.join(f'<section class="cm9-staff-lane"><header><div><h2>{t}</h2></div><strong>10</strong></header><nav>'+''.join('<a href="#"><span>Consultar registros</span><b>Ver ›</b></a>' for _ in range(3))+'</nav></section>' for t in ('Pendências','Confirmações','Atendimentos'))+'</div></div></section>'
admin='<section class="r11-management">'+heading('Visão geral da clínica')+metrics('cm9-admin-kpis')+'<div class="r11-admin-desk"><section class="cm9-admin-chart"><h2>Situação da agenda</h2><p>Distribuição das consultas</p></section><aside class="cm9-admin-priorities"><h2>Alertas e pendências</h2><a class="btn" href="#">Abrir gestão</a></aside></div></section>'
sidebar=sidebar.replace('>CallMed</a>', '>'+brand+'</a>').replace('<svg></svg>','<svg><use href="#calendar"/></svg>')
header=header.replace('>CallMed</a>', '>'+brand+'</a>')
patient=patient.replace('<svg></svg>','<svg><use href="#calendar"/></svg>')
with sync_playwright() as p:
 browser=p.chromium.launch(executable_path=os.getenv('CHROMIUM_PATH') or '/usr/bin/chromium',headless=True,args=['--no-sandbox'])
 count=0
 for role,body in [('patient',patient),('doctor',clinical),('staff',reception),('admin',admin)]:
  for theme in ('light','dark','contrast'):
   for width in (360,390,768,1100,1440):
    page=browser.new_page(viewport={'width':width,'height':900})
    page.set_content(f'<!doctype html><html data-theme="{'dark' if theme=='dark' else 'light'}" class="{'callmed-high-contrast' if theme=='contrast' else ''}"><head><style>{styles}</style></head><body class="callmed-app care-app clinic-premium nova-{role}">{sprite}<div class="care-shell">{sidebar}<div class="care-main-column">{header}<main class="app-main"><div class="care-page-body">{body}</div></main></div></div><nav class="callmed-mobile-nav">{nav}</nav></body></html>')
    result=page.evaluate('''() => ({overflow:document.documentElement.scrollWidth>innerWidth+1,sidebar:getComputedStyle(document.querySelector('.care-sidebar')).display!=='none',mobile:getComputedStyle(document.querySelector('.callmed-mobile-nav')).display!=='none'})''')
    assert not result['overflow'],(role,theme,width,result)
    assert result['sidebar']==(width>1050) and result['mobile']==(width<=1050),(role,theme,width,result)
    if theme=='dark' and width==1440 and os.getenv('R13_PREVIEW'):page.screenshot(path=os.environ['R13_PREVIEW'].replace('.png',f'-{role}.png'),full_page=True)
    count+=1;page.close()
 browser.close()
 print(f'{count} combinações CSS/perfil/tema/largura aprovadas em HTML representativo (não Razor autenticado).')
