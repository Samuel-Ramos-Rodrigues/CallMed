from pathlib import Path
from playwright.sync_api import sync_playwright
import re,json
p=Path(__file__).resolve().parents[2]/'src/CallMed.Web'
css='\n'.join((p/'wwwroot/css'/f).read_text() for f in ['structure.css','clinic-premium.css','role-experience.css','header-command.css','compact-workflows.css','component-quality.css','central-workspace.css'])
feedback=(p/'wwwroot/js/core/feedback.js').read_text()
raw=(p/'Views/RecepcaoPendencias/Index.cshtml').read_text()
aside=re.search(r'<aside class="r3-content-card r3-reception-aside".*?</aside>',raw,re.S).group(0)
metrics=re.search(r'<div class="r3-reception-metrics.*?</div>\s*</div>',raw,re.S).group(0)
metrics=re.sub(r'@Model\.[\w.]+','12',metrics)
assistant=(p/'Views/Shared/_AssistenteFlutuante.cshtml').read_text().split('<section id="mksan-ai-widget"',1)[1].split('</section>',1)[0]
assistant='<section id="mksan-ai-widget"'+assistant+'</section>'
assistant=assistant.replace('aria-hidden="true"\n             aria-label','aria-hidden="false"\n             aria-label').replace('@Html.AntiForgeryToken()','')
assistant=re.sub(r'<template.*?</template>','',assistant,flags=re.S)
assistant=assistant.replace('role="log"','role="log"').replace('aria-relevant="additions"></div>','aria-relevant="additions">'+''.join(f'<div class="mksan-widget-msg {"bot" if i%2 else "user"}">Mensagem de teste com informação {i}</div>' for i in range(20))+'</div>')
role_html={
'patient':'<section class="cm10-page"><h1>Meu início</h1><a class="btn-link-clean">Agendar consulta</a></section>',
'doctor':'<details class="cm50-availability" open><summary>Disponibilidade</summary><div class="cm50-availability-grid"><section><h3>Vagas</h3><form><span>04/12 · 09:00</span><button class="cm50-minilink">Bloquear</button></form></section></div></details>',
'staff':metrics+aside,
'admin':'<section class="cm10-page"><h1>Gestão</h1><div class="weekly-schedule-v16"><article class="schedule-day-v16"><header class="schedule-day-v16-head"><label class="schedule-day-toggle-v16"><input type="checkbox">Segunda-feira</label><small>2 horários</small></header><div class="schedule-day-v16-body"><div class="schedule-add-time"><select><option>07:00</option></select><button class="btn secondary">Adicionar</button></div><div class="schedule-chip-list"><span class="schedule-time-chip"><b>07:00</b><button type="button">×</button></span></div></div></article></div></section>'}
central='<section class="cm50-central"><div class="atendimento-shell"><aside class="atendimento-inbox"><div class="atendimento-conversation-list">'+''.join('<a class="atendimento-conversation"><span class="cm-contact-avatar">P</span><span class="conversation-copy"><span class="conversation-topline"><strong>Paciente com um nome extremamente comprido para testar estouro '+str(i)+'</strong><time>04/12 12:30</time></span><small><span>WhatsApp · IA</span></small><span class="conversation-preview">'+('Mensagem sem separação'*30)+'</span></span></a>' for i in range(25))+'</div></aside><section class="atendimento-chat"><div class="atendimento-messages"><article class="atendimento-message outgoing"><p>'+('link-muito-longo'*60)+'</p><div class="message-failure is-waiting"><strong class="message-failure-title">Envio aguardando liberação</strong><small class="message-error">Limite temporário (HTTP 429)</small><small class="message-retry-time">Nova tentativa permitida a partir de 04/12 12:50</small><form class="atendimento-retry-form"><button class="btn-link-clean" disabled>Aguardando liberação</button></form></div></article></div><form class="atendimento-compose"><button>+</button><textarea></textarea><button class="btn">Enviar</button></form></section><aside class="atendimento-context">Informações</aside></div></section>'
results=[]
with sync_playwright() as pw:
 b=pw.chromium.launch(executable_path='/usr/bin/chromium',args=['--no-sandbox'])
 for role,html in role_html.items():
  for width in [390,768,1440]:
   for theme,contrast in [('light',''),('dark',''),('dark','callmed-high-contrast')]:
    page=b.new_page(viewport={'width':width,'height':900});errors=[];page.on('pageerror',lambda e:errors.append(str(e)))
    page.set_content(f'<!doctype html><html data-theme="{theme}" class="{contrast}"><head><meta name="viewport" content="width=device-width"><style>{css}</style></head><body class="care-app clinic-premium role-experience nova-{role}"><main class="app-main"><div class="alert error" role="alert">Limite temporário da Evolution (HTTP 429).</div>{html}</main>{assistant}<script>{feedback}</script></body></html>')
    page.locator('.cm-feedback-banner.is-warning').wait_for()
    assert page.locator('.cm-feedback-banner-title').inner_text()=='Envio temporariamente limitado'
    page.locator('.cm-feedback-banner-close').click();assert page.locator('.cm-feedback-banner').is_hidden()
    assert page.evaluate('document.documentElement.scrollWidth<=innerWidth+1'),(role,width,theme,'page overflow')
    widget=page.locator('#mksan-ai-widget');assert widget.is_visible()
    box=widget.bounding_box();assert box['x']>=0 and box['y']>=0 and box['x']+box['width']<=width+1
    assert page.locator('#mksan-widget-messages').evaluate('(e)=>e.scrollHeight>e.clientHeight')
    assert page.locator('#mksan-widget-send').is_visible()
    if role=='staff':
     links=page.locator('.r3-reception-aside nav>a');assert links.count()==4
     boxes=[x.bounding_box() for x in links.all()];assert all(a['y']+a['height']<=b['y']+1 for a,b in zip(boxes,boxes[1:]))
    assert not errors,errors
    results.append([role,width,theme,contrast]);page.close()
 for width in [390,768,1440]:
  for theme in ['light','dark']:
   page=b.new_page(viewport={'width':width,'height':900});page.set_content(f'<html data-theme="{theme}"><head><meta name="viewport" content="width=device-width"><style>{css}</style></head><body class="care-app clinic-premium role-experience nova-staff central-context"><main class="app-main">{central}</main></body></html>')
   assert page.evaluate('document.documentElement.scrollWidth<=innerWidth+1')
   if width>1100: assert page.locator('.atendimento-conversation-list').evaluate('(e)=>e.scrollWidth<=e.clientWidth+1')
   results.append(['central',width,theme]);page.close()
 b.close()
print(json.dumps({'representative_scenarios_passed':len(results),'scenarios':results},ensure_ascii=False))
