const fs=require('node:fs'), assert=require('node:assert/strict'), vm=require('node:vm');
const js=fs.readFileSync('desktop/SentinelCore.Desktop/dashboard.js','utf8');
const slice=(a,b)=>js.slice(js.indexOf(a),js.indexOf(b,js.indexOf(a)));
const prefix=`const elements=new Map();function byId(id){if(!elements.has(id))elements.set(id,{children:[],replaceChildren(...x){this.children=x}});return elements.get(id)}
function text(id,v){byId(id).text=v}function node(tag,value,css){return {tag,value,css,children:[],append(...x){this.children.push(...x)}}}
const timestamp=v=>v??'Desconhecido';`;
const fixture=`const end=Date.parse('2026-12-08T12:00:00Z'), iso=ms=>new Date(ms).toISOString();
const item={at:iso(end),duration:6000,timeout:false};
const rules=catalogue.map(([id])=>({id,state:'saudavel',at:iso(end-1000)}));
const change=(id,fields)=>rules.map(r=>r.id===id?{...r,...fields}:r);
const d=projectDefender({Schema:1,ColetaUtc:iso(end+100),Modo:'Normal',Servico:true,Antivirus:true,TempoReal:true,Adulteracao:true});
let p=protectionPosture(item,rules,d);assert.equal(p.nativeKnown,4);assert.equal(p.supplementalKnown,5);assert.equal(p.review.length,0);assert.equal(p.disabled.length,0);
renderProtectionPosture(item,rules,d);assert.match(byId('posture-list').children[0].children[1].value,/Não comprova/);
p=protectionPosture(item,change('SEC-004',{state:'desconhecido'}),d);assert.equal(p.nativeKnown,3);assert.deepEqual(p.missing,['SEC-004']);assert.equal(p.review.length,0);
p=protectionPosture(item,change('SEC-003',{state:'critico'}),{...d,flags:[true,true,false,null]});assert.deepEqual(p.review,['SEC-003']);assert.deepEqual(p.disabled,['Proteção em tempo real']);assert.equal(p.supplementalKnown,4);assert.equal(p.unknownFlags.length,1);
const passive={...d,mode:'Passive Mode',flags:[true,false,false,true]};p=protectionPosture(item,rules,passive);assert.equal(p.disabled.length,0);renderProtectionPosture(item,rules,passive);assert.match(byId('posture-list').children[0].children[1].value,/não identifica o produto principal/);
for(const at of [iso(end-1),iso(end+6001),'invalid'])assert.equal(protectionPosture(item,rules,{...d,at}).supplementalKnown,0);
assert.equal(protectionPosture(item,rules,null).supplementalKnown,0);assert.equal(protectionPosture(item,rules,{...d,flags:[true]}).supplementalKnown,0);assert.equal(protectionPosture(item,rules,{...d,flags:[1,'true',true,false]}).supplementalKnown,3);
for(const at of [iso(end-6001),iso(end+1),null])assert.equal(protectionPosture(item,change('SEC-001',{at}),d).nativeKnown,3);
assert.equal(protectionPosture(item,change('SEC-004',{id:'SEC-001'}),d).nativeKnown,2);
for(const bad of [null,{...item,timeout:true},{...item,at:'bad'},{...item,duration:-1}])assert.equal(protectionPosture(bad,rules,d),null);
renderProtectionPosture({...item,timeout:true},rules,d);assert.equal(byId('posture-list').children.length,0);assert.match(byId('posture-status').text,/tempo limite/);
renderProtectionPosture(item,rules,d);clearProtectionPosture('pending');assert.equal(byId('posture-list').children.length,0);assert.equal(byId('posture-overview').text,'pending');
console.log('PROTECTION_POSTURE_FIXTURES_OK');`;
vm.runInNewContext(prefix+'\n'+slice('const catalogue =','const stateLabels =')+'\n'+slice('const defenderModes=','function defenderGuidance(')+'\n'+slice('// PROT-04B/05B/06B:','// Supplemental Defender status')+'\n'+fixture,{assert,console,window:{}});
