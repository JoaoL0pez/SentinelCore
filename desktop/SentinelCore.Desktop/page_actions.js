// Fixed UI intents only. Native state and checks are authoritative.
(() => {
  const bridge = window.chrome?.webview;
  if (!bridge) return;
  const catalogue = Object.freeze({refresh:'refresh',export:'export',network:'network',integrity:'integrity',maintenance:'maintenance',startup:'startup',repairs:'repairs',antivirus:'antivirus',advanced:'advanced',updates:'updates',
    'save-history':'saveHistory','open-history':'history',timing:'timing','auto-history':'autoHistory',
    'monitor-off':'monitor','monitor-5':'monitor','monitor-15':'monitor'});
  const minutes = Object.freeze({'monitor-off':0,'monitor-5':5,'monitor-15':15});
  const controls = [...document.querySelectorAll('button[data-native-action]')];
  for (const control of controls) {
    const intent = control.dataset.nativeAction;
    if (!Object.hasOwn(catalogue,intent)) continue;
    control.addEventListener('click', event => {
      if (!event.isTrusted || control.disabled || control.closest('[hidden]')) return;
      bridge.postMessage(intent);
    });
  }
  bridge.addEventListener('message', event => {
    const state = event.data;
    const valid = state && state.schema === 1 &&
      Object.values(catalogue).every(key => typeof state[key] === 'boolean') &&
      [0,5,15].includes(state.minutes) && ['off','active','failed'].includes(state.autoHistoryState);
    for (const control of controls) {
      const intent = control.dataset.nativeAction;
      control.disabled = !valid || !Object.hasOwn(catalogue,intent) || state[catalogue[intent]] !== true;
      if (Object.hasOwn(minutes,intent)) control.setAttribute('aria-pressed',String(Boolean(valid && state.minutes === minutes[intent])));
    }
    const historyStatus = document.getElementById('native-auto-history-status');
    historyStatus.textContent = !valid ? 'Estado indisponível' : state.autoHistoryState === 'active' ? 'Ativo nesta sessão · até 20 coletas' : state.autoHistoryState === 'failed' ? 'Salvamento interrompido · confira o arquivo antes de reativar' : 'Desligado';
    document.getElementById('storage-history-state').textContent = !valid ? 'Estado indisponível' : state.autoHistoryState === 'active' ? 'Ativo nesta sessão' : state.autoHistoryState === 'failed' ? 'Interrompido' : 'Desligado';
    for (const control of controls) if (control.dataset.nativeAction === 'auto-history')
      control.textContent = valid && state.autoHistoryState === 'active' ? 'Desativar salvamento automático' : 'Ativar salvamento automático…';
    const status = document.getElementById('native-monitor-status');
    status.textContent = !valid ? 'Estado indisponível' : state.minutes === 0 ? 'Desligado' : `A cada ${state.minutes} minutos após a coleta · somente com janela ativa`;
  });
})();
