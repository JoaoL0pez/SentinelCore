// DESK-10B: isolated, cosmetic-only preferences. Never an authority source.
(() => {
  if (location.href !== 'https://sentinelcore.invalid/index.html' || !window.chrome?.webview) return;
  const key = 'sentinelcore.visual.v1';
  const root = document.documentElement;
  const status = document.getElementById('visual-preferences-status');
  const save = document.getElementById('visual-preferences-save');
  const reset = document.getElementById('visual-preferences-reset');
  const defaults = Object.freeze({schema:1,theme:'dark',effects:'full'});
  const valid = p => p && p.schema === 1 && ['dark','light'].includes(p.theme) && ['full','balanced','static'].includes(p.effects);
  const encode = p => JSON.stringify({schema:1,theme:p.theme,effects:p.effects});
  function decode(raw) {
    if (typeof raw !== 'string' || raw.length > 128) return null;
    try { const p = JSON.parse(raw); return valid(p) && raw === encode(p) ? p : null; }
    catch { return null; }
  }
  function apply(p) {
    root.dataset.theme = p.theme;
    root.dataset.effects = p.effects;
    for (const choice of document.querySelectorAll('input[name="theme"]')) choice.checked = choice.value === p.theme;
    for (const choice of document.querySelectorAll('input[name="effects"]')) choice.checked = choice.value === p.effects;
    document.getElementById('theme-status').textContent = themeNames[p.theme] + ' \u00b7 prefer\u00eancia nesta sess\u00e3o.';
    updateEffectsStatus();
  }
  try {
    const raw = localStorage.getItem(key);
    const p = decode(raw);
    if (p) { apply(p); status.textContent = 'Prefer\u00eancias visuais restauradas.'; }
    else if (raw !== null) status.textContent = 'Prefer\u00eancias inv\u00e1lidas: padr\u00f5es mantidos. Salve ou restaure explicitamente.';
    else status.textContent = 'Nenhuma prefer\u00eancia visual salva.';
  } catch { status.textContent = 'Armazenamento visual indispon\u00edvel; padr\u00f5es mantidos.'; }
  save.disabled = false; reset.disabled = false;
  for (const choice of document.querySelectorAll('input[name="theme"],input[name="effects"]')) {
    choice.addEventListener('change', () => { if (choice.checked) status.textContent = 'Apar\u00eancia alterada nesta sess\u00e3o. Salve para a pr\u00f3xima abertura.'; });
  }
  save.addEventListener('click', event => {
    if (!event.isTrusted || save.disabled || save.closest('[hidden]')) return;
    const p = {schema:1,theme:root.dataset.theme,effects:root.dataset.effects};
    if (!valid(p)) { status.textContent = 'Prefer\u00eancias inv\u00e1lidas; nada salvo.'; return; }
    try {
      const raw = encode(p);
      localStorage.setItem(key,raw);
      if (localStorage.getItem(key) !== raw) throw new Error('verification');
      status.textContent = 'Prefer\u00eancias visuais salvas no perfil local.';
    } catch { status.textContent = 'N\u00e3o foi poss\u00edvel confirmar o salvamento visual.'; }
  });
  reset.addEventListener('click', event => {
    if (!event.isTrusted || reset.disabled || reset.closest('[hidden]')) return;
    apply(defaults);
    try {
      localStorage.removeItem(key);
      if (localStorage.getItem(key) !== null) throw new Error('verification');
      status.textContent = 'Padr\u00f5es restaurados; prefer\u00eancias salvas removidas.';
    } catch { status.textContent = 'Padr\u00f5es nesta sess\u00e3o; remo\u00e7\u00e3o das prefer\u00eancias n\u00e3o confirmada.'; }
  });
})();
