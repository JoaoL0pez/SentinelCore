const fs=require('node:fs'),assert=require('node:assert/strict'),vm=require('node:vm');
const script=fs.readFileSync('desktop/SentinelCore.Desktop/visual_preferences.js','utf8');
const key='sentinelcore.visual.v1';
const good='{"schema":1,"theme":"light","effects":"static"}';
function run(raw=null, options={}) {
  const make=(value)=>({value,checked:false,disabled:true,textContent:'',handlers:{},hidden:false,closest(){return this.hidden;},addEventListener(n,f){this.handlers[n]=f;}});
  const elems=Object.fromEntries(['visual-preferences-status','visual-preferences-save','visual-preferences-reset','theme-status'].map(k=>[k,make()]));
  const themes=['dark','light'].map(make),effects=['full','balanced','static'].map(make);themes[0].checked=effects[0].checked=true;
  const root={dataset:{theme:'dark',effects:'full'}};let writes=0,reads=0,removes=0,updates=0;
  const storage={getItem(k){assert.equal(k,key);reads++;if(options.failRead)throw Error();return raw;},setItem(k,v){assert.equal(k,key);writes++;if(options.failWrite)throw Error();raw=v;},removeItem(k){assert.equal(k,key);removes++;if(options.failRemove)throw Error();raw=null;}};
  vm.runInNewContext(script,{location:{href:options.href||'https://sentinelcore.invalid/index.html'},window:options.mock?{}:{chrome:{webview:{}}},document:{documentElement:root,getElementById:k=>elems[k],querySelectorAll:q=>q.includes(',')?[...themes,...effects]:q.includes('theme')?themes:effects},localStorage:storage,themeNames:{dark:'Escuro',light:'Claro'},updateEffectsStatus(){updates++;}});
  return {root,elems,themes,effects,click(name,trusted=true){elems['visual-preferences-'+name].handlers.click({isTrusted:trusted});},get raw(){return raw;},get reads(){return reads;},get writes(){return writes;},get removes(){return removes;},get updates(){return updates;},get status(){return elems['visual-preferences-status'].textContent;}};
}
let r=run(good);assert.equal(r.root.dataset.theme,'light');assert.equal(r.root.dataset.effects,'static');assert.equal(r.themes[1].checked,true);assert.equal(r.effects[2].checked,true);assert.equal(r.writes,0);assert.equal(r.updates,1);
for(const bad of ['{}','null','{"schema":2,"theme":"light","effects":"static"}',good.replace('"schema":1','"schema":1,"schema":1'),good.replace('"light"','"invalid"'),good+' ','x'.repeat(129),good.replace('"effects":"static"','"effects":"static","minutes":5')]) {r=run(bad);assert.equal(r.root.dataset.theme,'dark');assert.equal(r.raw,bad);assert.equal(r.writes,0);assert.equal(r.removes,0);}
r=run();r.root.dataset.theme='light';r.root.dataset.effects='static';r.click('save',false);assert.equal(r.writes,0);r.elems['visual-preferences-save'].hidden=true;r.click('save');assert.equal(r.writes,0);r.elems['visual-preferences-save'].hidden=false;r.click('save');assert.equal(r.raw,good);r.click('reset',false);assert.equal(r.raw,good);r.click('reset');assert.equal(r.raw,null);assert.equal(r.root.dataset.theme,'dark');assert.equal(r.root.dataset.effects,'full');
r=run(good,{failRemove:true});r.click('reset');assert.equal(r.raw,good);assert.match(r.status,/confirmada/);r=run(null,{failWrite:true});r.click('save');assert.equal(r.raw,null);assert.match(r.status,/confirmar/);
r=run(good,{failRead:true});assert.equal(r.root.dataset.theme,'dark');assert.match(r.status,/indispon/);
for(const options of [{mock:true},{href:'https://other.invalid/index.html'}]){r=run(good,options);assert.equal(r.reads,0);assert.equal(r.elems['visual-preferences-save'].disabled,true);}
console.log('VISUAL_PREFERENCES_FIXTURES_OK');
