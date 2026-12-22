const fs=require('node:fs'), assert=require('node:assert/strict'), vm=require('node:vm');
const js=fs.readFileSync('desktop/SentinelCore.Desktop/dashboard.js','utf8');
const block=js.slice(js.indexOf('// DESK-11F/G/H:'),js.indexOf('function renderHistoryChart('));
const prefix=`const elements=new Map();function byId(id){if(!elements.has(id))elements.set(id,{children:[],replaceChildren(...x){this.children=x}});return elements.get(id)}
function text(id,v){byId(id).text=v}function node(tag,value,css){return {tag,value,css,children:[],append(...x){this.children.push(...x)}}}
const timestamp=v=>v,stateLabels={critico:['Crítico'],atencao:['Atenção'],saudavel:['Sem alerta']};`;
const fixture=`const base=Date.parse('2026-12-08T12:00:00Z'), minute=60000, iso=ms=>new Date(ms).toISOString();
const ids=['CPU-001','RAM-001','DISK-001','SVC-001','SVC-002','SVC-003','SEC-001','NET-001','SEC-002','SEC-003','SEC-004','NET-002','NET-003','NET-004'];
const make=(offset,metrics=[60,85,40],states={},extra={})=>{
  const end=base+offset*minute, at=iso(end-1000);
  const rules=ids.map(id=>({id,title:id,state:states[id]??'saudavel',at}));
  return [{at:iso(end),measured:at,duration:4000,timeout:false,known:14,cpu:metrics[0],ram:metrics[1],disk:metrics[2],...extra},rules];
};
const add=(rows,...args)=>appendTrendCycle(rows,...make(...args));
const build=(a,b,c)=>[a,b,c].reduce((rows,args)=>add(rows,...args),[]);
let rows=build([0,[60,85,40],{'RAM-001':'atencao','SVC-001':'critico','SVC-002':'atencao'}],
  [3,[65,85,35],{'RAM-001':'atencao','SVC-001':'atencao','SVC-002':'atencao','SVC-003':'atencao'}],
  [6,[70,85,30],{'RAM-001':'atencao','SVC-001':'atencao','NET-004':'atencao'}]);
let p=projectTrendWindow(rows);assert.deepEqual(p.metrics.map(x=>x.state),['adverse','observed','adverse']);
assert.equal(p.metrics[0].delta,10);assert.equal(p.metrics[2].delta,-10);
assert.deepEqual(p.conditions.map(x=>[x.id,x.state]),[['RAM-001','persistent'],['SVC-001','persistent'],['SVC-002','cleared'],['SVC-003','point'],['NET-004','new']]);assert.equal(p.comparable,14);
assert.equal(projectTrendWindow(rows.slice(0,2)),null);
assert.equal(projectTrendWindow(build([0],[1],[2])).metrics.every(m=>m.state==='insufficient'),true);
assert.equal(projectTrendWindow(build([0,[60,60,40]],[3,[80,50,20]],[6,[70,60,30]])).metrics.every(m=>m.state==='observed'),true);
assert.equal(projectTrendWindow(build([0,[0,0,100]],[3,[5,5,95]],[6,[9,10,90]])).metrics.map(m=>m.state).join(','),'observed,adverse,adverse');
assert.equal(projectTrendWindow(build([0,[0,0,0]],[3,[null,0,0],{'CPU-001':'desconhecido'}],[6,[100,0,0]])).metrics[0].state,'insufficient');
assert.equal(projectTrendWindow(build([0],[3,undefined,{'SVC-001':'desconhecido'}],[6])).comparable,13);
assert.equal(projectTrendWindow(build([0],[3],[6,undefined,{}, {measured:iso(base)}])).metrics.every(m=>m.state==='insufficient'),true);
assert.equal(add(rows,6).length,0);assert.equal(add(rows,5).length,0);assert.equal(add(rows,27).length,1);
assert.equal(add(rows,7,undefined,{}, {timeout:true}).length,0);assert.equal(add(rows,7,undefined,{}, {known:0}).length,0);
assert.equal(appendTrendCycle(rows,null,undefined).length,0);assert.equal(appendTrendCycle(rows,make(7)[0],undefined).length,0);
assert.equal(add(rows,7).length,3);assert.equal(add(rows,7)[0].end,base+3*minute);
let [item,rules]=make(9);rules[0].at=iso(base+8*minute);p=projectTrendWindow(appendTrendCycle(rows,item,rules));assert.equal(p.metrics[0].state,'insufficient');assert.equal(p.comparable,13);
trendWindow=rows.slice(0,2);renderTrendWindow(...make(6,[70,85,30],{'RAM-001':'atencao','SVC-001':'atencao','NET-004':'atencao'}));
assert.match(byId('trend-overview').text,/2 variação/);assert.equal(byId('trend-metric-list').children.length,3);assert.equal(byId('trend-condition-list').children.length,5);
clearTrendDisplay('pending');assert.equal(trendWindow.length,3);assert.equal(byId('trend-condition-list').children.length,0);assert.equal(byId('trend-overview').text,'pending');
renderTrendWindow(null,undefined);assert.equal(trendWindow.length,0);assert.match(byId('trend-overview').text,/sequência interrompida/);
console.log('TREND_FIXTURES_OK');`;
vm.runInNewContext(prefix+'\n'+block+'\n'+fixture,{assert,console});
