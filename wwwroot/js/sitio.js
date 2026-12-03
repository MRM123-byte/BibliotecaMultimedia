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
