from pathlib import Path
from playwright.sync_api import sync_playwright
import json
root=Path(__file__).resolve().parents[2]
web=root/'src/CallMed.Web'
css='\n'.join((web/'wwwroot/css'/f).read_text() for f in ['structure.css','clinic-premium.css','role-experience.css','header-command.css','compact-workflows.css','component-quality.css','refinamento-r21.css','central-workspace.css'])
journey='''<section class="jornada cm-workspace cm-flow-consultation-detail"><a class="btn secondary cm-journey-back" href="#">Voltar às minhas consultas</a><header class="cm-journey-heading"><h1>Minha consulta e próximos passos</h1><p>Profissional de teste · 07/12/2026 às 14:30</p></header><p class="j-etapa">Presença confirmada · Presencial</p><aside class="cm-journey-next"><span class="eyebrow">PRÓXIMO PASSO</span><strong>Confira seus dados de cadastro.</strong></aside><details class="j-card cm-journey-step" data-step-state="complete"><summary><h2>1. Confirmar presença</h2><span>Concluído</span></summary><p>Presença confirmada.</p></details><details class="j-card cm-journey-step" open data-step-state="current"><summary><h2>2. Conferir pré-cadastro</h2><span>Pendente</span></summary><dl><dt>Nome</dt><dd>Paciente de teste</dd><dt>Pagamento</dt><dd>Convênio de teste</dd></dl><form><label class="j-check"><input type="checkbox" required>Conferi meus dados</label><button class="btn">Confirmar pré-cadastro</button></form></details><details class="j-card cm-journey-step" data-step-state="expired"><summary><h2>3. Check-in antecipado</h2><span>Prazo encerrado</span></summary><p>O prazo para check-in terminou.</p></details><section class="j-card" id="j-clinico"><h2>Preparação para a sessão</h2><p id="clinico-status">Formulário protegido</p><details id="chaves"><summary>Configurar minha chave de acesso</summary><label>Senha<input type="password"></label><div class="j-actions"><button class="btn">Criar chave e baixar cópia</button><input type="file"></div></details></section></section>'''
roles={'patient':journey,'doctor':'<section class="jornada"><section class="j-card"><h2>Atendimento profissional</h2><form class="j-form"><label>Nome<input></label><label>Perguntas<textarea></textarea></label><button class="btn">Publicar formulário</button></form></section></section>','staff':'<section class="jornada"><section class="j-card"><h2>Recepção · somente exceções</h2><div class="j-actions"><button class="btn secondary">Validar chegada manualmente</button><button class="btn secondary">Confirmar pagamento ou convênio</button></div><form class="j-form"><label>Sala presencial<select><option>Consultório de teste</option></select></label><button class="btn">Salvar organização do atendimento</button></form></section></section>','admin':'<section class="cm-feedback-filters"><label>Profissional<select><option>Todos</option></select></label><label>Período<input type="date"></label><button class="btn">Filtrar</button></section><div class="cm-feedback-responses"><article><div><span class="cm-feedback-score">5</span><strong>Avaliação de teste</strong></div><p>Comentário</p></article></div>'}
results=[]
with sync_playwright() as pw:
 b=pw.chromium.launch(executable_path='/usr/bin/chromium',args=['--no-sandbox'])
 page=b.new_page()
 for role,html in roles.items():
  for width in (320,390,768,1440):
   for theme,cls in [('light',''),('dark',''),('dark','callmed-high-contrast')]:
    page.set_viewport_size({'width':width,'height':900})
    page.set_content(f'<!doctype html><html data-theme="{theme}" class="{cls}"><head><meta name="viewport" content="width=device-width"><style>{css}</style></head><body class="callmed-app care-app clinic-premium role-experience nova-{role}"><main class="app-main"><div class="care-page-body">{html}</div></main></body></html>')
    assert page.evaluate('document.documentElement.scrollWidth<=innerWidth+1'), (role,width,theme,cls,'overflow')
    if role=='patient':
     d=page.locator('details.cm-journey-step').first;d.locator('summary').click();assert d.get_attribute('open') is not None;d.locator('summary').click();assert d.get_attribute('open') is None
     assert page.get_by_role('button',name='Confirmar pré-cadastro').is_visible()
     page.locator('#chaves summary').click(); assert page.locator('#chaves input[type=password]').is_visible()
    results.append([role,width,theme,cls])
 # Verify the missing registration and confirmation popover states independently.
 for width in (320,390,768,1440):
  for theme in ('light','dark'):
   page.set_viewport_size({'width':width,'height':900})
   page.set_content(f'<html data-theme="{theme}"><head><style>{css}</style></head><body class="identity-body"><main class="register-card"><div class="form-etapa ativa" id="step-a">Dados</div><div class="form-etapa" id="step-b">Acesso</div><div class="campos-convenio" id="insurance">Convênio</div></main></body></html>')
   assert page.locator('#step-a').is_visible() and not page.locator('#step-b').is_visible() and not page.locator('#insurance').is_visible()
   page.locator('#step-a').evaluate("e=>e.classList.remove('ativa')");page.locator('#step-b').evaluate("e=>e.classList.add('ativa')");page.locator('#insurance').evaluate("e=>e.classList.add('ativo')")
   assert not page.locator('#step-a').is_visible() and page.locator('#step-b').is_visible() and page.locator('#insurance').is_visible()
   results.append(['registration',width,theme,''])
   page.set_content(f'<html data-theme="{theme}"><head><style>{css}</style></head><body class="callmed-app care-app clinic-premium role-experience nova-staff"><main class="cm-command-bar"><div class="cm-confirm-popover"><div class="cm-confirm-popover-head"><div><strong>Confirmações</strong><small>Ações pendentes</small></div></div><article class="cm-confirm-mini-item"><div class="cm-confirm-mini-icon">C</div><div class="cm-confirm-mini-copy"><strong>Consulta aguardando confirmação</strong><small>Paciente de teste</small><div class="cm-confirm-mini-actions"><button class="cm-confirm-primary">Confirmar horário</button><a href="#">Ver</a></div></div></article></div></main></body></html>')
   assert page.evaluate('document.documentElement.scrollWidth<=innerWidth+1')
   assert page.locator('.cm-confirm-mini-actions').evaluate("e=>getComputedStyle(e).display")=='flex'
   results.append(['confirmations',width,theme,''])
 b.close()
print(json.dumps({'representative_scenarios_passed':len(results),'scenarios':results},ensure_ascii=False))
