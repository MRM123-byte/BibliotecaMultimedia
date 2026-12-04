document.querySelectorAll('input[type="password"]').forEach(input => {
    const wrapper = document.createElement('div');
    wrapper.className = 'password-field';
    input.before(wrapper);
    wrapper.append(input);
    const button = document.createElement('button');
    button.type = 'button';
    button.className = 'password-toggle';
    button.setAttribute('aria-controls', input.id);
    button.innerHTML = '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" aria-hidden="true"><path d="M2 12s3.5-7 10-7 10 7 10 7-3.5 7-10 7S2 12 2 12Z"/><circle cx="12" cy="12" r="3"/><path class="eye-slash" d="m3 3 18 18"/></svg>';
    const update = visible => {
        input.type = visible ? 'text' : 'password';
        button.setAttribute('aria-label', visible ? 'Ocultar contraseña' : 'Mostrar contraseña');
        button.setAttribute('aria-pressed', String(visible));
        button.title = visible ? 'Ocultar contraseña' : 'Mostrar contraseña';
    };
    update(false);
    button.addEventListener('click', () => update(input.type === 'password'));
    input.form?.addEventListener('submit', () => update(false));
    window.addEventListener('pagehide', () => update(false));
    wrapper.append(button);
});
document.querySelectorAll('form[data-confirm]').forEach(form => {
    form.addEventListener('submit', event => {
        if (!window.confirm(form.dataset.confirm)) event.preventDefault();
    });
});
document.querySelectorAll('.poster img').forEach(image => {
    const mark = () => image.parentElement.classList.add('image-loaded');
    if (image.complete && image.naturalWidth > 0) mark();
    image.addEventListener('load', mark);
    image.addEventListener('error', () => image.remove());
});

document.querySelectorAll('form[data-unsaved]').forEach(form => {
    const snapshot = () => JSON.stringify(Array.from(new FormData(form).entries()));
    const initial = snapshot();
    let listening = false;
    const warn = event => {
        event.preventDefault();
        event.returnValue = '';
    };
    const update = () => {
        const dirty = snapshot() !== initial;
        if (dirty && !listening) window.addEventListener('beforeunload', warn);
        if (!dirty && listening) window.removeEventListener('beforeunload', warn);
        listening = dirty;
    };
    form.addEventListener('input', update);
    form.addEventListener('change', update);
    form.addEventListener('submit', () => {
        window.removeEventListener('beforeunload', warn);
        listening = false;
    });
    window.addEventListener('pageshow', update);
});

const confirmation = document.querySelector('form[action="/cuenta/registro"] #Confirmacion');
if (confirmation) {
    const password = document.getElementById('Password');
    const validate = () => confirmation.setCustomValidity(confirmation.value && confirmation.value !== password.value ? 'Las contraseñas no coinciden.' : '');
    password.addEventListener('input', validate);
    confirmation.addEventListener('input', validate);
}

const categoryMenu = document.getElementById('category-menu');
if (categoryMenu) {
    let opener;
    document.querySelectorAll('[data-open-menu]').forEach(button => button.addEventListener('click', () => {
        opener = button;
        categoryMenu.showModal();
        document.body.classList.add('drawer-open');
        document.querySelectorAll('[data-open-menu]').forEach(control => control.setAttribute('aria-expanded', 'true'));
    }));
    categoryMenu.querySelector('[data-close-menu]').addEventListener('click', () => categoryMenu.close());
    categoryMenu.addEventListener('click', event => {
        const rect = categoryMenu.getBoundingClientRect();
        if (event.target === categoryMenu && (event.clientX < rect.left || event.clientX > rect.right || event.clientY < rect.top || event.clientY > rect.bottom)) categoryMenu.close();
    });
    categoryMenu.addEventListener('close', () => {
        document.body.classList.remove('drawer-open');
        document.querySelectorAll('[data-open-menu]').forEach(control => control.setAttribute('aria-expanded', 'false'));
        opener?.focus();
    });
}
