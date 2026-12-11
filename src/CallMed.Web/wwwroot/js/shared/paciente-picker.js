(() => {
    'use strict';

    const endpointDefault = '/Consulta/BuscarPacientes';
    const displayDetails = item => [item.telefone, item.email, item.nascimento ? new Date(`${item.nascimento}T12:00:00`).toLocaleDateString('pt-BR') : '']
        .filter(Boolean).join(' · ') || 'Cadastro ativo';

    const initialize = root => {
        if (root.dataset.patientPickerReady === 'true') return;
        root.dataset.patientPickerReady = 'true';

        const search = root.querySelector('[data-patient-search]');
        const value = root.querySelector('[data-patient-value]');
        const results = root.querySelector('[data-patient-results]');
        const selected = root.querySelector('[data-patient-selected]');
        const selectedName = root.querySelector('[data-patient-name]');
        const selectedDetails = root.querySelector('[data-patient-details]');
        const status = root.querySelector('[data-patient-status]');
        const validation = root.querySelector('[data-patient-validation]');
        const change = root.querySelector('[data-patient-change]');
        if (!search || !value || !results || !selected || !status) return;

        let sequence = 0;
        let timer = 0;
        const close = () => {
            results.hidden = true;
            search.setAttribute('aria-expanded', 'false');
        };
        const showMessage = message => {
            results.replaceChildren();
            const node = document.createElement('div');
            node.className = 'cm-patient-result-message';
            node.textContent = message;
            results.append(node);
            results.hidden = false;
            search.setAttribute('aria-expanded', 'true');
        };
        const choose = item => {
            value.value = String(item.id);
            if (selectedName) selectedName.textContent = item.nome || 'Paciente';
            if (selectedDetails) selectedDetails.textContent = displayDetails(item);
            selected.dataset.email = item.email || '';
            selected.dataset.phone = item.telefone || '';
            selected.dataset.web = item.possuiContaWeb ? 'true' : 'false';
            search.value = '';
            search.hidden = true;
            selected.hidden = false;
            close();
            status.textContent = 'Paciente selecionado.';
            if (validation) validation.textContent = '';
            value.dispatchEvent(new Event('change', { bubbles: true }));
            root.dispatchEvent(new CustomEvent('cm:patient-selected', { bubbles: true, detail: item }));
        };

        const runSearch = async () => {
            const term = search.value.trim();
            const current = ++sequence;
            results.replaceChildren();
            if (term.length < 2) {
                close();
                status.textContent = 'Digite pelo menos 2 caracteres para pesquisar.';
                return;
            }
            showMessage('Buscando pacientes…');
            status.textContent = 'Pesquisando cadastros ativos…';
            try {
                const url = new URL(root.dataset.searchUrl || endpointDefault, window.location.origin);
                url.searchParams.set('termo', term);
                const response = await fetch(url, { headers: { 'X-Requested-With': 'XMLHttpRequest' }, credentials: 'same-origin' });
                if (!response.ok) throw new Error('Falha na pesquisa');
                const items = await response.json();
                if (current !== sequence || search.value.trim() !== term) return;
                results.replaceChildren();
                if (!Array.isArray(items) || items.length === 0) {
                    showMessage('Nenhum paciente ativo encontrado. Confira os dados ou cadastre o paciente.');
                    status.textContent = 'Nenhum resultado encontrado.';
                    return;
                }
                items.forEach(item => {
                    const option = document.createElement('button');
                    option.type = 'button';
                    option.className = 'cm-patient-result';
                    option.setAttribute('role', 'option');
                    option.setAttribute('aria-selected', 'false');
                    const name = document.createElement('strong');
                    name.textContent = item.nome || 'Paciente';
                    const details = document.createElement('small');
                    details.textContent = displayDetails(item);
                    option.append(name, details);
                    option.addEventListener('click', () => choose(item));
                    results.append(option);
                });
                results.hidden = false;
                search.setAttribute('aria-expanded', 'true');
                status.textContent = `${items.length} resultado(s). Selecione o paciente correto.`;
            } catch {
                if (current !== sequence) return;
                showMessage('Não foi possível buscar agora. Tente novamente.');
                status.textContent = 'Falha na pesquisa de pacientes.';
            }
        };

        search.addEventListener('input', () => {
            window.clearTimeout(timer);
            timer = window.setTimeout(runSearch, 250);
        });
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
            value.value = '';
            selected.hidden = true;
            search.hidden = false;
            search.value = '';
            close();
            results.replaceChildren();
            status.textContent = 'Digite nome, CPF, telefone ou e-mail para localizar o cadastro.';
            if (validation) validation.textContent = '';
            value.dispatchEvent(new Event('change', { bubbles: true }));
            search.focus();
        });
        document.addEventListener('click', event => { if (!root.contains(event.target)) close(); });
        root.closest('form')?.addEventListener('submit', event => {
            if (root.dataset.required === 'true' && !value.value) {
                event.preventDefault();
                if (validation) validation.textContent = 'Selecione um paciente para continuar.';
                status.textContent = 'Selecione um paciente para continuar.';
                search.hidden = false;
                selected.hidden = true;
                search.focus();
            }
        });
    };

    const boot = () => document.querySelectorAll('[data-cm-patient-picker]').forEach(initialize);
    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', boot, { once: true });
    else boot();
})();
