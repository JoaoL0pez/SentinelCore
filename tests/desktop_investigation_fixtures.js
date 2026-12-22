const fs=require('node:fs'), assert=require('node:assert/strict'), vm=require('node:vm');
const js=fs.readFileSync('desktop/SentinelCore.Desktop/dashboard.js','utf8');
const slice=(a,b)=>js.slice(js.indexOf(a),js.indexOf(b,js.indexOf(a)));
const prefix=`const elements=new Map();function byId(id){if(!elements.has(id))elements.set(id,{children:[],replaceChildren(...x){this.children=x}});return elements.get(id)}
function text(id,v){byId(id).text=v}function node(tag,value,css){return {tag,value,css,children:[],append(...x){this.children.push(...x)}}}
const timestamp=v=>v??'Desconhecido', stateLabels={critico:['Crítico'],atencao:['Atenção'],desconhecido:['Desconhecido'],saudavel:['Saudável']};
let catalogue=[], eventsSnapshot=null;const ruleData=x=>x,ruleElement=x=>x;
function clearAlertCenter(){}function clearDefenderObservation(){}function renderAlertCenter(){}function renderDefenderObservation(){};`;
const fixture=`const end=Date.parse('2026-12-08T12:00:00Z'), iso=ms=>new Date(ms).toISOString();
const rule=(id,state,at=end-3000)=>({id,title:id,category:'Ambiente',state,at:iso(at),value:'x',advice:'Investigar'});
const event=(id,provider,ms,Canal='System')=>({Canal,Provedor:provider,Id:id,Nivel:2,HorarioUtc:iso(ms)});
const pair=(id,provider,channel)=>[event(id,provider,end-8000,channel),event(id,provider,end-9000,channel)];
const sample=(rows,at=end-1000,partial=false)=>({ColetaUtc:iso(at),InicioUtc:iso(at-7*86400000),Fontes:[{Estado:partial?'parcial':'consultada'},{Estado:'consultada'}],Eventos:rows});
const item={at:iso(end),duration:5000,timeout:false,known:13,good:9,attention:3,critical:1};
const rules=[rule('NET-004','atencao'),rule('SVC-001','atencao'),rule('CPU-001','atencao'),rule('DSK-001','critico'),rule('SVC-002','desconhecido'),...Array.from({length:9},(_,i)=>rule('OK-'+i,'saudavel'))];
const prev={at:iso(end-60000),rules:[rule('CPU-001','atencao')]};
const evidence=sample([...pair(7031,'Service Control Manager'),...pair(1014,'Microsoft-Windows-DNS-Client')]);
let c=investigationProjection(item,rules,prev,evidence);assert.equal(c.related.size,2);assert.equal(c.related.get('NET-004')[0].id,1014);assert.equal(c.repeated.has('CPU-001'),true);assert.equal(c.related.has('SVC-002'),false);
for(const wrong of [sample(pair(7031,'Other')),sample(pair(7031,'Service Control Manager','Application')),sample(pair(1000,'Service Control Manager')),sample([event(7031,'Service Control Manager',end-8000)])]) assert.equal(investigationProjection(item,rules,prev,wrong).related.size,0);
for(const bad of [null,sample(evidence.Eventos,end+1),sample(evidence.Eventos,end-5001)]){const x=investigationProjection(item,rules,prev,bad);assert.equal(x.related.size,0);assert.equal(x.eventAt,null);}
assert.equal(investigationProjection(item,[rule('NET-004','atencao',end-5001)],prev,evidence).related.size,0);
assert.match(investigationProjection(item,rules,prev,sample(evidence.Eventos,end-1000,true)).eventCoverage,/Cobertura incompleta/);
assert.equal(investigationProjection(item,rules,{...prev,at:item.at},evidence).repeated.size,0);
assert.equal(investigationProjection({...item,timeout:true},rules,prev,evidence).repeated.size,0);assert.equal(investigationProjection({...item,timeout:true},rules,prev,evidence).related.size,0);
catalogue=rules;previousObservation=prev;eventsSnapshot=evidence;renderSupport(item);
assert.equal(byId('support-list').children.map(x=>x.id).join(','),'DSK-001,CPU-001,NET-004,SVC-001,SVC-002');
assert.equal(byId('investigation-list').children.length,3);assert.match(byId('investigation-overview').text,/Primeira prioridade: DSK-001/);assert.match(byId('investigation-status').text,/não comprova a mesma causa/);
assert.match(byId('investigation-list').children[2].children.map(x=>x.value).join(' '),/1014/);
clearSupport('pending');assert.equal(byId('investigation-list').children.length,0);assert.equal(byId('investigation-overview').text,'pending');
renderSupport({...item,critical:0});assert.equal(byId('investigation-list').children.length,0);assert.match(byId('investigation-status').text,/inconsistente/);
renderSupport(null);assert.equal(previousObservation,null);assert.equal(byId('investigation-list').children.length,0);
catalogue=Array.from({length:14},(_,i)=>rule('OK-'+i,'saudavel'));renderSupport({...item,known:14,good:14,critical:0,attention:0});assert.equal(byId('investigation-list').children.length,0);assert.match(byId('investigation-overview').text,/não comprova saúde global/);
catalogue=[rule('NET-004','desconhecido'),...catalogue.slice(1)];renderSupport({...item,known:13,good:13,critical:0,attention:0});assert.match(byId('investigation-overview').text,/Confirme as condições desconhecidas/);
console.log('INVESTIGATION_FIXTURES_OK');`;
vm.runInNewContext(prefix+'\n'+slice('function eventRecurrences(', 'function renderEventRecurrences(')+'\n'+slice('let previousObservation = null;', '// DESK-09G/H:')+'\n'+slice('// DESK-11C/D/E:', '// DESK-08A/B:')+'\n'+fixture,{assert,console});
