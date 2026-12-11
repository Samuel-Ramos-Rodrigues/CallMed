(() => {
    const tamanho = Number(document.body.dataset.porPagina);
    if (!Number.isInteger(tamanho) || tamanho < 1) return;

    document.querySelectorAll('[data-lista]').forEach(lista => {
        let pagina = 1;
        const barra = document.createElement('nav');
        barra.className = 'cm-list-pager';
        barra.setAttribute('aria-label', 'Páginas de ' + lista.dataset.lista);
        const estado = document.createElement('span');
        estado.setAttribute('role', 'status');
        function botao(rotulo, incremento) {
            const elemento = document.createElement('button');
            elemento.type = 'button';
            elemento.className = 'btn secondary';
            elemento.textContent = rotulo;
            elemento.addEventListener('click', () => { pagina += incremento; atualizar(); });
            return elemento;
        }
        const anterior = botao('Anterior', -1);
        const proxima = botao('Próxima', 1);
        barra.append(estado, anterior, proxima);
        const tabela = lista.closest('table');
        const referencia = tabela ? tabela.closest('.table-scroll,.table-wrap,.table-responsive,.access-table-wrap,.cm-table-scroll') || tabela : lista;
        referencia.before(barra);

        function atualizar() {
            const itens = [...lista.children].filter(el => !el.hidden && !el.matches('script,template,[data-lista-ignorar]'));
            const total = itens.length;
            const ultima = Math.max(1, Math.ceil(total / tamanho));
            pagina = Math.min(Math.max(pagina, 1), ultima);
            const inicio = (pagina - 1) * tamanho;
            itens.forEach((el, i) => el.toggleAttribute('data-fora-da-pagina', i < inicio || i >= inicio + tamanho));
            barra.hidden = total <= tamanho;
            estado.textContent = total ? (inicio + 1) + '–' + Math.min(total, inicio + tamanho) + ' de ' + total : '';
            anterior.disabled = pagina === 1;
            proxima.disabled = pagina === ultima;
        }
        new MutationObserver(mudancas => {
            const filtroMudou = mudancas.some(m => m.type === 'attributes' && m.target.parentElement === lista);
            if (filtroMudou) pagina = 1;
            if (filtroMudou || mudancas.some(m => m.type === 'childList' && m.target === lista)) atualizar();
        }).observe(lista, { childList: true, subtree: true, attributes: true, attributeFilter: ['hidden'] });
        atualizar();
    });
})();

/* Keep the selected section of a patient record in sync with direct and paginated links. */
(() => {
  const tabs = document.querySelector('.cm19-record-tabs');
  if (!tabs) return;
  function marcarSecao() {
    const destino = location.hash || '#dados';
    for (const link of tabs.querySelectorAll('a[href^="#"]')) {
      if (link.hash === destino) link.setAttribute('aria-current', 'location');
      else link.removeAttribute('aria-current');
    }
  }
  marcarSecao();
  window.addEventListener('hashchange', marcarSecao);
})();
