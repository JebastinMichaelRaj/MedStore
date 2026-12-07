document.addEventListener('click', e => {
  const c = e.target.closest('[data-confirm]');
  if (c && !confirm(c.dataset.confirm)) e.preventDefault();
  if (e.target.closest('[data-print]')) print();
});
