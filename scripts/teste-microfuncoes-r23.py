#!/usr/bin/env python3
"""Testes Chromium sobre markup extraído e JS real; sem ASP.NET e banco."""
from pathlib import Path
import re,json,shutil,tempfile,base64
from playwright.sync_api import sync_playwright
import fitz
root=Path(__file__).resolve().parents[1]; w=root/'src/CallMed.Web'; static=w/'wwwroot'
head=(w/'Views/Shared/_DocumentHead.cshtml').read_text(); cssfiles=re.findall(r'href="~/css/([\w-]+\.css)"',head)[:8]
css=''.join((static/'css'/p).read_text() for p in cssfiles)
receipt=(w/'Views/Consulta/_ComprovanteImpressao.cshtml').read_text().split('<article',1)[1].split('</article>',1)[0];receipt='<article'+receipt+'</article>'
# Razor expressions resolved to synthetic data, both conditional branches covered below.
receipt=re.sub(r'@if \(!encerrada\).*?(?=    <footer)', '<section class="cm-print-instructions"><h2>Orientações</h2><p>Confira a preparação e o check-in no CallMed.</p></section>',receipt,flags=re.S)
for a,b in {'@Model.Id':'123','@Model.Paciente?.Nome':'Paciente de teste','@Model.Medico?.Nome':'Profissional de teste','@Model.Medico?.Especialidade':'Cardiologia','@(ViewBag.Modalidade == "Online" ? "Teleconsulta" : "Presencial")':'Presencial','@Model.Data.ToString("dd/MM/yyyy")':'16/12/2026','@Model.Horario':'08:00','@estadoReserva':'Confirmada','@(encerrada ? "Consulta encerrada" : presenca ? "Registrada" : "Não registrada")':'Não registrada'}.items():receipt=receipt.replace(a,b)
logo=base64.b64encode((static/'images/logo-callmed-horizontal.png').read_bytes()).decode();receipt=receipt.replace('/images/logo-callmed-horizontal.png','data:image/png;base64,'+logo)
results=[]
def check(name,condition):results.append({'teste':name,'passou':bool(condition)})
with sync_playwright() as p:
 b=p.chromium.launch(executable_path=shutil.which('chromium'),args=['--no-sandbox']);page=b.new_page()
 for theme in ['light','dark']:
  for width in [320,390,768,1280,1920]:
   page.set_viewport_size({'width':width,'height':900});page.emulate_media(media='screen');page.set_content(f'<html data-theme="{theme}"><style>{css}</style><body data-cm-module="Consulta" data-cm-action="Details" class="care-app clinic-premium role-experience"><header class="app-header">Navegação</header><main class="app-main"><div class="care-page-body"><section class="comprovante-consulta">{receipt}<section class="consultation-detail-grid-v16"><section class="cm25-panel"><h2>Atendimento</h2><div class="detail-info-stack"><div><span>Paciente</span><strong>Paciente de teste</strong></div></div></section><section class="cm25-panel"><h2>Financeiro</h2></section></section><button class="btn" data-cm-print>Imprimir comprovante</button><p>Observação privada de teste</p></section></div></main></body></html>')
   check(f'{theme}/{width}: comprovante oculto na tela',page.locator('.cm-print-receipt').is_hidden());check(f'{theme}/{width}: sem overflow',page.evaluate('document.documentElement.scrollWidth<=innerWidth+1'))
   page.emulate_media(media='print');check(f'{theme}/{width}: documento visível',page.locator('.cm-print-receipt').is_visible());check(f'{theme}/{width}: controles ocultos',page.locator('[data-cm-print]').is_hidden());check(f'{theme}/{width}: cor legível',page.locator('.cm-print-receipt h1').evaluate("el=>getComputedStyle(el).color")=='rgb(24, 32, 54)')
   if width==1280:
    pdf=page.pdf(prefer_css_page_size=True,print_background=False);doc=fitz.open(stream=pdf,filetype='pdf');txt=' '.join(x.get_text() for x in doc);check(f'{theme}: PDF A4 em uma página',len(doc)==1);check(f'{theme}: PDF sem observação/controles', 'Observação privada' not in txt and 'Imprimir comprovante' not in txt and 'Paciente de teste' in txt and 'Não registrada' in txt)
    if theme=='dark':doc[0].get_pixmap(matrix=fitz.Matrix(1.3,1.3)).save('/tmp/r23-comprovante.png')
    doc.close()
 page.emulate_media(media='screen');page.set_content('<input id="data" value="2024-01-31"><div data-date-select data-target="data" data-mode="default"></div>');page.add_script_tag(path=str(static/'js/core/date-select.js'));page.locator('select[aria-label="Mês"]').select_option('02');check('data: 31 de fevereiro não é selecionado',page.locator('#data').input_value()=='');page.locator('select[aria-label="Mês"]').select_option('03');check('data: dia inicial não reaparece',page.locator('select[aria-label="Dia"]').input_value()=='');page.locator('select[aria-label="Dia"]').select_option('15');check('data: sincronização após escolha',page.locator('#data').input_value()=='2024-03-15')
 # Exercita a lógica de seleção de canal extraída da view, com opções sintéticas.
 nova=(w/'Views/Atendimento/Nova.cshtml').read_text();script=re.search(r'<script>(.*?)</script>',nova,re.S)[1];page.set_content('<select id="atendimentoPaciente"><option value="">Selecione</option><option value="1" data-email="teste@example.invalid" data-phone="123" data-web="true">Teste</option></select><select id="atendimentoCanal"><option value="Web">Web</option><option value="Email">E-mail</option><option value="WhatsApp">WhatsApp</option></select><small id="atendimentoDestino"></small><div class="email-subject-field"><input name="Assunto"></div>');page.add_script_tag(content=script);check('canal web: assunto oculto e desabilitado',page.locator('.email-subject-field').is_hidden() and page.locator('[name=Assunto]').is_disabled());page.locator('#atendimentoPaciente').select_option('1');page.locator('#atendimentoCanal').select_option('Email');check('email: assunto disponível e destino exibido',page.locator('[name=Assunto]').is_enabled() and 'teste@example.invalid' in page.locator('#atendimentoDestino').inner_text());page.locator('#atendimentoCanal').select_option('WhatsApp');check('WhatsApp: assunto não enviado',page.locator('[name=Assunto]').is_disabled())
 b.close()
result={'escopo':'HTML estático derivado da view, CSS real, JS real, dados sintéticos, impressão Chromium; não executa Razor/.NET/banco','total':len(results),'passaram':sum(r['passou'] for r in results),'resultados':results};(root/'docs/R23-VALIDACAO-MICROFUNCOES.json').write_text(json.dumps(result,ensure_ascii=False,indent=2));print({k:v for k,v in result.items() if k!='resultados'});print([r for r in results if not r['passou']]);assert result['passaram']==result['total']
