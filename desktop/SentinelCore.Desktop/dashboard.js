// Local navigation, filters and read-only triage. No network or page-to-host bridge in this script.
const pages = Object.freeze({dashboard:['Dashboard','Como está seu PC'],diagnostico:['Diagnóstico','Verifique e escolha o que corrigir'],seguranca:['Segurança','Proteção e verificação de arquivos'],solucoes:['Soluções rápidas','Limpar, otimizar e reparar'],historico:['Histórico','Suas verificações anteriores'],configuracoes:['Configurações','Tema e preferências']});
const buttons = document.querySelectorAll('nav button[data-page]');
for (const button of buttons) button.addEventListener('click', () => {
  const page = button.dataset.page;
  if (!Object.hasOwn(pages,page)) return;
  for (const other of buttons) other.removeAttribute('aria-current');
  button.setAttribute('aria-current','page');
  document.getElementById('page-title').textContent = pages[page][0];
  document.getElementById('page-subtitle').textContent = pages[page][1];
  for (const key of Object.keys(pages)) document.getElementById(key).hidden = key !== page;
});
// Navigation shortcuts only. Native actions use the separate fixed-intent bridge.
for (const shortcut of document.querySelectorAll('button[data-local-page]')) {
  shortcut.addEventListener('click', () => {
    const target = shortcut.dataset.localPage;
    if (target !== 'seguranca' && target !== 'diagnostico') return;
    const navigation = [...buttons].find(button => button.dataset.page === target);
    if (navigation) { navigation.click(); navigation.focus(); }
  });
}
const filterLabels = Object.freeze({tools:'soluções exibidas'});
for (const group of document.querySelectorAll('[data-filter-group]')) {
  const key = group.dataset.filterGroup;
  if (!Object.hasOwn(filterLabels,key)) continue;
  const choices = group.querySelectorAll('button[data-filter]');
  const items = document.getElementById(key+'-list').querySelectorAll('[data-category]');
  for (const choice of choices) choice.addEventListener('click', () => {
    for (const other of choices) other.setAttribute('aria-pressed',String(other===choice));
    let count=0;
    for (const item of items) {item.hidden=choice.dataset.filter!=='Todos' && item.dataset.category!==choice.dataset.filter; if (!item.hidden) count++;}
    document.getElementById(key+'-count').textContent=count+' '+filterLabels[key];
  });
}

// Visual preferences only; no OS integration. Respect reduced motion and hidden tabs.
const motionPreference = matchMedia('(prefers-reduced-motion: reduce)');
const effectNames = Object.freeze({full:'Completo',balanced:'Equilibrado',static:'Desempenho'});
function updateEffectsStatus() {
  const mode = document.documentElement.dataset.effects;
  document.getElementById('effects-status').textContent = effectNames[mode] + (motionPreference.matches ? ' · movimento reduzido pelo sistema.' : ' · preferência nesta sessão.');
}
for (const choice of document.querySelectorAll('input[name="effects"]')) {
  choice.addEventListener('change', () => {
    if (choice.checked && Object.hasOwn(effectNames,choice.value)) {
      document.documentElement.dataset.effects = choice.value;
      updateEffectsStatus();
    }
  });
}
function updateVisibility() { document.documentElement.dataset.paused = String(document.hidden); }
document.addEventListener('visibilitychange',updateVisibility);
motionPreference.addEventListener('change',updateEffectsStatus);
updateVisibility();
updateEffectsStatus();


// Theme is independent of decorative motion. Persistence is isolated in visual_preferences.js.
const themeNames = Object.freeze({dark:'Escuro',light:'Claro'});
for (const choice of document.querySelectorAll('input[name="theme"]')) {
  choice.addEventListener('change', () => {
    if (!choice.checked || !Object.hasOwn(themeNames,choice.value)) return;
    document.documentElement.dataset.theme = choice.value;
    document.getElementById('theme-status').textContent = themeNames[choice.value] + ' · preferência nesta sessão.';
  });
}


// DESK-60: tamanho do texto (normal/grande), preferencia visual apenas.
const textSizeNames = Object.freeze({normal:'Normal',large:'Grande'});
for (const choice of document.querySelectorAll('input[name="text-size"]')) {
  choice.addEventListener('change', () => {
    if (!choice.checked || !Object.hasOwn(textSizeNames,choice.value)) return;
    document.documentElement.dataset.text = choice.value;
    document.getElementById('text-size-status').textContent = textSizeNames[choice.value] + ' · preferência nesta sessão.';
  });
}

// Fixed, version-1 read-only presentation contract. No inference of health from missing data.
const catalogue = Object.freeze([
  ['CPU-001','Uso de CPU','Hardware','basic'],
  ['RAM-001','Uso de memória RAM','Hardware','basic'],
  ['DISK-001','Espaço livre no disco','Hardware','basic'],
  ['SVC-001','RPC (RpcSs)','Ambiente','environment'],
  ['SVC-002','Log de Eventos (EventLog)','Ambiente','environment'],
  ['SVC-003','WMI (Winmgmt)','Ambiente','environment'],
  ['SEC-001','Permissão do Windows (UAC)','Segurança','environment'],
  ['NET-001','Disponibilidade de interface de rede','Rede','environment'],
  ['SEC-002','Antivírus','Segurança','security'],
  ['SEC-003','Firewall','Segurança','security'],
  ['SEC-004','BitLocker (disco protegido)','Segurança','security'],
  ['NET-002','Endereço IP','Rede','network'],
  ['NET-003','Roteador (gateway)','Rede','network'],
  ['NET-004','DNS','Rede','network']
]);
const stateLabels = Object.freeze({saudavel:['Tudo certo','good'],elevado:['Uso alto','elevated'],atencao:['Atenção','attention'],critico:['Crítico','critical'],desconhecido:['Não foi possível verificar','unknown'],pending:['Verificando…','unknown']});
const groups = {basic:undefined,environment:undefined,security:undefined,network:undefined};
let snapshot, snapshotFailure, selectedFilter='Todos';
// AUD-71: estado principal calculado pelo host (WSC + Defender); a pagina
// so exibe e nunca deriva 'Protegido' de um sinal isolado.
let hostProtection=null;
const byId = id => document.getElementById(id);
function text(id, value) { byId(id).textContent = value; }
function knownText(value) { return typeof value === 'string' && value.trim() ? value : 'Desconhecido'; }
function percent(value) { return Number.isInteger(value) && value >= 0 && value <= 100 ? value : null; }
function gib(value) { return Number.isFinite(value) && value >= 0 ? (value/1073741824).toLocaleString('pt-BR',{maximumFractionDigits:1})+' GiB' : 'Desconhecido'; }
function timestamp(value) { const date = new Date(value ?? ''); return Number.isFinite(date.getTime()) ? date.toLocaleString('pt-BR') : 'Desconhecido'; }
function node(tag, value, css) {
  const element=document.createElement(tag);
  if (css) element.className=css;
  if (value !== undefined) element.textContent=value;
  return element;
}

// DESK-60: detalhe tecnico clicavel (mouse, toque e teclado), nunca so
// no titulo ao passar o mouse. Esc fecha o detalhe aberto e devolve o
// foco ao botao; nao cancela operacao, nao chama o host nativo e nao
// altera consentimento algum.
let detailSequence = 0;
function detailBlock(detailText) {
  detailSequence += 1;
  const toggle = node('button', 'Ver detalhes', 'detail-toggle');
  toggle.type = 'button';
  toggle.setAttribute('aria-expanded', 'false');
  const region = node('div', detailText, 'detail-region');
  region.id = 'detail-' + detailSequence;
  region.hidden = true;
  toggle.setAttribute('aria-controls', region.id);
  const wrap = node('div', undefined, 'detail-wrap');
  wrap.append(toggle, region);
  return wrap;
}
function setDetailOpen(toggle, open) {
  const region = document.getElementById(toggle.getAttribute('aria-controls'));
  if (!region) return;
  toggle.setAttribute('aria-expanded', String(open));
  toggle.textContent = open ? 'Ocultar detalhes' : 'Ver detalhes';
  region.hidden = !open;
}
document.addEventListener('click', event => {
  const toggle = event.target.closest?.('.detail-toggle');
  if (!toggle) return;
  setDetailOpen(toggle, toggle.getAttribute('aria-expanded') !== 'true');
});
document.addEventListener('keydown', event => {
  if (event.key !== 'Escape') return;
  const open = [...document.querySelectorAll('.detail-toggle[aria-expanded="true"]')];
  if (!open.length) return;
  event.preventDefault();
  for (const toggle of open) setDetailOpen(toggle, false);
  open[open.length - 1].focus();
});

