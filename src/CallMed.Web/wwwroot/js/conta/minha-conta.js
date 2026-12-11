(() => {
    const page = document.querySelector('[data-account-page]');
    if (!page) return;
    const tabs = [...page.querySelectorAll('[data-account-tab]')];
    const panels = [...page.querySelectorAll('[data-account-panel]')];
    const activate = (name, focus = false) => {
        if (!tabs.some(t => t.dataset.accountTab === name)) name = 'dados';
        tabs.forEach(t => {
            const selected = t.dataset.accountTab === name;
            t.setAttribute('role', 'tab'); t.setAttribute('aria-selected', String(selected)); t.classList.toggle('active', selected); t.tabIndex = selected ? 0 : -1;
            t.setAttribute('aria-controls', 'conta-' + t.dataset.accountTab);
            t.id = 'conta-tab-' + t.dataset.accountTab;
            if (selected && focus) t.focus();
        });
        panels.forEach(p => { p.hidden = p.dataset.accountPanel !== name; p.setAttribute('role','tabpanel'); p.setAttribute('aria-labelledby', 'conta-tab-' + p.dataset.accountPanel); });
    };
    page.querySelector('.cm-account-tabs')?.setAttribute('role', 'tablist');
    tabs.forEach((tab, index) => {
        tab.addEventListener('click', event => { event.preventDefault(); activate(tab.dataset.accountTab); history.replaceState(null,'','#' + tab.dataset.accountTab); });
        tab.addEventListener('keydown', event => {
            let next;
            if (event.key === 'ArrowRight') next = (index + 1) % tabs.length;
            if (event.key === 'ArrowLeft') next = (index + tabs.length - 1) % tabs.length;
            if (event.key === 'Home') next = 0;
            if (event.key === 'End') next = tabs.length - 1;
            if (next !== undefined) { event.preventDefault(); activate(tabs[next].dataset.accountTab, true); }
        });
    });
    const known = ['dados','seguranca','preferencias'];
    const requested = new URLSearchParams(location.search).get('aba') || location.hash.slice(1).replace(/^conta-/, '');
    activate(known.includes(requested) ? requested : page.dataset.aba);
    const dataForm = page.querySelector('[data-account-data]');
    const email = dataForm?.querySelector('[name="Dados.Email"]');
    const emailPassword = dataForm?.querySelector('[data-account-email-password]');
    const updateEmail = () => { if (emailPassword) emailPassword.hidden = (email?.value.trim().toLowerCase() || '') === (dataForm.dataset.emailAtual || '').toLowerCase(); };
    email?.addEventListener('input', updateEmail); updateEmail();
    // Formata a visualização de telefones brasileiros sem mudar o número internacional armazenado.
    const phone = dataForm?.querySelector('[name="Dados.Telefone"]');
    if (phone) {
        const maskPhone = () => {
            const raw = phone.value.trim();
            let digits = raw.replace(/\D/g, '');
            const international = digits.startsWith('55') && digits.length >= 12;
            if (international) digits = digits.slice(2);
            if (digits.length !== 10 && digits.length !== 11) return;
            const ddd = digits.slice(0, 2);
            const middle = digits.slice(2, digits.length === 11 ? 7 : 6);
            const tail = digits.slice(-4);
            phone.value = `${international ? '+55 ' : ''}(${ddd}) ${middle}-${tail}`;
        };
        maskPhone();
        phone.addEventListener('blur', maskPhone);
    }
    const insurance = page.querySelector('[name="Dados.TemConvenio"]');
    const updateInsurance = () => { const fields = page.querySelector('[data-account-insurance]'); if (fields) fields.hidden = !insurance?.checked; };
    insurance?.addEventListener('change', updateInsurance); updateInsurance();
    const theme = page.querySelector('[data-account-theme]');
    if (theme) { theme.value = window.CallMedTheme?.get() || document.documentElement.dataset.themePreference || 'light'; theme.addEventListener('change', () => window.CallMedTheme?.set(theme.value)); }
    const keys = {large:'callmed-a11y-large-text',contrast:'callmed-a11y-high-contrast',motion:'callmed-a11y-reduced-motion',simple:'callmed-a11y-simple-mode'};
    page.querySelectorAll('[data-account-a11y]').forEach(input => {
        try { input.checked = localStorage.getItem(keys[input.dataset.accountA11y]) === '1'; } catch {}
        input.addEventListener('change', () => {
            let atual = false; try { atual = localStorage.getItem(keys[input.dataset.accountA11y]) === '1'; } catch {}
            if (atual !== input.checked) document.querySelector('[data-a11y-toggle="' + input.dataset.accountA11y + '"]')?.click();
        });
    });
    const noticeChannels = [...page.querySelectorAll('[data-account-notice-channel]')];
    const preferredChannel = page.querySelector('[data-account-preferred-channel]');
    const noticeStatus = page.querySelector('[data-account-notice-status]');
    const updateNoticeChannels = () => {
        if (!preferredChannel || !noticeChannels.length) return;
        const enabled = noticeChannels.filter(input => input.checked).map(input => input.dataset.accountNoticeChannel);
        [...preferredChannel.options].forEach(option => { option.disabled = !enabled.includes(option.value); });
        if (enabled.length) {
            if (!enabled.includes(preferredChannel.value)) preferredChannel.value = enabled[0];
            preferredChannel.disabled = false;
            if (noticeStatus) noticeStatus.textContent = 'Avisos automáticos ativos pelos canais selecionados.';
        } else {
            preferredChannel.disabled = true;
            if (noticeStatus) noticeStatus.textContent = 'Todos os canais estão desativados. Os avisos automáticos ficarão pausados até você ativar pelo menos um.';
        }
    };
    noticeChannels.forEach(input => input.addEventListener('change', updateNoticeChannels));
    updateNoticeChannels();
    window.addEventListener('callmed:theme-changed', event => { if (theme) theme.value = event.detail.preference; });
    const file = page.querySelector('#conta-foto'); const status = page.querySelector('#conta-foto-status');
    const savePhoto = page.querySelector('[data-account-photo] button[type="submit"]');
    if (savePhoto) savePhoto.disabled = true;
    const choosePhoto = page.querySelector('[data-account-choose-file]');
    if (choosePhoto && file) {
        choosePhoto.hidden = false;
        file.classList.add('sr-only');
        file.tabIndex = -1;
        choosePhoto.addEventListener('click', () => file.click());
    }
    let previewUrl;
    const photoPreview = page.querySelector('[data-account-photo-preview]');
    const savedPhoto = photoPreview?.getAttribute('src') || '';
    const photoInitials = page.querySelector('[data-account-photo-initials]');
    const restorePhoto = () => {
        if (previewUrl) { URL.revokeObjectURL(previewUrl); previewUrl = undefined; }
        if (photoPreview) {
            if (savedPhoto) photoPreview.src = savedPhoto; else photoPreview.removeAttribute('src');
            photoPreview.hidden = !savedPhoto;
        }
        if (photoInitials) photoInitials.hidden = !!savedPhoto;
    };
    page.querySelector('[data-account-change-photo]')?.addEventListener('click', () => {
        activate('dados');
        file?.scrollIntoView({block:'center', behavior:matchMedia('(prefers-reduced-motion: reduce)').matches ? 'instant' : 'smooth'});
        file?.focus({preventScroll:true});
        file?.click();
    });
    file?.addEventListener('change', () => {
        const selected = file.files?.[0]; file.setCustomValidity('');
        if (savePhoto) savePhoto.disabled = true;
        if (!selected) { restorePhoto(); if (status) status.textContent = ''; return; }
        if (selected.size > 2 * 1024 * 1024 || !['image/jpeg','image/png'].includes(selected.type)) file.setCustomValidity('Escolha uma foto JPG ou PNG de até 2 MB.');
        if (status) status.textContent = file.validationMessage || 'Foto selecionada. Use Salvar foto para confirmar.';
        if (file.validationMessage) { restorePhoto(); return; }
        if (savePhoto) savePhoto.disabled = false;
        const preview = photoPreview;
        if (preview) {
            if (previewUrl) URL.revokeObjectURL(previewUrl);
            previewUrl = URL.createObjectURL(selected);
            preview.src = previewUrl; preview.hidden = false;
            const initials = page.querySelector('[data-account-photo-initials]');
            if (initials) initials.hidden = true;
        }
    });
    window.addEventListener('pagehide', () => { if (previewUrl) URL.revokeObjectURL(previewUrl); });
})();
