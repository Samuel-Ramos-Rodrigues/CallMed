#!/usr/bin/env python3
"""Inventário estático rastreável de views, controles, endpoints e JS (não é execução MVC)."""
from pathlib import Path
import re,csv,json,collections,subprocess
root=Path(__file__).resolve().parents[1]; w=root/'src/CallMed.Web'; docs=root/'docs'; views=sorted(list((w/'Views').rglob('*.cshtml'))+list((w/'Areas').rglob('*.cshtml')))
css='\n'.join(p.read_text() for p in (w/'wwwroot/css').glob('*.css')); jsfiles=sorted((w/'wwwroot/js').rglob('*.js')); js='\n'.join(p.read_text() for p in jsfiles)
class_names=set(re.findall(r'\.([A-Za-z_][\w-]*)',css)); controls=[]; inventory=[]; hooks=collections.defaultdict(set); classes=collections.defaultdict(set)
for p in views:
 s=p.read_text(encoding='utf-8-sig'); rel=str(p.relative_to(w)); counts=collections.Counter()
 for m in re.finditer(r'<(a|button|input|select|textarea|form|details|summary|dialog|iframe|video|audio)\b[^>]*>',s,re.I):
  tag=m[1].lower(); raw=m[0];counts[tag]+=1
  def attr(n):
   match=re.search(r'\b'+n+r'\s*=\s*["\']([^"\']*)["\']',raw);return match[1] if match else ''
  # Regex: Razor com expressões embutidas pode truncar um atributo; fonte e linha permitem revisar.
  controls.append([rel,s.count('\n',0,m.start())+1,tag,attr('asp-controller'),attr('asp-action'),attr('asp-page'),attr('href'),attr('method'),attr('type'),attr('name') or attr('asp-for'),attr('id'),';'.join(sorted(set(re.findall(r'\bdata-[\w-]+',raw)))),raw.replace('\n',' ')[:500],'Inventário estático; testar em execução'])
 for h in set(re.findall(r'\bdata-[a-z][\w-]*',s)): hooks[h].add(rel)
 for raw in re.findall(r'\bclass="([^"\n]+)"',s):
  for c in raw.split():
   if re.fullmatch(r'[A-Za-z][\w-]*',c) and c not in class_names: classes[c].add(rel)
 inventory.append([rel,*[counts[x] for x in ('a','button','input','select','textarea','form','details','dialog','video')], 'Inventário de markup; Razor e estados dinâmicos exigem servidor'])
def write(name,header,rows):
 with (docs/name).open('w',encoding='utf-8-sig',newline='') as f:
  wr=csv.writer(f,delimiter=';');wr.writerow(header);wr.writerows(rows)
write('R23-INVENTARIO-TELAS.csv',['view','links','botoes','inputs','selects','textarea','forms','details','dialogs','videos','escopo'],inventory)
write('R23-INVENTARIO-CONTROLES.csv',['view','linha','tag','controller','action','page','href','method','type','name','id','hooks','markup','validacao'],controls)
write('R23-INVENTARIO-HOOKS.csv',['hook','referencia_literal_js','referencia_literal_css','views'],[[h,h in js,h in css,' | '.join(sorted(ps))] for h,ps in sorted(hooks.items())])
write('R23-CLASSES-SEM-SELETOR-DIRETO.csv',['classe','views','observacao'],[[c,' | '.join(sorted(ps)),'Candidato: pode ser marcador JS, estado, herança ou expressão Razor; não implica erro visual'] for c,ps in sorted(classes.items())])
endpoints=[]
for p in sorted((w/'Controllers').rglob('*.cs')):
 s=p.read_text(); rel=str(p.relative_to(w)); cls=re.search(r'\bclass\s+(\w+Controller)\b',s)
 if not cls:continue
 for m in re.finditer(r'(?m)^\s*(?:\[[^\n]+\]\s*)*public\s+(?:async\s+)?(?:[\w.<>,?]+\s+)+?(\w+)\s*\(',s):
  raw=m[0]; method=m[1]
  if method==cls[1]: continue
  endpoints.append([rel,s.count('\n',0,m.start())+1,cls[1],method,' '.join(re.findall(r'\[[^\n]+\]',raw)), 'Revisar em execução: rota, verbo, permissão, entrada e efeito'])
write('R23-INVENTARIO-ENDPOINTS.csv',['arquivo','linha','controller','metodo','atributos_locais','validacao'],endpoints)
errors=[]
for p in jsfiles+[w/'wwwroot/service-worker.js']:
 r=subprocess.run(['node','--check',str(p)],capture_output=True,text=True)
 if r.returncode:errors.append([str(p.relative_to(w)),r.stderr])
res={'views':len(views),'controles_markup':len(controls),'metodos_publicos_candidatos':len(endpoints),'hooks_data':len(hooks),'classes_sem_seletor_direto':len(classes),'js_analisados':len(jsfiles)+1,'js_erros_sintaxe':errors,'escopo':'Inventário por regex e node --check, não certifica comportamento nem segurança.'}
(docs/'R23-AUDITORIA-ESTATICA.json').write_text(json.dumps(res,ensure_ascii=False,indent=2));print(json.dumps(res,ensure_ascii=False));assert not errors