function ruleData(entry) {
  const [id,title,category,group]=entry;
  const data=groups[group];
  const matches=data?.Schema===1 && Array.isArray(data.Itens) ? data.Itens.filter(item=>item?.Id===id) : [];
  const item=matches.length===1 ? matches[0] : null;
  const state=data===undefined ? 'pending' : item && ['saudavel','elevado','atencao','critico','desconhecido'].includes(item.Estado) ? item.Estado : 'desconhecido';
  const value=state==='pending'||state==='desconhecido' ? '—' : typeof item.Valor==='number' && Number.isFinite(item.Valor) ? `${item.Valor} ${knownText(item.Unidade)}` : knownText(item.Valor);
  const advice=state==='saudavel' ? 'Tudo certo aqui.' : state==='elevado' ? 'Uso alto no momento.' : state==='pending' ? 'Verificando…' : state==='desconhecido' ? 'Não foi possível verificar agora.' : (item && typeof item.Orientacao==='string' ? item.Orientacao : 'Vale verificar.');
  return {id,title,category,state,value,advice,at:data?.ColetaUtc};
}
function ruleElement(rule) {
  const row=node('div',undefined,'rule');
  const title=node('div');
  title.append(node('strong',rule.title));
  const [label,css]=stateLabels[rule.state];
  row.append(title,node('p',rule.advice),node('span',label,'tag '+css),
    detailBlock(rule.id+' · '+rule.category+' · valor medido: '+rule.value+
      (rule.at?' · verificado em '+timestamp(rule.at):'')));
  return row;
}
// DESK-63: progresso honesto da verificacao. O preenchimento deriva
// somente dos itens das 14 regras cujo grupo ja respondeu (grupo
// recebido conta mesmo quando o item e desconhecido); nenhum
// percentual e inventado por tempo. Dentro de um ciclo a contagem e
// monotonica porque grupo so sai de undefined uma vez; nova coleta
// (setDesktopCycle(null)) zera explicitamente. O texto visivel mostra
// a contagem, mas o anuncio para leitor de tela muda so no inicio e
// no fim (sem anunciar cada incremento). Botao "Verificar agora"
// fica ocupado/desabilitado durante a analise; ao fim o rotulo volta
// e quem reabilita e o host nativo (page_actions), nunca esta pagina.
let collectionPhase = 'loading';
let collectionTerminal = false;
function renderCollectionProgress(rules) {
  const total = rules.length;
  const done = rules.filter(rule => rule.state !== 'pending').length;
  const unknown = rules.filter(rule => rule.state === 'desconhecido').length;
  const phase = done < total && !collectionTerminal ? 'loading'
    : unknown === total || done === 0 ? 'failed'
    : unknown > 0 || done < total ? 'partial' : 'done';
  const notice = byId('collection-notice');
  notice.dataset.state = phase;
  document.documentElement.dataset.collection = phase;
  notice.setAttribute('aria-busy', String(phase === 'loading'));
  const bar = byId('collection-progress');
  bar.setAttribute('aria-valuemax', String(total));
  bar.setAttribute('aria-valuenow', String(done));
  bar.setAttribute('aria-valuetext', done + ' de ' + total + ' itens verificados');
  byId('collection-progress-fill').style.width = (total ? done * 100 / total : 0) + '%';
  // Anel luminoso: mesmo progresso real da barra; cor pelo resultado
  // real dos itens respondidos, sem pontuacao de saude.
  const worst = rules.some(rule => rule.state === 'critico') ? 'critical'
    : rules.some(rule => ['atencao', 'elevado'].includes(rule.state)) ? 'attention' : 'ok';
  notice.dataset.result = phase === 'done' ? worst : '';
  byId('collection-ring-arc').style.strokeDashoffset = String(150.8 * (1 - (total ? done / total : 0)));
  text('collection-ring-count', done + '/' + total);
  text('collection-status', phase === 'loading'
    ? 'Analisando seu PC… ' + done + ' de ' + total + ' itens'
    : phase === 'failed' ? 'Não foi possível verificar agora.'
    : phase === 'partial' ? 'Verificação parcial — alguns itens não responderam.'
    : 'Verificação concluída.');
  if (phase !== collectionPhase) {
    collectionPhase = phase;
    text('collection-announcer', phase === 'loading' ? 'Analisando seu PC…'
      : phase === 'failed' ? 'Não foi possível verificar agora.'
      : phase === 'partial' ? 'Verificação parcial — alguns itens não responderam.'
      : 'Verificação concluída.');
  }
  const busy = phase === 'loading';
  for (const button of document.querySelectorAll('[data-native-action="refresh"]')) {
    if (busy) { button.disabled = true; button.dataset.busy = 'true'; button.setAttribute('aria-busy', 'true'); button.textContent = 'Verificando…'; }
    else if (button.dataset.busy === 'true') { delete button.dataset.busy; button.removeAttribute('aria-busy'); button.textContent = 'Verificar agora'; }
  }
}
function renderRules() {
  const rules=catalogue.map(ruleData);
  const list=rules.filter(rule=>selectedFilter==='Todos'||selectedFilter===rule.category);
  byId('rules-list').replaceChildren(...list.map(ruleElement));
  byId('security-list').replaceChildren(...rules.filter(rule=>rule.category==='Segurança').map(ruleElement));
  text('rules-count',`${list.length} de ${rules.length} itens`);
  for (const [id,state] of [['good','saudavel'],['elevated','elevado'],['attention','atencao'],['critical','critico']]) text('count-'+id,rules.filter(rule=>rule.state===state).length);
  text('count-unknown',rules.filter(rule=>['pending','desconhecido'].includes(rule.state)).length);
  // Network summary describes only the three passive address/gateway/DNS rules.
  const net=rules.filter(rule=>['NET-002','NET-003','NET-004'].includes(rule.id));
  const netText=net.some(rule=>rule.state==='pending')?'Verificando…':net.every(rule=>rule.state==='saudavel')?'Conectado':net.some(rule=>rule.state==='saudavel')?'Atenção':'Sem conexão';
  text('metric-network',netText);
  text('metric-antivirus',hostProtection==='protegido'?'Protegido':hostProtection==='atencao'?'Atenção necessária':hostProtection==='desconhecido'?'Não foi possível verificar':'Verificando…');
  byId('metric-antivirus').className='value '+(hostProtection==='protegido'?'good':hostProtection==='atencao'?'attention':'unknown');
  text('sub-antivirus',hostProtection==='atencao'||hostProtection==='desconhecido'?'Confira em Segurança':'Proteção do Windows');
  renderCollectionProgress(rules);
}
for (const button of document.querySelectorAll('[data-rule-filter]')) button.addEventListener('click',()=>{
  selectedFilter=button.dataset.ruleFilter;
  for (const other of document.querySelectorAll('[data-rule-filter]')) other.setAttribute('aria-pressed',String(other===button));
  renderRules();
});
// DESK-06C: use the native finding from the exact snapshot; no duplicate thresholds in JS.
function metricPresentation(s, diagnosis, id, field, invert) {
  const raw=percent(s?.[field]);
  const matches=diagnosis?.Schema===1 && diagnosis.ColetaUtc===s?.ColetaUtc &&
    Array.isArray(diagnosis.Itens) ? diagnosis.Itens.filter(x=>x?.Id===id) : [];
  const finding=matches.length===1?matches[0]:null;
  const state=raw!==null && finding?.Valor===raw && ['saudavel','elevado','atencao','critico'].includes(finding.Estado)
    ? finding.Estado : 'desconhecido';
  return {value:raw===null?null:invert?100-raw:raw,state};
}
function diskDescription(s) {
  const total=s?.DiscoTotal, free=s?.DiscoLivreBytes, pct=percent(s?.DiscoPctLivre);
  const drive=typeof s?.DiscoUnidade==='string' && /^[A-Z]:$/i.test(s.DiscoUnidade)?s.DiscoUnidade.toUpperCase():null;
  const valid=pct!==null && Number.isFinite(total) && total>0 && Number.isFinite(free) && free>=0 && free<=total;
  return {title:drive?'Disco ('+drive+')':'Disco do sistema',
    detail:valid?gib(total-free)+' usados de '+gib(total):'Total: '+gib(total),
    available:valid?gib(free)+' livres ('+pct+'%)':pct===null?'Espaço livre desconhecido':pct+'% livre'};
}
function renderSnapshot() {
  const s=snapshot?.Schema===1?snapshot:null;
  text('station-name',s?knownText(s.Estacao):'Estação local');
  text('station-os',s?knownText(s.Windows)+' · build '+knownText(s.Build):'Windows · leitura indisponível');
  for (const [key,field,id] of [['cpu','CpuPct','CPU-001'],['ram','RamPct','RAM-001'],['disk','DiscoPctLivre','DISK-001']]) {
    const {value,state}=metricPresentation(s,groups.basic,id,field,key==='disk');
    text('metric-'+key,value===null?'Desconhecido':value+'%');
    const track=byId('track-'+key); track.hidden=value===null;
    track.firstElementChild.style.width=(value??0)+'%';
    track.dataset.state=stateLabels[state][1];
    text('state-'+key,stateLabels[state][0]);
    byId('state-'+key).className='small '+stateLabels[state][1];
  }
  text('sub-ram','Total: '+gib(s?.RamTotal));
  const disk=diskDescription(s);
  text('label-disk',disk.title); text('sub-disk',disk.detail); text('free-disk',disk.available);
  const elapsed=s?.BootUtc && s?.ColetaUtc ? Date.parse(s.ColetaUtc)-Date.parse(s.BootUtc) : NaN;
  const uptime=Number.isFinite(elapsed)&&elapsed>=0 ? Math.floor(elapsed/3600000)+' h' : 'Desconhecido';
  const fields=[['Estação',s?.Estacao],['Usuário',s?.Usuario],['Domínio/grupo',s?.Dominio],['Modelo',s?.Modelo],['Windows',s?.Windows],['Build',s?.Build],['Inicialização',timestamp(s?.BootUtc)],['Tempo ligado',uptime],['Amostra',timestamp(s?.ColetaUtc)]];
  byId('identity-list').replaceChildren(...fields.map(([label,value])=>{
    const row=node('div',undefined,'data-row'); row.append(node('strong',label),node('span',knownText(value)));return row;
  }));
  // DESK-63: a faixa de verificacao e do progresso (renderRules).
}
window.setDesktopSnapshot=function(value,failure,diagnosis) {
  snapshot=value; snapshotFailure=failure; groups.basic=diagnosis??null; renderSnapshot();renderRules();
};
window.setDesktopEnvironment=function(value) { groups.environment=value??null;renderRules(); };
window.setDesktopSecurity=function(value) { groups.security=value??null;renderRules(); };
window.setDesktopNetwork=function(value) { groups.network=value??null;renderRules(); };
// Independent sample; no new diagnostic rules, persistence or page-to-host commands.
window.setDesktopHardware=function(value,failure) {
  const h=value?.Schema===1?value:null;
  const fields=[];
  const add=(label,v)=>fields.push([label,knownText(v)]);
  const size=v=>Number.isSafeInteger(v)&&v>=0?gib(v):'Desconhecido';
  const count=v=>Number.isInteger(v)&&v>0?String(v):'Desconhecido';
  if (h) {
    for (const [label,key] of [['Fabricante','Fabricante'],['Modelo','Modelo'],['Serial (BIOS)','SerialBios'],['Fabricante BIOS','FabricanteBios'],['Versão BIOS','VersaoBios'],['Windows','Windows'],['Versão Windows','VersaoWindows'],['Build','Build'],['Arquitetura do SO','Arquitetura'],['Domínio/grupo','Dominio']]) add(label,h[key]);
    add('Tipo de ambiente',h.MembroDominio===true?'Domínio':h.MembroDominio===false?'Grupo de trabalho':'Desconhecido');
    add('RAM física reportada',size(h.RamInstaladaBytes));
    if (Array.isArray(h.Processadores)&&h.Processadores.length>0&&h.Processadores.length<=32) {
      h.Processadores.forEach((cpu,i)=>{
        add('CPU '+(i+1),knownText(cpu?.Nome));
        add('Núcleos / lógicos (CPU '+(i+1)+')',count(cpu?.Nucleos)+' / '+count(cpu?.Logicos));
      });
    } else add('Processadores',null);
    if (Array.isArray(h.Volumes)&&h.Volumes.length<=26) {
      if (!h.Volumes.length) add('Volumes fixos com letra','Nenhum reportado');
      for (const volume of h.Volumes) add('Volume '+knownText(volume?.Unidade),size(volume?.LivreBytes)+' livres / '+size(volume?.TotalBytes)+' total');
    } else add('Volumes fixos com letra',null);
    text('hardware-status','Amostra: '+timestamp(h.ColetaUtc)+' · fontes podem estar incompletas.');
  } else {
    text('hardware-status',failure==='timeout'?'Tempo limite do inventário.':failure==='skipped'?'Inventário não iniciado após tempo limite anterior.':'Inventário indisponível.');
  }
  byId('hardware-list').replaceChildren(...fields.map(([label,v])=>{
    const row=node('div',undefined,'data-row');row.append(node('strong',label),node('span',v));return row;
  }));
};
const softwareScopes=Object.freeze({machine64:'Máquina (64 bits)',machine32:'Máquina (32 bits)',user:'Usuário atual'});
const softwareStates=Object.freeze({consultada:'consultada',parcial:'parcial',indisponivel:'indisponível'});
let softwareSnapshot=null, softwarePage=0;
function softwareText(v) { return typeof v==='string'&&v.length<=512&&v.trim()?v:'Desconhecido'; }
function renderSoftware(resetPage=false) {
  if (resetPage) softwarePage=0;
  const search=byId('software-search').value.trim().toLocaleLowerCase('pt-BR');
  const scope=byId('software-scope').value;
  const entries=softwareSnapshot?.Programas??[];
  const filtered=entries.filter(x=>(scope==='all'||x.Origem===scope)&&[x.Nome,x.Versao,x.Fabricante].some(v=>typeof v==='string'&&v.toLocaleLowerCase('pt-BR').includes(search)));
  const pages=Math.max(1,Math.ceil(filtered.length/50));
  softwarePage=Math.min(Math.max(0,softwarePage),pages-1);
  const picker=byId('software-page');
  picker.replaceChildren(...Array.from({length:pages},(_,i)=>{const o=node('option',String(i+1));o.value=String(i);return o;}));
  picker.value=String(softwarePage);picker.disabled=pages===1;
  text('software-count',softwareSnapshot?`${filtered.length} de ${entries.length} registros encontrados · página ${softwarePage+1}/${pages}`:'');
  const rows=filtered.slice(softwarePage*50,(softwarePage+1)*50).map(x=>{
    const row=node('div',undefined,'software-entry');
    row.append(node('strong',softwareText(x.Nome)),node('p','Versão: '+softwareText(x.Versao)+' · Fabricante: '+softwareText(x.Fabricante),'small muted'),node('p','Data registrada: '+softwareText(x.DataInstalacao)+' · '+softwareScopes[x.Origem],'small muted'));
    return row;
  });
  if (softwareSnapshot&&!rows.length) rows.push(node('p',entries.length?'Nenhum registro corresponde ao filtro.':softwareSnapshot.Fontes.every(x=>x.Estado==='consultada')?'Nenhum registro elegível encontrado nas fontes consultadas.':'Nenhum registro disponível; coleta incompleta.','small muted'));
  byId('software-list').replaceChildren(...rows);
}
byId('software-search').addEventListener('input',()=>renderSoftware(true));
byId('software-scope').addEventListener('change',()=>renderSoftware(true));
byId('software-page').addEventListener('change',()=>{softwarePage=Number(byId('software-page').value)||0;renderSoftware();});
window.setDesktopSoftware=function(value,failure) {
  const sources=value?.Fontes, entries=value?.Programas;
  const valid=value?.Schema===1&&Array.isArray(sources)&&sources.length>=2&&sources.length<=3&&sources.every(x=>x&&Object.hasOwn(softwareScopes,x.Origem)&&Object.hasOwn(softwareStates,x.Estado))&&new Set(sources.map(x=>x.Origem)).size===sources.length&&Array.isArray(entries)&&entries.length<=1536&&entries.every(x=>x&&typeof x.Nome==='string'&&x.Nome.length<=512&&sources.some(s=>s.Origem===x.Origem&&s.Estado!=='indisponivel'));
  softwareSnapshot=valid?value:null;
  if (valid) text('software-status','Amostra: '+timestamp(value.ColetaUtc)+' · '+sources.map(x=>softwareScopes[x.Origem]+': '+softwareStates[x.Estado]).join(' · '));
  else text('software-status',failure==='timeout'?'Tempo limite do inventário de software.':'Inventário de software indisponível.');
  renderSoftware(true);
};
const eventChannels=Object.freeze({System:'Sistema',Application:'Aplicativo'});
const eventLevels=Object.freeze({1:'Crítico',2:'Erro',3:'Aviso'});
// DESK-11A/B: recurrence within one bounded event sample, never across overlapping scans.
function eventRecurrences(entries) {
  const groups=new Map();
  for (const entry of entries) {
    const key=JSON.stringify([entry.Canal,entry.Provedor,entry.Id]);
    let group=groups.get(key);
    if (!group) { group={channel:entry.Canal,provider:entry.Provedor,id:entry.Id,level:entry.Nivel,times:new Set()}; groups.set(key,group); }
    group.level=Math.min(group.level,entry.Nivel);
    group.times.add(Date.parse(entry.HorarioUtc));
  }
  return Array.from(groups.values()).filter(g=>g.times.size>=2).map(g=>({
    channel:g.channel,provider:g.provider,id:g.id,level:g.level,count:g.times.size,
    first:Math.min(...g.times),last:Math.max(...g.times)
  })).sort((a,b)=>a.level-b.level||b.count-a.count||b.last-a.last||
    a.channel.localeCompare(b.channel)||a.provider.localeCompare(b.provider)||a.id-b.id);
}
function eventInvestigation(group) {
  const {channel,provider,id}=group;
  if (channel==='System' && ((provider==='Microsoft-Windows-Kernel-Power' && id===41)||(provider==='EventLog' && id===6008)))
    return 'Investigar o horário das reinicializações e os eventos de energia ou erro próximos. Não determina a causa.';
  if (channel==='System' && provider==='Microsoft-Windows-WER-SystemErrorReporting' && id===1001)
    return 'Consultar os detalhes do erro do sistema e comparar horários com outras falhas registradas.';
  if (channel==='System' && provider==='Service Control Manager' && [7000,7001,7009,7011,7023,7024,7031,7034].includes(id))
    return 'Identificar o serviço no evento original e verificar dependências e falhas próximas. Não reinicie serviços por este resumo.';
  if (channel==='Application' && ((provider==='Application Error' && id===1000)||(provider==='Application Hang' && id===1002)))
    return 'Identificar o aplicativo no evento original e conferir versão, horário e contexto da falha.';
  return 'Consultar os eventos originais pelo canal, provedor, ID e horários. A repetição não confirma a causa.';
}
function eventCoverage(sample) {
  return sample.Fontes.every(x=>x.Estado==='consultada')?'Fontes consultadas; amostra limitada.':'Cobertura incompleta (fonte parcial ou indisponível).';
}
function renderEventRecurrences(sample,filtered,failure) {
  const list=byId('events-recurrence-list');
  if (!sample) {
    const message=failure==='pending'?'Aguardando nova amostra de eventos.':failure==='timeout'?'Tempo limite na consulta de eventos; recorrências indisponíveis.':'Recorrências indisponíveis.';
    text('events-recurrence-status',message); text('alert-event-recurrence',message); list.replaceChildren(); return;
  }
  const groups=eventRecurrences(filtered), all=eventRecurrences(sample.Eventos);
  const coverage=eventCoverage(sample);
  text('events-recurrence-status',`${groups.length} grupo(s) com pelo menos dois horários distintos nos filtros atuais · ${coverage} `+
    (groups.length>10?'Exibindo os 10 primeiros. ':'' )+'Não comprova ausência de falhas nem causa comum.');
  text('alert-event-recurrence',`Eventos: ${all.length} grupo(s) recorrente(s) na amostra de 7 dias (${timestamp(sample.ColetaUtc)}). ${coverage} Consulte Diagnóstico → Eventos do Windows. Contagem separada das 14 condições.`);
  list.replaceChildren(...groups.slice(0,10).map(g=>{
    const row=node('div',undefined,'software-entry');
    row.append(node('strong',eventLevels[g.level]+' · ID '+g.id+' · '+g.provider),
      node('p',eventChannels[g.channel]+' · '+g.count+' horários distintos · '+timestamp(new Date(g.first).toISOString())+' a '+timestamp(new Date(g.last).toISOString()),'small muted'),
      node('p',eventInvestigation(g),'small muted'));
    return row;
  }));
}
let eventsSnapshot=null, eventsPage=0, eventsFailure=null;
function renderEvents(reset=false) {
  if(reset) eventsPage=0;
  const channel=byId('events-channel').value, level=byId('events-level').value;
  const days=Number(byId('events-period').value);
  const entries=eventsSnapshot?.Eventos??[];
  const cutoff=Date.parse(eventsSnapshot?.ColetaUtc)-days*86400000;
  const filtered=entries.filter(x=>(channel==='all'||x.Canal===channel)&&(level==='all'||String(x.Nivel)===level)&&Date.parse(x.HorarioUtc)>=cutoff);
  const pages=Math.max(1,Math.ceil(filtered.length/25));
  eventsPage=Math.min(Math.max(0,eventsPage),pages-1);
  const picker=byId('events-page');
  picker.replaceChildren(...Array.from({length:pages},(_,i)=>{const o=node('option',String(i+1));o.value=String(i);return o;}));
  picker.value=String(eventsPage);picker.disabled=pages===1;
  text('events-count',eventsSnapshot?`${filtered.length} de ${entries.length} eventos na amostra · página ${eventsPage+1}/${pages}`:'');
  const rows=filtered.slice(eventsPage*25,(eventsPage+1)*25).map(x=>{
    const row=node('div',undefined,'software-entry');
    row.append(node('strong',eventLevels[x.Nivel]+' · ID '+x.Id+' · '+x.Provedor),node('p',eventChannels[x.Canal]+' · '+timestamp(x.HorarioUtc),'small muted'),node('p',typeof x.Interpretacao==='string'&&x.Interpretacao.length<=512?x.Interpretacao:'Consultar o evento original pelo canal, provedor, ID e horário.','small muted'));
    return row;
  });
  if(eventsSnapshot&&!rows.length) rows.push(node('p',entries.length?'Nenhum evento da amostra corresponde aos filtros.':eventsSnapshot.Fontes.every(x=>x.Estado==='consultada')?'Nenhum evento elegível encontrado nas fontes consultadas.':'Nenhum evento disponível; coleta incompleta.','small muted'));
  byId('events-list').replaceChildren(...rows);
  renderEventRecurrences(eventsSnapshot,filtered,eventsFailure);
}
for(const id of ['events-channel','events-level','events-period']) byId(id).addEventListener('change',()=>renderEvents(true));
byId('events-page').addEventListener('change',()=>{eventsPage=Number(byId('events-page').value)||0;renderEvents();});
window.setDesktopEvents=function(value,failure) {
  const sources=value?.Fontes, entries=value?.Eventos;
  const end=Date.parse(value?.ColetaUtc), start=Date.parse(value?.InicioUtc);
  const valid=value?.Schema===1&&Number.isFinite(end)&&end-start===7*86400000&&Array.isArray(sources)&&sources.length===2&&sources.every(x=>x&&Object.hasOwn(eventChannels,x.Canal)&&Object.hasOwn(softwareStates,x.Estado))&&new Set(sources.map(x=>x.Canal)).size===2&&Array.isArray(entries)&&entries.length<=200&&entries.every(x=>x&&Number.isInteger(x.Id)&&x.Id>=0&&x.Id<=65535&&[1,2,3].includes(x.Nivel)&&typeof x.Provedor==='string'&&x.Provedor.length<=256&&Date.parse(x.HorarioUtc)>=start&&Date.parse(x.HorarioUtc)<=end&&sources.some(s=>s.Canal===x.Canal&&s.Estado!=='indisponivel'));
  // Reject malformed providers and out-of-contract channel sizes before projection.
  const bounded=valid&&failure==null&&typeof value.ColetaUtc==='string'&&typeof value.InicioUtc==='string'&&entries.every(x=>typeof x.HorarioUtc==='string'&&x.Provedor.trim()&&!/[\x00-\x1f\x7f-\x9f]/.test(x.Provedor))&&sources.every(s=>entries.filter(x=>x.Canal===s.Canal).length<=100);
  eventsSnapshot=bounded?value:null;
  eventsFailure=failure;
  text('events-status',bounded?'Amostra: '+timestamp(value.ColetaUtc)+' · '+sources.map(x=>eventChannels[x.Canal]+': '+softwareStates[x.Estado]).join(' · '):failure==='timeout'?'Tempo limite da consulta de eventos.':'Consulta de eventos indisponível.');
  renderEvents(true);
};
const startupStates=Object.freeze({habilitado:'Habilitado (registro)',desabilitado:'Desabilitado (registro)',desconhecido:'Desconhecido'});
let startupSnapshot=null, startupPage=0;
function renderStartup(reset=false) {
  if(reset) startupPage=0;
  const search=byId('startup-search').value.trim().toLocaleLowerCase('pt-BR');
  const scope=byId('startup-scope').value, state=byId('startup-state').value;
  const entries=startupSnapshot?.Entradas??[];
  const filtered=entries.filter(x=>(scope==='all'||x.Origem===scope)&&(state==='all'||x.Estado===state)&&x.Nome.toLocaleLowerCase('pt-BR').includes(search));
  const pages=Math.max(1,Math.ceil(filtered.length/25));
  startupPage=Math.min(Math.max(0,startupPage),pages-1);
  const picker=byId('startup-page');
  picker.replaceChildren(...Array.from({length:pages},(_,i)=>{const o=node('option',String(i+1));o.value=String(i);return o;}));
  picker.value=String(startupPage);picker.disabled=pages===1;
  text('startup-count',startupSnapshot?`${filtered.length} de ${entries.length} entradas registradas · página ${startupPage+1}/${pages}`:'');
  const rows=filtered.slice(startupPage*25,(startupPage+1)*25).map(x=>{
    const row=node('div',undefined,'software-entry');
    row.append(node('strong',x.Nome),node('p',softwareScopes[x.Origem]+' · '+startupStates[x.Estado],'small muted'));
    return row;
  });
  if(startupSnapshot&&!rows.length) rows.push(node('p',entries.length?'Nenhuma entrada corresponde aos filtros.':startupSnapshot.Fontes.every(x=>x.Estado==='consultada')?'Nenhuma entrada Run encontrada nas fontes consultadas.':'Nenhuma entrada disponível; coleta incompleta.','small muted'));
  byId('startup-list').replaceChildren(...rows);
}
byId('startup-search').addEventListener('input',()=>renderStartup(true));
for(const id of ['startup-scope','startup-state']) byId(id).addEventListener('change',()=>renderStartup(true));
byId('startup-page').addEventListener('change',()=>{startupPage=Number(byId('startup-page').value)||0;renderStartup();});
window.setDesktopStartup=function(value,failure) {
  const sources=value?.Fontes, entries=value?.Entradas;
  const valid=value?.Schema===1&&Number.isFinite(Date.parse(value.ColetaUtc))&&Array.isArray(sources)&&sources.length>=2&&sources.length<=3&&sources.every(x=>x&&Object.hasOwn(softwareScopes,x.Origem)&&Object.hasOwn(softwareStates,x.Estado))&&new Set(sources.map(x=>x.Origem)).size===sources.length&&sources.some(x=>x.Origem==='machine32')&&sources.some(x=>x.Origem==='user')&&Array.isArray(entries)&&entries.length<=1536&&entries.every(x=>x&&typeof x.Nome==='string'&&x.Nome.trim()&&x.Nome.length<=512&&Object.hasOwn(startupStates,x.Estado)&&sources.some(s=>s.Origem===x.Origem&&s.Estado!=='indisponivel'));
  startupSnapshot=valid?value:null;
  text('startup-status',valid?'Amostra: '+timestamp(value.ColetaUtc)+' · '+sources.map(x=>softwareScopes[x.Origem]+': '+softwareStates[x.Estado]).join(' · '):failure==='timeout'?'Tempo limite da consulta de inicialização.':'Consulta de inicialização indisponível.');
  renderStartup(true);
};
window.setDesktopNetworkDetails=function(value,failure) {
  const rows=value?.Adaptadores;
  const boundedText=x=>x===null||(typeof x==='string'&&x.length>0&&x.length<=256);
  const addresses=x=>x===null||(Array.isArray(x)&&x.length<=32&&x.every(a=>typeof a==='string'&&a.length>0&&a.length<=80));
  const states={ativa:'Ativa',inativa:'Inativa',desconhecida:'Desconhecida'};
  const valid=value?.Schema===1&&Number.isFinite(Date.parse(value.ColetaUtc))&&Object.hasOwn(softwareStates,value.Estado)&&typeof value.EnumeracaoCompleta==='boolean'&&Array.isArray(rows)&&rows.length<=64&&rows.every(a=>a&&boundedText(a.Nome)&&boundedText(a.Tipo)&&boundedText(a.Mac)&&Object.hasOwn(states,a.Estado)&&(a.Dhcp===null||typeof a.Dhcp==='boolean')&&addresses(a.IPv4)&&addresses(a.Gateways)&&addresses(a.Dns)&&(a.VelocidadeMbps===null||a.VelocidadeMbps===undefined||(Number.isFinite(a.VelocidadeMbps)&&a.VelocidadeMbps>0&&a.VelocidadeMbps<=1000000)));
  text('network-details-status',valid?'Verificado em '+timestamp(value.ColetaUtc):failure==='timeout'?'A verificação de rede demorou demais.':'Não foi possível verificar a rede.');
  const active=valid?rows.find(a=>a.Estado==='ativa'&&Array.isArray(a.IPv4)&&a.IPv4.length):null;
  if(active) text('sub-network','IP '+active.IPv4[0]+(active.VelocidadeMbps?' · conexão de até '+active.VelocidadeMbps.toLocaleString('pt-BR')+' Mbps':''));
  const list=byId('network-details-list');
  const describe=a=>a===null?'Desconhecido':a.length?a.join(', '):'Não informado pela interface';
  const result=valid?rows.map(a=>{
    const row=node('div',undefined,'software-entry');
    row.style.overflowWrap='anywhere';
    row.append(node('strong',knownText(a.Nome)+' · '+states[a.Estado]),node('p','IP: '+describe(a.IPv4)+(a.VelocidadeMbps?' · conexão de até '+a.VelocidadeMbps.toLocaleString('pt-BR')+' Mbps':''),'small muted'),node('p','Roteador: '+describe(a.Gateways)+' · DNS: '+describe(a.Dns),'small muted'),
      detailBlock('Tipo: '+knownText(a.Tipo)+' · MAC: '+knownText(a.Mac)));
    return row;
  }):[];
  if(valid&&!result.length) result.push(node('p',value.Estado==='consultada'?'Nenhum adaptador não loopback encontrado.':'Nenhum adaptador disponível; coleta incompleta.','small muted'));
  list.replaceChildren(...result);
};
renderRules();
window.desktopReady=true;

