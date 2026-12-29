'use strict';
async function exercise(){
  const by=id=>document.getElementById(id),ok=(v,label)=>{if(!v)throw Error(label);};
  const set=(id,v)=>{by(id).value=v;by(id).dispatchEvent(new Event(id==='lift'?'input':'change',{bubbles:true}));};
  const click=id=>{ok(by(id)&&!by(id).disabled,'Expected active '+id);by(id).click();};
  const fit=()=>{
    ok(document.documentElement.scrollWidth<=innerWidth+1,'Page overflow');
    for(const p of document.querySelectorAll('aside,article,table,details,select'))
      if(p.clientWidth)ok(p.scrollWidth<=p.clientWidth+1,p.tagName+' overflow');
  };
  let exported;
  window.confirm=()=>true;
  URL.createObjectURL=blob=>{exported=blob;return 'blob:null/';};
  HTMLAnchorElement.prototype.click=()=>{};
  const save=async()=>{click('save');return exported.text();};
  async function load(text){
    const dt=new DataTransfer();dt.items.add(new File([text],'trial.json'));
    by('file').files=dt.files;await by('file').onchange({target:by('file')});
  }
  fit();ok(by('save').disabled&&by('lock').disabled,'No observations');
  click('agree');set('lift',20);click('lock');fit();
  ok(by('assign').disabled,'Permission required');
  for(let j=0;j<8;j++){
    click('consent');click('assign');
    for(let i=2*j;i<2*j+2;i++){
      set('pick',i);
      ok(by('form').innerText.includes('-nsj-otemachi-'),'Flag visible');
      ok(by('a').disabled && by('close').disabled,'Private responses gated');
      const shared=by('form').innerText.includes('-nsj-otemachi-pair');
      set('access',shared&&j===3?'failed':'both');click('day');
      const details=document.querySelectorAll('details');
      details[0].open=true;set('a','yes');
      ok(by('close').disabled,'Need both replies');
      details[1].open=true;set('b',shared?'yes':j===1?'missing':'no');fit();
      ok(!details[0].open,'Private answers separate');
      click('close');
      if(i<15)ok(!by('results').innerText.includes('Joint requests'),'No early result');
    }
  }
  ok(by('decision').innerText.includes('check access') && by('results').innerText.includes('8 / 8'),'Hold despite interest');
  const complete=await save();fit();
  click('clear');window.confirm=()=>false;await load(complete);ok(by('study').hidden,'Cancel import');
  window.confirm=()=>true;await load(complete);ok(await save()===complete,'Lossless restore');
  set('pick',JSON.parse(complete).rows.findIndex(r=>r.access==='failed'));
  click('withdraw');
  ok(by('decision').innerText.includes('check access')&&by('results').innerText.includes('Withdrawal erased'),'Hold after deleting failed session');
  const erased=await save();
  ok(!erased.includes('failed'),'No retained failure record');
  click('clear');await load(erased);
  ok(by('decision').innerText.includes('check access'),'Hold after restoring anonymized result');
  await load(complete);
  ok(by('feedback').className==='error','Reject stale backup');
  click('stop');ok(!by('hold').hidden,'Safety hold');fit();
  click('clear');await load(complete);window.scrollTo(0,0);
  ok(performance.getEntriesByType('resource').every(r=>r.name.startsWith('file:')),'Unexpected network');
  document.documentElement.dataset.result='passed';
  if(window!==parent)parent.postMessage('passed','*');
}
require('./offline_browser.cjs')(exercise,'SharedSample',['SharedSample.js'],'sample',process.env.SAMPLE_CAPTURE_DIR);
