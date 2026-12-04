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