// PROT-04B/05B/06B: passive posture review, only the validated local terminal cycle.
const postureIds=Object.freeze(['SEC-001','SEC-002','SEC-003','SEC-004']);
function protectionPosture(item,rules,defender) {
  if (!item || item.timeout || !Array.isArray(rules) || rules.length!==14 ||
      !Number.isSafeInteger(item.duration) || item.duration<0) return null;
  const end=Date.parse(item.at), start=end-item.duration;
  if (!Number.isFinite(start)||!Number.isFinite(end)) return null;
  const inCycle=at=>typeof at==='string'&&Number.isFinite(Date.parse(at))&&Date.parse(at)>=start&&Date.parse(at)<=end;
  const native=postureIds.map(id=>{
    const matches=rules.filter(r=>r.id===id), rule=matches.length===1?matches[0]:null;
    const known=rule&&inCycle(rule.at)&&['saudavel','elevado','atencao','critico'].includes(rule.state);
    return {id,state:known?rule.state:null};
  });
  // The host reads Defender AFTER report.ConsolidadoUtc, before the terminal cycle message.
  // The elapsed cycle duration is a conservative bound, not the actual end timestamp.
  const defenderAt=typeof defender?.at==='string'?Date.parse(defender.at):NaN;
  const fresh=Number.isFinite(defenderAt)&&defenderAt>=end&&defenderAt<=end+item.duration&&Array.isArray(defender.flags)&&defender.flags.length===4;
  const mode=fresh&&defenderModes.includes(defender.mode)?defender.mode:null;
  const flags=defenderFlags.map((_,i)=>fresh&&typeof defender.flags[i]==='boolean'?defender.flags[i]:null);
  const nativeKnown=native.filter(r=>r.state!==null).length;
  const supplementalKnown=Number(mode!==null)+flags.filter(v=>v!==null).length;
  const review=native.filter(r=>r.state==='atencao'||r.state==='critico').map(r=>r.id);
  const missing=native.filter(r=>r.state===null).map(r=>r.id);
  const disabled=mode==='Normal'?defenderFlags.filter((_,i)=>flags[i]===false).map(([,label])=>label):[];
  return {nativeKnown,supplementalKnown,review,missing,mode,disabled,unknownFlags:defenderFlags.filter((_,i)=>flags[i]===null).map(([,label])=>label),av:native[1].state};
}
function clearProtectionPosture(message) {
  text('posture-overview',message);
  text('posture-status',message);
  byId('posture-list').replaceChildren();
}
function renderProtectionPosture(item,rules,defender) {
  const p=protectionPosture(item,rules,defender);
  if (!p) { clearProtectionPosture('Revisão passiva indisponível: coleta inválida, inconsistente ou com tempo limite.'); return; }
  const coverage=`${p.nativeKnown}/4 condições nativas e ${p.supplementalKnown}/5 indicadores suplementares conhecidos`;
  text('posture-overview',`Revisão passiva: ${coverage}. Consulte Segurança. Não é varredura de ameaças.`);
  text('posture-status',`${timestamp(item.at)} · ${coverage}. Grupos distintos, não são um índice de proteção.`);
  const rows=[];
  const labels=ids=>ids.map(id=>catalogue.find(r=>r[0]===id)[1]).join('; ');
  if (p.review.length) rows.push(['Condições nativas com alerta',labels(p.review)+'. Consulte a orientação das regras existentes.']);
  if (p.missing.length) rows.push(['Condições não confirmadas',labels(p.missing)+'. Revise a disponibilidade e as permissões com a TI; não presuma proteção nem falha.']);
  if (p.mode===null) rows.push(['Modo do Defender não confirmado','Não atribua a proteção principal ao Defender sem evidência.']);
  else if (p.mode!=='Normal') rows.push(['Modo diferente de Normal', 'Pode ser legítimo. Confirme a proteção principal e a política de TI. '+(p.av==='saudavel'?'A Central de Segurança reportou condição sem alerta; isso não identifica o produto principal.':'' )]);
  else if (p.disabled.length) rows.push(['Indicadores do Defender para revisão',p.disabled.join('; ')+'. Valores reportados no modo Normal; consulte a TI, sem alteração automática.']);
  if (p.unknownFlags.length) rows.push(['Indicadores suplementares não confirmados',p.unknownFlags.join('; ')+'. Não interprete ausência de dados como indicador desabilitado.']);
  if (!rows.length) rows.push(['Nenhum item adicional de revisão neste recorte','Não comprova proteção integral nem ausência de ameaças.']);
  byId('posture-list').replaceChildren(...rows.map(([label,note])=>{
    const row=node('div',undefined,'data-row');row.append(node('strong',label),node('p',note));return row;
  }));
}

