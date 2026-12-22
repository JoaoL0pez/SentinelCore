const fs=require('node:fs'), assert=require('node:assert/strict'), vm=require('node:vm');
const js=fs.readFileSync('desktop/SentinelCore.Desktop/dashboard.js','utf8');
const block=js.slice(js.indexOf('const eventChannels='),js.indexOf('const startupStates='));
const prefix=`const elements=new Map();function byId(id){if(!elements.has(id))elements.set(id,{value:id==='events-period'?'7':'all',children:[],replaceChildren(...x){this.children=x},addEventListener(){}});return elements.get(id)}
function text(id,v){byId(id).text=v}function node(tag,value,css){return {tag,value,css,children:[],append(...x){this.children.push(...x)}}}
const timestamp=v=>v;const window={};const softwareStates={consultada:'consultada',parcial:'parcial',indisponivel:'indisponível'};`;
const fixture=`const end=Date.parse('2026-12-08T12:00:00Z'), at=ms=>new Date(ms).toISOString();
const row=(id,ms,overrides={})=>({Canal:'System',Provedor:'EventLog',Id:id,Nivel:2,HorarioUtc:at(ms),...overrides});
const sample=(rows,states=['consultada','consultada'])=>({Schema:1,ColetaUtc:at(end),InicioUtc:at(end-7*86400000),Fontes:[{Canal:'System',Estado:states[0]},{Canal:'Application',Estado:states[1]}],Eventos:rows});
const a=row(6008,end-1000),b=row(6008,end-2000),c=row(6008,end-3000,{Nivel:1});
assert.equal(eventRecurrences([a,a]).length,0); assert.equal(eventRecurrences([a,b,c])[0].count,3); assert.equal(eventRecurrences([a,b,c])[0].level,1);
assert.equal(eventRecurrences([a,row(6008,end-2000,{Canal:'Application'}),row(6008,end-2000,{Provedor:'Other'})]).length,0);
assert.equal(eventRecurrences([a,b,c,row(1,end-1000,{Nivel:2}),row(1,end-2000,{Nivel:2})])[0].id,6008);
assert.match(eventInvestigation(eventRecurrences([a,b])[0]),/Não determina a causa/);assert.match(eventInvestigation({channel:'Application',provider:'EventLog',id:6008}),/repetição não confirma/);
window.setDesktopEvents(sample([a,b,c]),null);assert.equal(byId('events-recurrence-list').children.length,1);assert.match(byId('alert-event-recurrence').text,/1 grupo/);
byId('events-channel').value='Application';renderEvents(true);assert.equal(byId('events-recurrence-list').children.length,0);assert.match(byId('alert-event-recurrence').text,/1 grupo/);byId('events-channel').value='all';
window.setDesktopEvents(sample([a,row(6008,end-2*86400000)],['parcial','consultada']),null);assert.match(byId('events-recurrence-status').text,/Cobertura incompleta/);byId('events-period').value='1';renderEvents(true);assert.equal(byId('events-recurrence-list').children.length,0);byId('events-period').value='7';
const many=Array.from({length:12},(_,i)=>[row(i,end-1000),row(i,end-2000)]).flat();window.setDesktopEvents(sample(many),null);assert.equal(byId('events-recurrence-list').children.length,10);assert.match(byId('events-recurrence-status').text,/12 grupo/);
window.setDesktopEvents(sample([...many,...many]),null);eventsPage=1;renderEvents();assert.equal(byId('events-recurrence-list').children.length,10);
window.setDesktopEvents(null,'pending');assert.equal(byId('events-recurrence-list').children.length,0);assert.match(byId('alert-event-recurrence').text,/Aguardando/);
window.setDesktopEvents(sample([a,b]),'timeout');assert.match(byId('alert-event-recurrence').text,/Tempo limite/);assert.equal(byId('events-recurrence-list').children.length,0);
for(const bad of [sample([a,row(6008,end+1)]),sample([a,row(6008,end-2000,{Provedor:' '})]),sample(Array(101).fill(a)),sample([a,b],['indisponivel','consultada'])]){window.setDesktopEvents(bad,null);assert.equal(eventsSnapshot,null);assert.equal(byId('events-recurrence-list').children.length,0);}
window.setDesktopEvents(sample([]),null);assert.match(byId('events-recurrence-status').text,/0 grupo/);assert.match(byId('events-recurrence-status').text,/Não comprova ausência/);
console.log('EVENT_RECURRENCE_FIXTURES_OK');`;
vm.runInNewContext(prefix+'\n'+block+'\n'+fixture,{assert,console});
