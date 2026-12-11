(() => {
    'use strict';

    const initialize = root => {
        if (root.dataset.professionalPickerReady === 'true') return;
        root.dataset.professionalPickerReady = 'true';

        const search = root.querySelector('[data-professional-search]');
        const value = root.querySelector('[data-professional-value]');
        const results = root.querySelector('[data-professional-results]');
        const selected = root.querySelector('[data-professional-selected]');
        const selectedName = root.querySelector('[data-professional-name]');
        const selectedDetails = root.querySelector('[data-professional-details]');
        const status = root.querySelector('[data-professional-status]');
        const validation = root.querySelector('[data-professional-validation]');
        const change = root.querySelector('[data-professional-change]');
        if (!search || !value || !results || !selected || !status) return;

        let sequence = 0;
        let timer = 0;
        const close = () => { results.hidden = true; search.setAttribute('aria-expanded', 'false'); };
        const message = text => {
            results.replaceChildren();
            const node = document.createElement('div');
            node.className = 'cm-patient-result-message';
            node.textContent = text;
            results.append(node);
            results.hidden = false;
            search.setAttribute('aria-expanded', 'true');
        };
        const choose = item => {
            value.value = String(item.id);
            if (selectedName) selectedName.textContent = item.nome || 'Profissional';
            if (selectedDetails) selectedDetails.textContent = [item.especialidade, item.registro].filter(Boolean).join(' · ') || 'Profissional ativo';
            search.value = '';
            search.hidden = true;
            selected.hidden = false;
            close();
            status.textContent = 'Profissional selecionado.';
            if (validation) validation.textContent = '';
            value.dispatchEvent(new Event('change', { bubbles: true }));
            root.dispatchEvent(new CustomEvent('cm:professional-selected', { bubbles: true, detail: item }));
        };
        const runSearch = async () => {
            const term = search.value.trim();
            const current = ++sequence;
            results.replaceChildren();
            if (term.length < 2) { close(); status.textContent = 'Digite pelo menos 2 caracteres para pesquisar.'; return; }
            message('Buscando profissionais…');
            status.textContent = 'Pesquisando profissionais ativos…';
            try {
                const url = new URL(root.dataset.searchUrl || '/Disponibilidade/BuscarProfissionais', window.location.origin);
                url.searchParams.set('termo', term);
                const response = await fetch(url, { headers: { 'X-Requested-With': 'XMLHttpRequest' }, credentials: 'same-origin' });
                if (!response.ok) throw new Error('Falha na pesquisa');
                const items = await response.json();
                if (current !== sequence || search.value.trim() !== term) return;
                results.replaceChildren();
                if (!Array.isArray(items) || items.length === 0) { message('Nenhum profissional ativo encontrado. Confira o nome ou o registro.'); status.textContent = 'Nenhum resultado encontrado.'; return; }
                items.forEach(item => {
                    const option = document.createElement('button');
                    option.type = 'button';
                    option.className = 'cm-patient-result';
                    option.setAttribute('role', 'option');
                    option.setAttribute('aria-selected', 'false');
                    const name = document.createElement('strong');
                    name.textContent = item.nome || 'Profissional';
                    const details = document.createElement('small');
                    details.textContent = [item.especialidade, item.registro].filter(Boolean).join(' · ') || 'Profissional ativo';
                    option.append(name, details);
                    option.addEventListener('click', () => choose(item));
                    results.append(option);
                });
                results.hidden = false;
                search.setAttribute('aria-expanded', 'true');
                status.textContent = `${items.length} resultado(s). Selecione o profissional correto.`;
            } catch {
                if (current !== sequence) return;
                message('Não foi possível buscar agora. Tente novamente.');
                status.textContent = 'Falha na pesquisa de profissionais.';
            }
        };

        search.addEventListener('input', () => { window.clearTimeout(timer); timer = window.setTimeout(runSearch, 250); });
        search.addEventListener('keydown', event => {
            const options = [...results.querySelectorAll('button[role="option"]')];
            if (event.key === 'ArrowDown' && options.length) { event.preventDefault(); options[0].focus(); }
            else if (event.key === 'Escape') close();
            else if (event.key === 'Enter' && options.length === 1) { event.preventDefault(); options[0].click(); }
        });
        results.addEventListener('keydown', event => {
            const options = [...results.querySelectorAll('button[role="option"]')];
            const index = options.indexOf(document.activeElement);
            if (event.key === 'ArrowDown' && options.length) { event.preventDefault(); options[Math.min(index + 1, options.length - 1)].focus(); }
            else if (event.key === 'ArrowUp' && options.length) { event.preventDefault(); if (index <= 0) search.focus(); else options[index - 1].focus(); }
            else if (event.key === 'Escape') { close(); search.focus(); }
        });
        change?.addEventListener('click', () => {
            value.value = ''; selected.hidden = true; search.hidden = false; search.value = '';
            close(); results.replaceChildren();
            status.textContent = 'Digite nome, especialidade ou registro para localizar o profissional.';
            if (validation) validation.textContent = '';
            value.dispatchEvent(new Event('change', { bubbles: true }));
            search.focus();
        });
        document.addEventListener('click', event => { if (!root.contains(event.target)) close(); });
        root.closest('form')?.addEventListener('submit', event => {
            if (root.dataset.required === 'true' && !value.value) {
                event.preventDefault();
                if (validation) validation.textContent = 'Selecione um profissional para continuar.';
                status.textContent = 'Selecione um profissional para continuar.';
                search.hidden = false; selected.hidden = true; search.focus();
            }
        });
    };

    const boot = () => document.querySelectorAll('[data-cm-professional-picker]').forEach(initialize);
    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', boot, { once: true });
    else boot();
})();