// Supplemental Defender status, independent of WSC and the rule catalogue.
window.setDesktopDefender=function(value,failure) {
  const s=value?.Schema===1?value:null;
  currentDefender=cyclePending && failure==null ? projectDefender(s) : null;
  const flag=v=>v===true?'Sim':v===false?'Não':'Desconhecido';
  const age=v=>Number.isInteger(v)&&v>=0&&v<65535?v+' dia(s)':'Desconhecido';
  const mode={Normal:'Ativo (Normal)','Passive Mode':'Passivo','EDR Block Mode':'EDR Block Mode','SxS Passive Mode':'Passivo lado a lado'};
  const fields=[['Modo informado',s&&Object.hasOwn(mode,s.Modo)?mode[s.Modo]:'Desconhecido'],
    ['Serviço antimalware habilitado',flag(s?.Servico)],['Antivírus habilitado',flag(s?.Antivirus)],
    ['Proteção em tempo real',flag(s?.TempoReal)],['Proteção contra adulteração',flag(s?.Adulteracao)],
    ['Versão da assinatura',knownText(s?.Assinatura)],['Idade da assinatura',age(s?.IdadeAssinaturaDias)],
    ['Última atualização',timestamp(s?.AtualizacaoUtc)],['Motor',knownText(s?.Motor)],['Plataforma',knownText(s?.Plataforma)],
    ['Última verificação rápida — idade',age(s?.IdadeVerificacaoRapidaDias)],['Última verificação completa — idade',age(s?.IdadeVerificacaoCompletaDias)]];
  const known=fields.filter(([,v])=>v!=='Desconhecido').length;
  text('defender-status',s?`${known} de ${fields.length} campos conhecidos · amostra ${timestamp(s.ColetaUtc)}`:
    failure==='timeout'?'Tempo limite; estado desconhecido.':failure==='skipped'?'Coleta não iniciada após limite de outra fonte; estado desconhecido.':'Consulta indisponível; estado desconhecido.');
  byId('defender-list').replaceChildren(...fields.map(([label,value])=>{
    const row=node('div',undefined,'data-row');row.append(node('strong',label),node('span',value));return row;
  }));
};

