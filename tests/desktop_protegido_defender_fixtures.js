const fs=require('node:fs'), assert=require('node:assert/strict'), vm=require('node:vm');
const js=fs.readFileSync('desktop/SentinelCore.Desktop/dashboard.js','utf8');
const slice=(a,b)=>js.slice(js.indexOf(a),js.indexOf(b,js.indexOf(a)));
const prefix=`const elements=new Map();function byId(id){if(!elements.has(id))elements.set(id,{children:[],className:'',replaceChildren(...x){this.children=x}});return elements.get(id)}
function text(id,v){byId(id).text=v}
const catalogue=[['SEC-002','Antivírus','Segurança','security']];
let selectedFilter='Todos';
// WSC bom isolado: mesmo assim o cartao nao pode dizer Protegido.
const ruleData=() => ({id:'SEC-002',category:'Segurança',state:'saudavel'});
const stateLabels={saudavel:['Tudo certo','good']};
function renderCollectionProgress(){}
function ruleElement(){return {}}`;
const fixture=`
renderRules();assert.equal(byId('metric-antivirus').text,'Verificando…');
window.setDesktopProtection('atencao');assert.equal(byId('metric-antivirus').text,'Atenção necessária');
assert.equal(byId('sub-antivirus').text,'Confira em Segurança');
window.setDesktopProtection('desconhecido');assert.equal(byId('metric-antivirus').text,'Não foi possível verificar');
window.setDesktopProtection('protegido');assert.equal(byId('metric-antivirus').text,'Protegido');
assert.equal(byId('metric-antivirus').className,'value good');
for(const bad of [null,undefined,'saudavel','Protegido',true,{}]){window.setDesktopProtection(bad);assert.notEqual(byId('metric-antivirus').text,'Protegido');}
console.log('PROTEGIDO_DEFENDER_FIXTURES_OK');`;
vm.runInNewContext(prefix+'\n'+slice('let hostProtection=null;','const byId')+'\n'+slice('function renderRules() {',"for (const button of document.querySelectorAll('[data-rule-filter]'))")+'\n'+slice('// AUD-71: only the host-combined','// DESK-09E/F:')+'\n'+fixture,{assert,console,window:{}});
