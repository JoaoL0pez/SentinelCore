// DESK-03A: host pushes one typed local snapshot. No page-to-host commands.
let localSnapshot = null, localFailed = false, localFailure = null, localDiagnosis = null;
let localEnvironment = null, environmentFinished = false;
let localSecurity = null, securityFinished = false;
let localNetwork = null, networkFinished = false;
window.setDesktopNetwork = function(result) {
  localNetwork = result;
  networkFinished = true;
  if (S.pag === 'diagnostico') render();
};
window.setDesktopSecurity = function(result) {
  localSecurity = result;
  securityFinished = true;
  if (S.pag === 'diagnostico') render();
};
window.setDesktopEnvironment = function(result) {
  localEnvironment = result;
  environmentFinished = true;
  if (S.pag === 'diagnostico') render();
};
window.setDesktopSnapshot = function(snapshot, failure, diagnosis) {
  localDiagnosis = diagnosis;
  localSnapshot = snapshot;
  localFailed = snapshot === null;
  localFailure = failure;
  atualizarStatus();
};
function atualizarStatus(){
  const s = localSnapshot;
  $('tpPc').textContent = s ? s.Estacao : 'Coleta local';
  $('tpUser').textContent = s ? [s.Usuario,s.Modelo].filter(Boolean).join(' · ') : '';
  const incomplete = s && [s.Windows,s.Build,s.Modelo,s.Usuario,s.Dominio,s.BootUtc,s.CpuPct,s.RamPct,s.DiscoPctLivre].some(v => v == null || v === '');
  $('tpLive').className = 'pill ' + (s && !incomplete ? 'p-ok' : 'p-warn');
  $('tpLive').textContent = s ? (incomplete ? 'Amostra parcial' : 'Amostra real') : localFailed ? 'Leitura indisponível' : 'Coletando';
  $('tpSaude').textContent = 'Diagnóstico básico · sem índice global';
  $('rodape').textContent = 'SentinelCore · DESK-03E';
  if (S.pag === 'visao' || S.pag === 'diagnostico') render();
}
function pgVisao(){
  const s = localSnapshot;
  if (!s) return `<div class="head"><h1>Visão geral</h1></div><div class="card vazio">${localFailed ? (localFailure === 'timeout' ? 'Tempo limite da coleta WMI excedido. Reabra o aplicativo para tentar novamente.' : 'Não foi possível concluir a coleta local. Reabra o aplicativo; se persistir, verifique a disponibilidade do WMI.') : 'Coletando informações locais…'}</div>`;
  const pct = v => v == null ? 'Desconhecido' : esc(v) + '%';
  const gib = v => v == null ? 'Desconhecido' : esc((v/1073741824).toFixed(1)) + ' GiB';
  const txt = v => esc(v || 'Desconhecido');
  const date = v => v ? esc(new Date(v).toLocaleString('pt-BR')) : 'Desconhecido';
  const hours = s.BootUtc ? Math.max(0,Math.floor((Date.parse(s.ColetaUtc)-Date.parse(s.BootUtc))/3600000)) : null;
  return `<div class="head"><div><h1>Estação ${txt(s.Estacao)}</h1><p>Coleta real de leitura · ${date(s.ColetaUtc)} · reabra para atualizar</p></div></div>
  <div class="g4">
    <div class="card kpi"><div class="lab">CPU</div><div class="val">${pct(s.CpuPct)}</div><div class="sub">Uso na amostra</div></div>
    <div class="card kpi"><div class="lab">RAM em uso</div><div class="val">${pct(s.RamPct)}</div><div class="sub">Total: ${gib(s.RamTotal)}</div></div>
    <div class="card kpi"><div class="lab">Disco do sistema livre</div><div class="val">${pct(s.DiscoPctLivre)}</div><div class="sub">Total: ${gib(s.DiscoTotal)}</div></div>
    <div class="card kpi"><div class="lab">Tempo ligado</div><div class="val">${hours == null ? 'Desconhecido' : esc(hours) + ' h'}</div><div class="sub">Boot: ${date(s.BootUtc)}</div></div>
  </div><div class="card mt"><h3>Identificação real</h3><table class="tbl"><tr><td>Windows</td><td>${txt(s.Windows)} · build ${txt(s.Build)}</td></tr><tr><td>Modelo</td><td>${txt(s.Modelo)}</td></tr><tr><td>Domínio/grupo</td><td>${txt(s.Dominio)}</td></tr><tr><td>Usuário</td><td>${txt(s.Usuario)}</td></tr></table></div>
  <div class="banner a-info mt">Consulte o diagnóstico básico para avaliar CPU, RAM e disco desta amostra. Os outros módulos são simulados ou indisponíveis. Sem índice global, relatório ou alterações de configuração.</div>`;
}