// AUD-71: only the host-combined state may show 'Protegido'; an adverse or
// unknown Defender signal already downgraded it on the host. Unknown or
// invalid values never upgrade the card.
window.setDesktopProtection=function(value) {
  hostProtection=['protegido','atencao','desconhecido'].includes(value)?value:null;
  renderRules();
};

// DESK-09E/F: compare only adjacent validated live cycles, never imported history.
let previousObservation = null;
function clearObservation(message) {
  for (const id of ['protection-changes','support-recurrence']) {
    text(id+'-status',message);
    byId(id+'-list').replaceChildren();
  }
}
function compareObservations(previous, current) {
  if (!previous || Date.parse(current.at) <= Date.parse(previous.at)) return null;
  const changes=[], recurring=[];
  for (const rule of current.rules) {
    const before=previous.rules.find(entry=>entry.id===rule.id);
    if (!before) continue;
    if (rule.category==='Segurança' && before.state!==rule.state) {
      const uncertain=before.state==='desconhecido'||rule.state==='desconhecido';
      changes.push({title:rule.title, description:stateLabels[before.state][0]+' → '+stateLabels[rule.state][0],
        note:uncertain?'Mudança de disponibilidade da evidência; não confirma perda ou recuperação da proteção.':'Mudança de condição reportada; não confirma incidente nem reparo.'});
    }
    if (['atencao','critico'].includes(before.state) && ['atencao','critico'].includes(rule.state)) {
      recurring.push({title:rule.title, description:stateLabels[before.state][0]+' → '+stateLabels[rule.state][0],
        note:'Alerta em duas coletas consecutivas; não demonstra condição contínua ou causa.'});
    }
  }
  return {changes,recurring};
}
function renderObservation(item,rules) {
  if (item.timeout) {
    previousObservation=null;
    clearObservation('Coleta com tempo limite; sequência de comparação interrompida.');
    return;
  }
  const current={at:item.at,rules:rules.map(({id,title,category,state})=>({id,title,category,state}))};
  const comparison=compareObservations(previousObservation,current);
  previousObservation=current;
  if (!comparison) {
    clearObservation('Aguardando duas coletas consecutivas válidas em ordem temporal.');
    return;
  }
  for (const [id,rows,empty] of [
    ['protection-changes',comparison.changes,'Nenhuma mudança nas quatro condições de segurança comparadas; não comprova ausência de ameaças.'],
    ['support-recurrence',comparison.recurring,'Nenhum alerta repetido nas duas amostras; não comprova saúde global.']]) {
    text(id+'-status',rows.length?`${rows.length} observação(ões) entre as duas últimas coletas locais.`:empty);
    byId(id+'-list').replaceChildren(...rows.map(row=>{
      const el=node('div',undefined,'data-row');
      const detail=node('div');detail.append(node('strong',row.description),node('p',row.note,'small muted'));
      el.append(node('strong',row.title),detail);return el;
    }));
  }
}

