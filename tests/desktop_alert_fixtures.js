const fs=require('node:fs'), assert=require('node:assert/strict'), vm=require('node:vm');
const js=fs.readFileSync('desktop/SentinelCore.Desktop/dashboard.js','utf8');
const block=js.split('// DESK-09G/H:')[1].split('// DESK-09D:')[0];
const setter='window.setDesktopDefender=function'+js.split('window.setDesktopDefender=function')[1].split('// DESK-09E/F:')[0];
const prefix=`const elements=new Map();function byId(id){if(!elements.has(id))elements.set(id,{children:[],replaceChildren(...x){this.children=x}});return elements.get(id)}
function text(id,v){byId(id).text=v}function node(tag,value,css){return {tag,value,css,children:[],append(...x){this.children.push(...x)}}}
const stateLabels={critico:['Crítico','critical'],atencao:['Atenção','attention'],desconhecido:['Desconhecido','unknown'],saudavel:['Sem alerta','good']};
const timestamp=v=>v??'Desconhecido';const knownText=v=>typeof v==='string'?v:'Desconhecido';let cyclePending=true;const window={};`;
const fixture=`const at=n=>new Date(n*1000).toISOString();const sample=(n,overrides={})=>({Schema:1,ColetaUtc:at(n),Modo:'Normal',Servico:true,Antivirus:true,TempoReal:true,Adulteracao:true,...overrides});
assert.equal(projectDefender(null),null);assert.equal(projectDefender(sample(1,{ColetaUtc:'invalid'})),null);assert.equal(projectDefender(sample(1,{Modo:'invalid',Servico:'true',Antivirus:1,TempoReal:null,Adulteracao:null})),null);
const a=projectDefender(sample(1)), b=projectDefender(sample(2,{TempoReal:false,Adulteracao:null}));
assert.deepEqual(b.flags,[true,true,false,null]);assert.equal(compareDefender(null,b),null);assert.equal(compareDefender(b,a),null);
assert.equal(compareDefender(a,b).length,2);assert.match(compareDefender(a,b)[1].note,/não confirma perda ou recuperação/);
assert.match(defenderGuidance(b),/Proteção em tempo real/);assert.match(defenderGuidance(b),/Indicadores não confirmados: Proteção contra adulteração/);
assert.match(defenderGuidance(projectDefender(sample(3,{Modo:'Passive Mode',TempoReal:false}))),/Pode ser legítimo/);
assert.match(defenderGuidance(projectDefender(sample(3,{Modo:null}))),/Modo não confirmado/);
window.setDesktopDefender(sample(1),null);renderDefenderObservation({timeout:false});assert.equal(byId('defender-changes-list').children.length,0);
clearDefenderObservation('pending');assert.equal(currentDefender,null);assert.notEqual(previousDefender,null);
window.setDesktopDefender(sample(2,{TempoReal:false,Adulteracao:null}),null);renderDefenderObservation({timeout:false});assert.equal(byId('defender-changes-list').children.length,2);
window.setDesktopDefender(sample(3),null);renderDefenderObservation({timeout:true});assert.equal(previousDefender,null);
window.setDesktopDefender(sample(4),null);renderDefenderObservation({timeout:false});assert.equal(byId('defender-changes-list').children.length,0);
clearDefenderObservation('pending');window.setDesktopDefender(null,'unavailable');renderDefenderObservation({timeout:false});assert.equal(previousDefender,null);
cyclePending=false;window.setDesktopDefender(sample(5),null);assert.equal(currentDefender,null);
const rule=(state)=>({state,title:state,category:'Hardware',value:'—'});const rules=['desconhecido','saudavel','atencao','critico','pending'].map(rule);
assert.deepEqual(alertProjection(rules).map(x=>x.state),['critico','atencao','desconhecido']);
renderAlertCenter({at:at(6),critical:1,attention:1,known:13,timeout:true},rules);assert.equal(byId('alert-center-list').children.length,3);assert.match(byId('alert-center-status').text,/tempo limite/);assert.equal(byId('alert-center-list').children[2].children[1].value,'Não confirmado');
clearAlertCenter('pending');assert.equal(byId('alert-center-list').children.length,0);console.log('ALERT_DEFENDER_FIXTURES_OK');`;
vm.runInNewContext(prefix+'\n//'+block+'\n'+setter+'\n'+fixture,{assert,console});