function pgDesktopDiagnosis(){
  const d = localDiagnosis;
  if (!d) return `<div class="head"><h1>Diagnóstico básico</h1></div><div class="card vazio">${localFailed ? 'Diagnóstico indisponível: coleta local não concluída.' : 'Aguardando a coleta local…'}</div>${pgEnvironment()}${pgSecurity()}${pgNetwork()}`;
  const states = {saudavel:['Sem alerta','t-ok'],elevado:['Elevado (sem alerta)','t-elevado'],atencao:['Atenção','t-aviso'],critico:['Crítico','t-erro'],desconhecido:['Desconhecido','t-aviso']};
  const coverage = {completa:'3 regras verificadas',parcial:'Coleta parcial — existem regras desconhecidas',indisponivel:'Nenhuma regra pôde ser verificada'};
  return `<div class="head"><div><h1>Diagnóstico básico real</h1><p>Amostra de ${esc(new Date(d.ColetaUtc).toLocaleString('pt-BR'))} · reabra para atualizar</p></div></div>
  <div class="banner a-info">${esc(coverage[d.Cobertura] || 'Cobertura desconhecida')} · Sem índice global. Estas três regras não avaliam segurança, rede, eventos ou saúde integral.</div>
  <div class="card mt"><table class="tbl"><thead><tr><th>Regra</th><th>Medição</th><th>Estado</th><th>Orientação</th></tr></thead><tbody>${d.Itens.map(i => {
    const st = states[i.Estado] || states.desconhecido;
    return `<tr><td>${esc(i.Titulo)}<small> · ${esc(i.Id)}</small></td><td>${i.Valor == null ? 'Desconhecido' : esc(i.Valor)+' '+esc(i.Unidade)}</td><td><span class="tag ${st[1]}">${st[0]}</span></td><td>${esc(i.Orientacao)}</td></tr>`;
  }).join('')}</tbody></table></div><div class="banner a-info mt">Somente leitura. Nenhuma correção foi executada.</div>${pgEnvironment()}${pgSecurity()}${pgNetwork()}`;
}

function pgEnvironment(){
  const d = localEnvironment;
  if (!d) return `<div class="card mt"><h3>Ambiente Windows</h3><p>${environmentFinished ? 'Coleta de ambiente indisponível; nenhuma condição confirmada.' : 'Aguardando coleta de ambiente…'}</p></div>`;
  const states = {saudavel:['Sem alerta','t-ok'],atencao:['Atenção','t-aviso'],desconhecido:['Desconhecido','t-aviso']};
  const coverage = {completa:'5 regras verificadas',parcial:'Coleta parcial — existem regras desconhecidas',indisponivel:'Nenhuma regra pôde ser verificada'};
  return `<div class="card mt"><h3>Ambiente Windows — leitura real</h3><p>${esc(new Date(d.ColetaUtc).toLocaleString('pt-BR'))} · ${esc(coverage[d.Cobertura] || 'Cobertura desconhecida')}</p>
  <table class="tbl"><thead><tr><th>Regra</th><th>Medição</th><th>Estado</th><th>Orientação</th></tr></thead><tbody>${d.Itens.map(i => {
    const st = states[i.Estado] || states.desconhecido;
    return `<tr><td>${esc(i.Titulo)}<small> · ${esc(i.Id)}</small></td><td>${i.Valor == null ? 'Desconhecido' : esc(i.Valor)}</td><td><span class="tag ${st[1]}">${st[0]}</span></td><td>${esc(i.Orientacao)}</td></tr>`;
  }).join('')}</tbody></table><div class="banner a-info mt">Sem teste de internet, gateway ou DNS, sem avaliação integral de segurança e sem alterações.</div></div>`;
}