// DESK-09G/H: terminal alert center and supplemental Defender observations.
// These projections never change native severity, launch queries or modify protection.
let currentDefender=null, previousDefender=null;
const defenderModes=Object.freeze(['Normal','Passive Mode','EDR Block Mode','SxS Passive Mode']);
const defenderFlags=Object.freeze([['Servico','Serviço antimalware'],['Antivirus','Antivírus'],
  ['TempoReal','Proteção em tempo real'],['Adulteracao','Proteção contra adulteração']]);
function projectDefender(s) {
  if (s?.Schema!==1 || typeof s.ColetaUtc!=='string' || !Number.isFinite(Date.parse(s.ColetaUtc))) return null;
  const mode=defenderModes.includes(s.Modo)?s.Modo:null;
  const flags=defenderFlags.map(([key])=>typeof s[key]==='boolean'?s[key]:null);
  if (mode===null && flags.every(v=>v===null)) return null;
  return {at:s.ColetaUtc,mode,flags};
}
function defenderGuidance(sample) {
  if (!sample || sample.mode===null) return 'Modo não confirmado; não interprete os indicadores como ausência ou presença de proteção principal.';
  if (sample.mode!=='Normal') return 'Modo informado diferente de Normal. Pode ser legítimo: confirme o antivírus principal e a política de TI; não altere a proteção por este resultado.';
  const disabled=defenderFlags.filter((_,i)=>sample.flags[i]===false).map(([,label])=>label);
  const unknown=defenderFlags.filter((_,i)=>sample.flags[i]===null).map(([,label])=>label);
  return 'Modo Normal informado. '+(disabled.length?'Indicadores reportados como não habilitados: '+disabled.join(', ')+'. Revise com a TI. ':'')+
    (unknown.length?'Indicadores não confirmados: '+unknown.join(', ')+'. ':'')+
    'Consulte a Central de Segurança e a política vigente; esta leitura não comprova proteção integral.';
}
function compareDefender(before,after) {
  if (!before || !after || Date.parse(after.at)<=Date.parse(before.at)) return null;
  const rows=[];
  const add=(label,a,b)=>{
    if (a===b) return;
    const display=v=>v===null?'Desconhecido':v===true?'Sim':v===false?'Não':v;
    rows.push({label,value:display(a)+' → '+display(b),note:a===null||b===null?
      'Disponibilidade de evidência alterada; não confirma perda ou recuperação.':
      'Valor reportado mudou; não comprova incidente, reparo ou causa.'});
  };
  add('Modo informado',before.mode,after.mode);
  defenderFlags.forEach(([,label],i)=>add(label,before.flags[i],after.flags[i]));
  return rows;
}
function clearDefenderObservation(message,breakSequence=false) {
  currentDefender=null;
  if (breakSequence) previousDefender=null;
  text('defender-guidance',message);
  text('defender-changes-status',message);
  byId('defender-changes-list').replaceChildren();
}
function renderDefenderObservation(item) {
  if (item.timeout || !currentDefender) {
    clearDefenderObservation(item.timeout?'Tempo limite; comparação interrompida.':'Amostra suplementar indisponível; comparação interrompida.',true);
    return;
  }
  const sample=currentDefender;
  text('defender-guidance',defenderGuidance(sample));
  const rows=compareDefender(previousDefender,sample);
  previousDefender=sample;
  text('defender-changes-status',rows===null?'Aguardando duas amostras locais em ordem temporal.':
    rows.length?`${rows.length} mudança(s) reportada(s) · ${timestamp(sample.at)}`:
    'Nenhuma mudança nos indicadores comparados; não comprova ausência de ameaça.');
  byId('defender-changes-list').replaceChildren(...(rows??[]).map(row=>{
    const el=node('div',undefined,'data-row');
    const detail=node('div');detail.append(node('strong',row.value),node('p',row.note,'small muted'));
    el.append(node('strong',row.label),detail);return el;
  }));
}
function clearAlertCenter(message) {
  text('alert-center-status',message);
  byId('alert-center-list').replaceChildren();
}
function alertProjection(rules) {
  const severity={critico:0,atencao:1,desconhecido:2};
  return rules.filter(rule=>Object.hasOwn(severity,rule.state)).sort((a,b)=>severity[a.state]-severity[b.state]);
}
function renderAlertCenter(item,rules) {
  const selected=alertProjection(rules);
  text('alert-center-status',`${timestamp(item.at)} · ${item.critical} crítico · ${item.attention} atenção · ${14-item.known} não confirmadas. `+
    (item.timeout?'Coleta com tempo limite. ':'')+(selected.length?'Revise as condições abaixo.':'Nenhum alerta nas 14 regras; não comprova saúde global.'));
  byId('alert-center-list').replaceChildren(...selected.map(rule=>{
    const row=node('div',undefined,'data-row');
    const detail=node('div');detail.append(node('strong',rule.title),node('p',rule.category+' · '+rule.value,'small muted'));
    const [label,css]=stateLabels[rule.state];row.append(detail,node('span',rule.state==='desconhecido'?'Não confirmado':label,'tag '+css));return row;
  }));
}

// DESK-11C/D/E: thematic context and priority within a validated terminal cycle.
// No causal inference, new health rules, queries or cross-cycle event aggregation.
function investigationProjection(item,rules,previous,sample) {
  const adverse=rule=>['critico','atencao'].includes(rule.state);
  const current={at:item.at,rules};
  const comparison=!item.timeout ? compareObservations(previous,current) : null;
  const repeated=new Set(comparison ? rules.filter(rule=>adverse(rule)&&previous.rules.some(before=>before.id===rule.id&&adverse(before))).map(rule=>rule.id) : []);
  const end=Date.parse(item.at);
  const eventEnd=Date.parse(sample?.ColetaUtc);
  const eventStart=Date.parse(sample?.InicioUtc);
  const cycleStart=end-item.duration;
  const usable=!item.timeout&&sample&&Number.isFinite(eventEnd)&&eventEnd>=cycleStart&&eventEnd<=end&&eventStart===eventEnd-7*86400000;
  const related=new Map();
  if (usable) {
    const candidates=eventRecurrences(sample.Eventos);
    for (const rule of rules.filter(adverse)) {
      const at=Date.parse(rule.at);
      if (!Number.isFinite(at)||at<cycleStart||at>end) continue;
      const matches=candidates.filter(g=>g.channel==='System'&&(
        (['SVC-001','SVC-002','SVC-003'].includes(rule.id)&&g.provider==='Service Control Manager'&&[7000,7001,7009,7011,7023,7024,7031,7034].includes(g.id)) ||
        (rule.id==='NET-004'&&g.provider==='Microsoft-Windows-DNS-Client'&&g.id===1014)));
      if (matches.length) related.set(rule.id,matches);
    }
  }
  return {repeated,related,eventCoverage:usable?eventCoverage(sample):'Contexto de eventos indisponível nesta análise.',eventAt:usable?sample.ColetaUtc:null};
}
function clearInvestigation(message) {
  text('investigation-status',message);
  byId('investigation-list').replaceChildren();
  text('investigation-overview',message);
}
function renderInvestigation(item,selected,context) {
  const count=selected.filter(x=>['critico','atencao'].includes(x.state)).length;
  text('investigation-overview',`${count} condição(ões) com alerta · ${14-item.known} não confirmada(s). `+
    (item.timeout?'Coleta com tempo limite; contexto adicional não comparado. ':'' )+
    (count?'Primeira prioridade: '+selected[0].title+' ('+stateLabels[selected[0].state][0]+'). Consulte Soluções rápidas.':
      selected.length?'Confirme as condições desconhecidas em Soluções rápidas; não comprova saúde global.':'Nenhum alerta nas regras conhecidas; não comprova saúde global.'));
  text('investigation-status',`${timestamp(item.at)} · ${context.eventCoverage} `+
    (context.eventAt?'Amostra de eventos: '+timestamp(context.eventAt)+'. ':'')+
    'Associação temática, não comprova a mesma causa, serviço ou incidente. Ordem: gravidade, recorrência entre coletas e contexto temático. Até três prioridades; lista completa abaixo.');
  byId('investigation-list').replaceChildren(...selected.slice(0,3).map(rule=>{
    const row=node('div',undefined,'software-entry');
    const groups=context.related.get(rule.id)??[];
    row.append(node('strong',stateLabels[rule.state][0]+' · '+rule.title),
      node('p',rule.id+' · '+rule.value+' · Amostra: '+timestamp(rule.at),'small muted'),
      node('p',context.repeated.has(rule.id)?'Alerta em duas coletas consecutivas válidas.':'Recorrência entre coletas não demonstrada.','small muted'));
    for (const g of groups.slice(0,3)) row.append(node('p',`Contexto temático: ${g.provider} · ID ${g.id} · ${g.count} horários distintos; último ${timestamp(new Date(g.last).toISOString())}. Consulte o evento original.`, 'small muted'));
    if(!groups.length && ['critico','atencao'].includes(rule.state)) row.append(node('p','Nenhum contexto temático elegível identificado; não exclui relação com eventos.','small muted'));
    if(groups.length>3) row.append(node('p',`Mais ${groups.length-3} grupo(s); consulte Eventos do Windows.`, 'small muted'));
    row.append(node('p',rule.state==='desconhecido'?'Verifique a disponibilidade da evidência com a TI.':rule.advice,'small muted'));
    return row;
  }));
}

