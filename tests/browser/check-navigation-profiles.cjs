const assert = require('node:assert/strict');
const path = require('node:path');
const fs = require('node:fs');
const { spawn } = require('node:child_process');
const { chromium } = require('playwright');

const raiz = path.resolve(__dirname, '../..');
const saida = process.env.CALLMED_BROWSER_OUTPUT || path.join(require('node:os').tmpdir(), 'callmed-perfis-' + Date.now());
const perfis = { p: 'Paciente', m: 'Profissional de saúde', f: 'Recepção', a: 'Administrador' };
fs.mkdirSync(saida, { recursive: true });
const registros = [];
const erros = [];
const acoes = [];

function rotas(link) {
  const especiais = {
    'Aplicativo/Index': '/aplicativo', 'Checkin/Abrir': '/checkin', 'Checkin/Terminal': '/checkin/terminal',
    'Consulta/Equipe': '/Consulta', 'Consulta/Remarcar': '/Consulta/Remarcar/40',
    'HistoricoExames/Index': '/HistoricoExames?pacienteId=1', 'Home/Index': '/',
    'Home/Privacidade': '/privacidade', 'Home/TermosDeUso': '/termos-de-uso',
    'Jornada/Acao': link, 'Jornada/LinkIndisponivel': '/consulta-acao', 'Jornada/TeleNaoEncontrada': '/Jornada/Tele/9999',
    'Jornada/Consulta': '/Jornada/Consulta/1', 'Jornada/Tele': '/Jornada/Tele/1',
    'MinhaConta/Edit': '/MinhaConta/Edit', 'Privacidade/Gestao': '/dados-e-privacidade/gestao',
    'Privacidade/Index': '/dados-e-privacidade', 'Solicitacoes/Detalhes': '/Solicitacoes/Detalhes/1002',
  };
  const views = path.join(raiz, 'src/CallMed.Web/Views');
  const lista = [];
  for (const grupo of fs.readdirSync(views, {withFileTypes:true})) {
    if (!grupo.isDirectory() || grupo.name === 'Shared') continue;
    for (const arquivo of fs.readdirSync(path.join(views, grupo.name))) {
      if (!arquivo.endsWith('.cshtml') || arquivo.startsWith('_')) continue;
      const acao = arquivo.slice(0, -7);
      const nome = grupo.name + '/' + acao;
      const comId = ['Details','Edit','Delete','Gerenciar'].includes(acao);
      const url = especiais[nome] || '/' + grupo.name + (acao === 'Index' ? '' : '/' + acao) + (comId ? '/1' : '');
      lista.push([nome, url]);
    }
  }
  for (const nome of ['AccessDenied','ForgotPassword','Login','Logout','Register','ResetPasswordConfirmation'])
    lista.push(['Conta/' + nome, '/Identity/Account/' + nome]);
  for (const url of ['/Salas?aba=online','/Salas?aba=fisicas','/Jornada?modo=online',
    '/MinhaConta?aba=seguranca','/MinhaConta?aba=preferencias','/Atendimento?id=100','/Atendimento?id=103',
    '/Consulta?situacao=historico','/Solicitacoes?aba=solicitacoes','/Paciente?pagina=2','/Paciente?pagina=3',
    '/acesso','/Paciente/Details/1?solicitacoes=2']) lista.push([url,url]);
  return lista;
}
async function principal() {
  const proc = spawn(process.env.CALLMED_DOTNET_HOST || 'dotnet', [
    'tests/CallMed.Checks/bin/' + (process.env.CALLMED_CHECKS_CONFIGURATION || 'Debug') + '/net10.0/CallMed.Checks.dll',
    '--perfil-consultas-fixture'
  ], { cwd: raiz, env: {...process.env, CALLMED_FIXTURE_LISTAS:'1'} });
  let browser;
  try {
    const servidor = await new Promise((resolve, reject) => {
      let texto = '';
      proc.stdout.on('data', bytes => { texto += bytes; const achado = texto.match(/JORNADA_URL=(http:\/\/127\.0\.0\.1:\d+)/); if (achado) resolve(achado[1]); });
      proc.stderr.on('data', bytes => fs.appendFileSync(path.join(saida,'fixture.log'), bytes));
      proc.once('error', reject); proc.once('exit', code => reject(new Error('Fixture saiu com ' + code)));
      setTimeout(() => reject(new Error('Fixture não iniciou')), 30000).unref();
    });
    const origem = servidor;
    const link = new URL((await (await fetch(servidor + '/fixture/link/1')).json()).url);
    const lista = rotas(link.pathname + link.search);
    browser = await chromium.launch({executablePath:process.env.CALLMED_CHROME_BIN, args:['--no-sandbox','--disable-dev-shm-usage']});
    for (const [id, perfil] of Object.entries(perfis)) {
      const contexto = await browser.newContext({locale:'pt-BR', ignoreHTTPSErrors:true, serviceWorkers:'block'});
      const page = await contexto.newPage();
      page.on('pageerror', e => erros.push({perfil,erro:e.name,rota:new URL(page.url()).pathname}));
      const login = await page.goto(origem+'/fixture/login/'+id);
      assert.equal(login.status(), 200);
      await page.goto(origem+'/');
      await page.locator('[data-modules-open]').first().click();
      const menu = page.locator('#modulesDialog');
      assert(await menu.isVisible());
      assert.equal(await menu.locator('.cm-menu-conteudo').evaluate(el=>getComputedStyle(el).gridTemplateColumns.trim().split(/\s+/).length), 1);
      const busca = menu.locator('input[type=search]');
      await busca.fill('nenhuma-funcao-assim');
      assert.equal(await menu.locator('.module-grid a:visible, .cm-menu-assistant:visible').count(), 0);
      await busca.fill('consulta');
      assert(await menu.locator('.module-grid a:visible').count() > 0);
      await page.keyboard.press('Escape');
      assert(!(await menu.isVisible()));
      acoes.push({perfil,teste:'Menu por função, busca com e sem resultados e fechamento com Escape'});
      for (const [nome,url] of lista) {
        const res = await page.goto(origem + url, {waitUntil:'domcontentloaded'});
        const destino = new URL(page.url()).pathname;
        const status = res.status();
        const restrita = destino.endsWith('/AccessDenied') || [401,403].includes(status) || (destino==='/acesso' && new URL(page.url()).searchParams.has('ReturnUrl'));
        const linha = {perfil,tela:nome,estado:restrita?'restrita':status===404?'recurso indisponível':'aberta',status};
        if (status === 404 && nome !== 'Jornada/TeleNaoEncontrada') erros.push({perfil, rota:nome, status});
        if (status >= 500) erros.push({perfil, rota:nome,status});
        if (!restrita && status === 200) {
          const repetidos = await page.evaluate(() => {
            const normalizar = u => u.pathname.toLowerCase().replace(/\/index\/?$/, '').replace(/\/$/, '').replace(/^\/home$/, '') + u.search;
            return [...document.querySelectorAll('a[href]')].filter(a => {
              const u = new URL(a.href, location.href);
              return a.getClientRects().length && !a.hasAttribute('download') && !a.target && !u.hash &&
                u.origin === location.origin && normalizar(u) === normalizar(location);
            }).map(a => a.getAttribute('aria-label') || a.textContent.trim().slice(0,50));
          });
          if (repetidos.length) erros.push({perfil, rota:nome, repetidos});
          const larguras = [];
          for (const width of [1440,390]) {
            await page.setViewportSize({width,height:900});
            if (await page.evaluate(()=>document.documentElement.scrollWidth > innerWidth + 2)) larguras.push(width);
          }
          if (larguras.length) erros.push({perfil, rota:nome, larguras});
        }
        registros.push(linha);
      }
      if (id === 'a' || id === 'f') {
        for (const [n,contagem] of [[1,10],[2,10],[3,6]]) {
          await page.goto(origem+'/Paciente?pagina='+n);
          assert.equal(await page.locator('tbody tr').count(),contagem);
        }
        await page.goto(origem+'/Paciente?busca=Cadastro%20exemplo%2022');
        assert.equal(await page.locator('tbody tr').count(),1);
        await page.goto(origem+'/Paciente/Details/1');
        assert.equal(await page.locator('#solicitacoes .cm21-patient-request-list > a').count(),10);
        await page.locator('#solicitacoes [rel=next]').click();
        assert.equal(new URL(page.url()).searchParams.get('solicitacoes'),'2');
        assert.equal(await page.locator('#solicitacoes .cm21-patient-request-list > a').count(),10);
        assert.equal(await page.locator('#espera .cm21-patient-request-list > div').count(),10);
        acoes.push({perfil,teste:'Lista com 26 pacientes em três páginas, busca e paginação independente da ficha'});
      }
      await contexto.close();
      console.log(perfil, lista.length);
    }
  } finally {
    fs.writeFileSync(path.join(saida,'perfis.json'),JSON.stringify({registros,acoes,erros},null,2));
    await browser?.close(); proc.kill();
  }
  assert.equal(erros.length,0,JSON.stringify(erros));
}
principal().catch(e=>{console.error(e);process.exitCode=1;});