function pgSecurity(){
  const d = localSecurity;
  if (!d) return `<div class="card mt"><h3>Proteções do Windows</h3><p>${securityFinished ? 'Coleta de segurança indisponível; nenhuma condição confirmada.' : 'Aguardando coleta de segurança…'}</p></div>`;
  const states = {saudavel:['Sem alerta','t-ok'],atencao:['Atenção','t-aviso'],desconhecido:['Desconhecido','t-aviso']};
  const coverage = {completa:'3 regras verificadas',parcial:'Coleta parcial — existem regras desconhecidas',indisponivel:'Nenhuma regra pôde ser verificada'};
  return `<div class="card mt"><h3>Proteções do Windows — leitura real</h3><p>${esc(new Date(d.ColetaUtc).toLocaleString('pt-BR'))} · ${esc(coverage[d.Cobertura] || 'Cobertura desconhecida')}</p>
  <table class="tbl"><thead><tr><th>Regra</th><th>Medição</th><th>Estado</th><th>Orientação</th></tr></thead><tbody>${d.Itens.map(i => {
    const st = states[i.Estado] || states.desconhecido;
    return `<tr><td>${esc(i.Titulo)}<small> · ${esc(i.Id)}</small></td><td>${i.Valor == null ? 'Desconhecido' : esc(i.Valor)}</td><td><span class="tag ${st[1]}">${st[0]}</span></td><td>${esc(i.Orientacao)}</td></tr>`;
  }).join('')}</tbody></table><div class="banner a-info mt">Estado informado pela Central de Segurança e proteção do volume do sistema; não avalia todos os perfis do firewall, outros volumes ou proteção integral. Nenhuma alteração.</div></div>`;
}

function pgNetwork(){
  const d = localNetwork;
  if (!d) return `<div class="card mt"><h3>Configuração de rede e DNS</h3><p>${networkFinished ? 'Coleta de rede indisponível; nenhuma condição confirmada.' : 'Aguardando coleta de rede…'}</p></div>`;
  const states = {saudavel:['Presença confirmada','t-ok'],atencao:['Atenção','t-aviso'],desconhecido:['Desconhecido','t-aviso']};
  const coverage = {completa:'3 regras verificadas',parcial:'Coleta parcial — existem regras desconhecidas',indisponivel:'Nenhuma regra pôde ser verificada'};
  return `<div class="card mt"><h3>Configuração de rede e DNS — leitura real</h3><p>${esc(new Date(d.ColetaUtc).toLocaleString('pt-BR'))} · ${esc(coverage[d.Cobertura] || 'Cobertura desconhecida')}</p>
  <table class="tbl"><thead><tr><th>Regra</th><th>Medição</th><th>Estado</th><th>Orientação</th></tr></thead><tbody>${d.Itens.map(i => {
    const st = states[i.Estado] || states.desconhecido;
    return `<tr><td>${esc(i.Titulo)}<small> · ${esc(i.Id)}</small></td><td>${i.Valor == null ? 'Desconhecido' : esc(i.Valor)}</td><td><span class="tag ${st[1]}">${st[0]}</span></td><td>${esc(i.Orientacao)}</td></tr>`;
  }).join('')}</tbody></table><div class="banner a-info mt">Presença por regra em alguma interface ativa; as regras podem corresponder a interfaces diferentes. Sem ping, resolução DNS, teste de internet ou alterações. IPv6 exclusivo pode ser intencional.</div></div>`;
}