// DESK-09D: terminal-cycle triage. Reuse native rule states, never new thresholds.
function clearSupport(status) {
  clearInvestigation(status);
  text('support-status',status);
  byId('support-list').replaceChildren();
}
function renderSupport(item) {
  if (!item) { clearAlertCenter('Resumo inválido; alertas indisponíveis.'); clearDefenderObservation('Resumo inválido; comparação interrompida.',true); previousObservation=null; clearObservation('Resumo inválido; sequência de comparação interrompida.'); clearSupport('Resumo da coleta indisponível; prioridades não calculadas.'); return; }
  const rules = catalogue.map(ruleData);
  const count = state => rules.filter(rule => rule.state === state).length;
  // If the current display and terminal summary disagree, do not advise from them.
  if (count('pending') || count('saudavel') !== item.good || count('atencao') !== item.attention ||
      count('critico') !== item.critical || count('desconhecido') !== 14-item.known) {
    clearAlertCenter('Evidência inconsistente; alertas indisponíveis.'); clearDefenderObservation('Evidência inconsistente; comparação interrompida.',true); previousObservation=null; clearObservation('Evidência inconsistente; sequência de comparação interrompida.');
    clearSupport('Evidência inconsistente; prioridades indisponíveis. Consulte Diagnóstico.'); return;
  }
  const context=investigationProjection(item,rules,previousObservation,eventsSnapshot);
  renderObservation(item,rules);
  renderAlertCenter(item,rules);
  renderDefenderObservation(item);
  const priority = Object.freeze({critico:0,atencao:1,desconhecido:2});
  const selected = rules.filter(rule => Object.hasOwn(priority,rule.state))
    .sort((a,b) => priority[a.state]-priority[b.state]||
      Number(context.repeated.has(b.id))-Number(context.repeated.has(a.id))||
      Number(context.related.has(b.id))-Number(context.related.has(a.id)));
  renderInvestigation(item,selected,context);
  const summary = `${item.known}/14 condições conhecidas · ${item.critical} crítico · ${item.attention} atenção · ${count('elevado')} elevado (sem alerta) · ${14-item.known} não confirmadas`;
  text('support-status', `${timestamp(item.at)} · ${summary}. ` +
    (item.timeout ? 'Tempo limite na coleta; não repita sem reabrir o aplicativo. ' : '') +
    (selected.length ? 'Revise as orientações abaixo.' : 'Nenhum alerta nestas 14 condições; não comprova saúde global.'));
  byId('support-list').replaceChildren(...selected.map(rule => ruleElement({
    ...rule, advice:rule.state==='desconhecido' ? 'Condição não confirmada. Consulte os detalhes e permissões com a TI; não presuma falha nem normalidade.' : rule.advice
  })));
  return rules;
}

// DESK-08A/B: host-only cycle boundary. Never combine old and new samples.
const sessionHistory = [];
let cyclePending = false;
window.setDesktopCycle=function(summary) {
  if (summary === null) {
    cyclePending = true;
    collectionTerminal = false;
    clearAlertCenter('Nova coleta em andamento; alertas anteriores ocultos.');
    clearDefenderObservation('Nova coleta em andamento; observações anteriores ocultas.');
    clearSupport('Nova coleta em andamento; prioridades anteriores não representam esta amostra.');
    clearObservation('Nova coleta em andamento; comparações anteriores ocultas.');
    clearProtectionPosture('Nova coleta em andamento; revisão anterior oculta.');
    clearTrendDisplay('Nova coleta em andamento; análise de tendências anterior oculta.');
    snapshot=undefined; snapshotFailure=undefined; hostProtection=null;
    for (const key of Object.keys(groups)) groups[key]=undefined;
    renderSnapshot(); renderRules();
    for (const name of ['Hardware','Software','Events','Startup','NetworkDetails','Defender']) {
      window['setDesktop'+name](null,'pending');
    }
    for (const id of ['hardware','software','events','startup','network-details','defender']) {
      const status=byId(id+'-status');
      if (status) status.textContent='Aguardando nova amostra local.';
    }
    // Faixa ja zerada por renderRules acima (0 de 14, analisando).
    return;
  }
  if (!cyclePending) return;
  cyclePending=false;
  collectionTerminal = true;
  renderCollectionProgress(catalogue.map(ruleData));
  const item=normalizeHistoryCycle(summary);
  const rules=renderSupport(item);
  renderTrendWindow(item,rules);
  renderProtectionPosture(item,rules,currentDefender);
  if (!item) return;
  sessionHistory.unshift(item);
  if (sessionHistory.length>20) sessionHistory.pop();
  text('recent-session-summary', 'Última coleta: '+timestamp(sessionHistory[0].at)+' · '+sessionHistory[0].known+'/14 condições conhecidas. Consulte Histórico para os detalhes.');
  text('session-history-status',sessionHistory.length+' coleta(s) mantida(s) nesta sessão · máximo 20.');
  renderHistoryChart('session-history-chart',sessionHistory);
  const value=x=>x===null?'Desconhecido':x+'%';
  const delta=(a,b)=>a===null||b===null?'Sem comparação':(a-b>0?'+':'')+(a-b)+' p.p.';
  const [current,previous]=sessionHistory;
  text('session-trend-status',previous ?
    `Última variação entre coletas: CPU ${delta(current.cpu,previous.cpu)} · RAM ${delta(current.ram,previous.ram)} · disco livre ${delta(current.disk,previous.disk)}` :
    'Aguardando uma segunda coleta para comparar as amostras.');
  byId('session-history-list').replaceChildren(...sessionHistory.map(item=>{
    const row=node('div',undefined,'data-row');
    const label=item.origin==='periodica'?'Periódica':'Sob demanda / inicial';
    const detail=node('div');
    detail.append(node('span',`${item.known}/14 conhecidas · ${item.good} sem alerta · ${item.attention} atenção · ${item.critical} crítico · ${14-item.known} desconhecidas`),
      node('div',`CPU ${value(item.cpu)} · RAM ${value(item.ram)} · disco livre ${value(item.disk)}`,'small'),
      node('div',`Amostra: ${item.measured===null?'Indisponível':timestamp(item.measured)} · duração ${(item.duration/1000).toFixed(1)} s${item.timeout?' · tempo limite':''}`,'small muted'));
    row.append(node('strong',`${timestamp(item.at)} · ${label}`),detail);
    return row;
  }));
};

