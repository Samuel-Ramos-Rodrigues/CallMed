#!/usr/bin/env python3
"""Regression check: actual Razor public markup, static rendering only (no .NET). Requires Playwright + Chromium."""
from pathlib import Path
import re, json, shutil, tempfile, base64, mimetypes
from playwright.sync_api import sync_playwright
root=Path(__file__).resolve().parents[1]; web=root/'src/CallMed.Web'; static=web/'wwwroot'
layout=(web/'Views/Shared/_PublicLayout.cshtml').read_text(); auth=(web/'Views/Shared/_AuthLayout.cshtml').read_text(); brand=(web/'Views/Shared/_ClinicBrand.cshtml').read_text(); home=(web/'Views/Home/Index.cshtml').read_text(); head=(web/'Views/Shared/_DocumentHead.cshtml').read_text()
css=re.findall(r'href="~/css/([\w-]+\.css)"',head)[:8]
def data(path):
    return 'data:'+ (mimetypes.guess_type(path.name)[0] or 'application/octet-stream')+';base64,'+base64.b64encode(path.read_bytes()).decode()
def css_asset(m):
    name=m.group(1).strip("\"'"); path=(static/name.lstrip('/')) if name.startswith('/') else (static/'css'/name).resolve()
    return 'url("'+data(path)+'")' if path.is_file() else m.group(0)
styles='<style>'+''.join(re.sub(r'url\(([^)]+)\)',css_asset,(static/'css'/p).read_text()) for p in css)+'</style>'

def markup(s):
    s=re.sub(r'<partial name="(?:[^"\n]*/)?_ClinicBrand(?:\.cshtml)?"\s*/>',lambda m:brand,s)
    s=re.sub(r'\sasp-[\w-]+="[^"]*"','',s).replace('src="~/','src="/')
    s=re.sub(r'src="(/images/[^"]+)"',lambda m:'src="'+data(static/m.group(1).lstrip('/'))+'"',s)
    return re.sub(r'<a(?![^>]*\bhref=)([^>]*)>',r'<a href="#"\1>',s)
header=markup(re.search(r'<header class="public-header">.*?</header>',layout,re.S)[0]); footer=markup(re.search(r'<footer.*?</footer>',layout,re.S)[0]); authfooter=markup(re.search(r'<footer.*?</footer>',auth,re.S)[0]); body=markup(home[home.index('<section class="r11-public-intro">'):home.rindex('}')].strip()); logout=markup((web/'Areas/Identity/Pages/Account/Logout.cshtml').read_text().split('<main',1)[1]); logout='<main'+logout; denied=markup((web/'Areas/Identity/Pages/Account/AccessDenied.cshtml').read_text().split('<main',1)[1]); denied='<main'+denied
results=[]
with tempfile.TemporaryDirectory() as tmp:
 with sync_playwright() as p:
    browser=p.chromium.launch(executable_path=shutil.which('chromium') or None,args=['--no-sandbox']); page=browser.new_page()
    for name,cls,content in [('home','public-body r4-public r5-public',header+'<main id="conteudo">'+body+'</main>'+footer),('logout','identity-body r4-auth r5-auth',logout+authfooter),('denied','identity-body r4-auth r5-auth',denied+authfooter)]:
      for width in (320,390,768,1280,1920):
       for theme,extra in [('light',''),('dark',''),('light','callmed-large-text callmed-high-contrast')]:
        page.set_viewport_size({'width':width,'height':900});page.set_content(f'<!DOCTYPE html><html data-theme="{theme}" class="{extra}"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">{styles}</head><body class="{cls}">{content}</body></html>');page.evaluate('document.fonts.ready');
        check=page.evaluate('''({name,width})=>{let failures=[];const box=s=>document.querySelector(s).getBoundingClientRect();if(document.documentElement.scrollWidth>width+1)failures.push('horizontal overflow');const foot=document.querySelector('footer');if(getComputedStyle(foot).display!=='flex')failures.push('footer not flex');if(name==='home'){const nav=box('.public-nav'),brand=box('.public-nav>.app-brand'),links=box('.public-links');if(width>=768&&(Math.abs((brand.top+brand.bottom)/2-(links.top+links.bottom)/2)>2||links.left<brand.right))failures.push('desktop header alignment');let items=[...document.querySelectorAll('.public-links>a')].map(x=>x.getBoundingClientRect());for(let i=1;i<items.length;i++){if(items[i].top<items[i-1].bottom-2&&items[i].left<items[i-1].right+3)failures.push('link overlap');}if(links.right>nav.right||links.left<nav.left)failures.push('links outside nav');}if(name==='logout'){const card=box('.identity-card');if(Math.abs((card.left+card.right)/2-width/2)>2)failures.push('logout not centered');}return failures;}''',{'name':name,'width':width});results.append({'page':name,'width':width,'theme':theme,'accessibility':bool(extra),'failures':check})
    browser.close()
out={'scope':'Actual Razor markup with tag helpers resolved statically, real styles; no server/authentication', 'cases':len(results),'passed':sum(not r['failures'] for r in results),'results':results}; (root/'docs/R22-VALIDACAO-LAYOUT.json').write_text(json.dumps(out,indent=2));print(json.dumps({k:v for k,v in out.items() if k!='results'}));print([r for r in results if r['failures']]);assert out['passed']==out['cases']