// Historical files never enter the live cycle or report; chart uses ordinal sample order.
function normalizeHistoryCycle(summary) {
  const counts=[summary?.Conhecidas,summary?.SemAlerta,summary?.Atencao,summary?.Critico];
  const percent=x=>x===null || (Number.isInteger(x)&&x>=0&&x<=100);
  const metrics=[summary?.CpuPct,summary?.RamPct,summary?.DiscoPctLivre];
  if (summary?.Schema!==2 || typeof summary.ColetaUtc!=='string' || !Number.isFinite(Date.parse(summary.ColetaUtc)) ||
      !metrics.every(percent) || (summary.MedidaUtc===null ? metrics.some(x=>x!==null) :
      typeof summary.MedidaUtc!=='string' || !Number.isFinite(Date.parse(summary.MedidaUtc))) ||
      !Number.isSafeInteger(summary.DuracaoMs) || summary.DuracaoMs<0 ||
      !['manual','periodica'].includes(summary.Origem) || typeof summary.TempoLimite!=='boolean' ||
      !counts.every(x=>Number.isInteger(x)&&x>=0&&x<=14) || counts[0]!==counts[1]+counts[2]+counts[3]) return null;
  return {at:summary.ColetaUtc,measured:summary.MedidaUtc,known:counts[0],good:counts[1],
    attention:counts[2],critical:counts[3],cpu:metrics[0],ram:metrics[1],disk:metrics[2],
    duration:summary.DuracaoMs,origin:summary.Origem,timeout:summary.TempoLimite};
}
// DESK-11F/G/H: three adjacent local cycles, no imported history or new health rules.
const trendPolicy=Object.freeze({samples:3,minSpan:5*60000,maxGap:20*60000,minChange:10});
let trendWindow=[];
function timedTrendValue(at,start,end) {
  const ms=typeof at==='string'?Date.parse(at):NaN;
  return Number.isFinite(ms)&&ms>=start&&ms<=end?ms:null;
}
function appendTrendCycle(rows,item,rules) {
  if (!item || item.timeout || !Array.isArray(rules) || rules.length!==14 || !item.known) return [];
  const end=Date.parse(item.at), start=end-item.duration;
  if (!Number.isFinite(start)||!Number.isFinite(end)) return [];
  const prior=rows[rows.length-1];
  if (prior && end<=prior.end) return [];
  const adjacent=prior && end-prior.end<=trendPolicy.maxGap ? rows : [];
  const at=timedTrendValue(item.measured,start,end);
  const metrics={};
  const conditions=[];
  for (const rule of rules) {
    const observed=timedTrendValue(rule.at,start,end);
    const state=observed!==null&&['saudavel','elevado','atencao','critico'].includes(rule.state)?rule.state:null;
    conditions.push({id:rule.id,title:rule.title,state,at:observed});
  }
  for (const [key,id] of [['cpu','CPU-001'],['ram','RAM-001'],['disk','DISK-001']]) {
    const rule=conditions.find(r=>r.id===id), value=item[key];
    metrics[key]=at!==null&&rule?.at===at&&rule.state!==null&&Number.isInteger(value)&&value>=0&&value<=100?{at,value}:null;
  }
  return [...adjacent,{end,metrics,conditions}].slice(-trendPolicy.samples);
}
function orderedTrendSamples(samples) {
  return samples.length===trendPolicy.samples&&samples.every((s,i)=>s&&Number.isFinite(s.at)&&
    (i===0||(s.at>samples[i-1].at&&s.at-samples[i-1].at<=trendPolicy.maxGap)))&&
    samples[2].at-samples[0].at>=trendPolicy.minSpan;
}
function projectTrendWindow(rows) {
  if (rows.length!==trendPolicy.samples) return null;
  const metrics=[];
  for (const [key,label,direction] of [['cpu','CPU utilizada',1],['ram','RAM utilizada',1],['disk','Disco livre',-1]]) {
    const samples=rows.map(row=>row.metrics[key]);
    if (!orderedTrendSamples(samples)) { metrics.push({label,state:'insufficient'}); continue; }
    const values=samples.map(s=>s.value), delta=values[2]-values[0];
    const monotonic=direction*(values[1]-values[0])>=0&&direction*(values[2]-values[1])>=0;
    const adverse=monotonic&&direction*delta>=trendPolicy.minChange;
    metrics.push({label,state:adverse?'adverse':'observed',values,delta,from:samples[0].at,to:samples[2].at});
  }
  const conditions=[];
  const adverse=s=>s==='atencao'||s==='critico';
  const calm=s=>s==='saudavel'||s==='elevado'; // elevado is informative, never an alert
  let comparable=0;
  for (const rule of rows[2].conditions) {
    const samples=rows.map(row=>row.conditions.find(r=>r.id===rule.id));
    if (!orderedTrendSamples(samples)||samples.some(s=>s.state===null)) continue;
    comparable++;
    const [a,b,c]=samples.map(s=>s.state);
    let state=null;
    if (adverse(a)&&adverse(b)&&adverse(c)) state='persistent';
    else if (adverse(a)&&adverse(b)&&c==='saudavel') state='cleared';
    else if (adverse(a)&&adverse(b)&&c==='elevado') state='clearedElevated'; // elevado is not an alert: qualify, never call it resolved
    else if (calm(a)&&adverse(b)&&calm(c)) state='point';
    else if (calm(a)&&calm(b)&&adverse(c)) state='new';
    if (state) conditions.push({id:rule.id,title:rule.title,state,states:[a,b,c],from:samples[0].at,to:samples[2].at});
  }
  return {metrics,conditions,comparable};
}
function clearTrendDisplay(message) {
  text('trend-overview',message);
  text('trend-window-status',message);
  byId('trend-metric-list').replaceChildren();
  byId('trend-condition-list').replaceChildren();
}
function renderTrendWindow(item,rules) {
  trendWindow=appendTrendCycle(trendWindow,item,rules);
  const projection=projectTrendWindow(trendWindow);
  if (!projection) {
    clearTrendDisplay(trendWindow.length?`Tendências: ${trendWindow.length}/3 coletas locais consecutivas. São necessários três horários válidos com pelo menos 5 min entre a primeira e a última.`:
      'Tendências indisponíveis; sequência interrompida por coleta inválida, tempo limite ou horário não crescente.');
    return;
  }
  const {metrics,conditions,comparable}=projection;
  const adverseCount=metrics.filter(m=>m.state==='adverse').length;
  const persistent=conditions.filter(c=>c.state==='persistent').length;
  const available=metrics.filter(m=>m.state!=='insufficient').length;
  text('trend-overview',`Tendências locais: ${adverseCount} variação(ões) desfavorável(is) observada(s) · ${persistent} condição(ões) com alerta nas três amostras · ${available}/3 métricas e ${comparable}/14 condições comparáveis. Consulte Histórico. Não é previsão nem novo alerta de saúde.`);
  text('trend-window-status',`Três últimas coletas locais · ${timestamp(new Date(trendWindow[0].end).toISOString())} a ${timestamp(new Date(trendWindow[2].end).toISOString())}. ${available}/3 métricas e ${comparable}/14 condições comparáveis. Pelo menos 5 min da primeira à última e no máximo 20 min entre amostras adjacentes. Não comprova continuidade, causa ou recuperação.`);
  const fmt=ms=>timestamp(new Date(ms).toISOString());
  byId('trend-metric-list').replaceChildren(...metrics.map(m=>{
    const row=node('div',undefined,'data-row');
    const details=node('div');
    if (m.state==='insufficient') details.append(node('strong','Evidência insuficiente'),node('p','Horário, intervalo ou valor indisponível; sem comparação.','small muted'));
    else details.append(node('strong',m.state==='adverse'?'Variação desfavorável observada':'Sem padrão desfavorável de 10 p.p. nesta janela'),
      node('p',`${m.values.join('% → ')}% · ${m.delta>0?'+':''}${m.delta} p.p. · ${fmt(m.from)} a ${fmt(m.to)}`,'small muted'));
    row.append(node('strong',m.label),details); return row;
  }));
  const labels={persistent:'Atenção nas três verificações',cleared:'Melhorou nas últimas verificações',clearedElevated:'Melhorou, mas o uso continua alto',point:'Atenção só na verificação do meio',new:'Atenção só na verificação mais recente'};
  byId('trend-condition-list').replaceChildren(...(conditions.length?conditions.map(c=>{
    const row=node('div',undefined,'data-row');
    const details=node('div');details.append(node('strong',labels[c.state]),node('p',c.states.map(s=>stateLabels[s][0]).join(' → ')+' · '+fmt(c.from)+' a '+fmt(c.to),'small muted'));
    row.append(node('strong',c.title),details);return row;
  }):[node('p',comparable?'Nenhum padrão elegível nas condições comparáveis; não comprova saúde global.':'Evidência insuficiente para comparar condições nas três amostras.','small muted')]));
}

function renderHistoryChart(id, rows) {
  const target=byId(id);
  const ns='http://www.w3.org/2000/svg';
  const make=(name,attrs)=>{const el=document.createElementNS(ns,name);for(const [k,v] of Object.entries(attrs))el.setAttribute(k,String(v));return el;};
  const chronological=[...rows].reverse();
  const svg=make('svg',{viewBox:'0 0 600 146',role:'img','aria-label':'Percentuais de CPU, RAM e disco livre por ordem de coleta; lacunas são desconhecidas.'});
  for(const pct of [0,25,50,75,100]) {
    const y=122-pct;
    svg.append(make('line',{x1:40,y1:y,x2:580,y2:y,stroke:'currentColor','stroke-opacity':'.15'}));
    const label=make('text',{x:4,y:y+4,fill:'currentColor','font-size':10});label.textContent=pct+'%';svg.append(label);
  }
  const x=i=>chronological.length===1?310:40+i*540/Math.max(1,chronological.length-1);
  for(const [key,color] of [['cpu','#20a9c1'],['ram','#c58c31'],['disk','#3ca678']]) {
    let prev=null;
    chronological.forEach((row,i)=>{
      const v=row[key];
      if(v===null){prev=null;return;}
      const point=[x(i),122-v];
      if(prev)svg.append(make('line',{x1:prev[0],y1:prev[1],x2:point[0],y2:point[1],stroke:color,'stroke-width':2}));
      const dot=make('circle',{cx:point[0],cy:point[1],r:3,fill:color});
      const title=make('title',{});title.textContent=key+' '+v+'% · '+timestamp(row.measured);dot.append(title);svg.append(dot);prev=point;
    });
  }
  target.replaceChildren(svg);
}
window.setDesktopArchive=function(rows) {
  if(!Array.isArray(rows)||rows.length<1||rows.length>20)return;
  const parsed=rows.map(normalizeHistoryCycle);
  if(parsed.some(x=>!x))return;
  renderHistoryChart('archive-history-chart',parsed);
  const value=x=>x===null?'Desconhecido':x+'%';
  byId('archive-history-list').replaceChildren(...parsed.map(item=>node('div',`${timestamp(item.at)} · CPU ${value(item.cpu)} · RAM ${value(item.ram)} · disco livre ${value(item.disk)} · ${item.known}/14 conhecidas`,'data-row')));
  text('archive-history-status',parsed.length+' registros de arquivo não autenticado; origem e integridade não comprovadas. Não alteram a coleta atual.');
  byId('archive-history-panel').hidden=false;
  document.querySelector('nav button[data-page=historico]').click();
};
