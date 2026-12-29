'use strict';
async function exercise(){
  const by=id=>document.getElementById(id),ok=(v,label)=>{if(!v)throw Error(label);};
  const click=id=>{ok(by(id)&&!by(id).disabled,'Unavailable '+id);by(id).click();};
  const set=(id,v)=>{by(id).value=v;by(id).dispatchEvent(new Event(id.startsWith('time')?'input':'change',{bubbles:true}));};
  const fit=()=>{
    ok(document.documentElement.scrollWidth<=innerWidth+1,'Page overflow');
    for(const el of document.querySelectorAll('article,aside,select,.tiles,.clock,button'))
      if(el.clientWidth)ok(el.scrollWidth<=el.clientWidth+1,'Overflow in '+(el.id||el.tagName));
  };
  let saved;
  URL.createObjectURL=blob=>{saved=blob;return 'blob:null/';};
  HTMLAnchorElement.prototype.click=()=>{};
  const save=async()=>{click('save');return saved.text();};
  async function load(text){
    const dt=new DataTransfer();dt.items.add(new File([text],'unused.json'));
    by('file').files=dt.files;await by('file').onchange({target:by('file')});
  }
  const assign=()=>{ok(by('assign').disabled,'Consent required');click('consent');click('assign');};
  const finish=()=>{set('out','finish');ok(by('lock').disabled,'No automatic replay');set('again','other');click('verified');click('lock');};
  window.confirm=()=>true;
  fit();ok(by('plan').disabled&&by('save').disabled,'No study');
  click('ready');click('plan');
  ok(JSON.parse(await saved.text()).rows.length===0,'No sample observations');
  assign();fit();
  ok(!by('split')&&!by('answer0'),'Solo observation');
  click('first');click('first');click('start0');
  ok(by('save').disabled&&by('restore').disabled,'Live clock blocks stale exports');
  click('board0');ok(by('time0').value!=='','Timer retained');
  set('time0',1201);ok(by('save').disabled,'No late boards');set('time0',44);
  click('wrong');finish();
  ok(by('stats').innerText.includes('44 s'),'Observed wait');
  for(let j=1;j<5;j++){assign();finish();}
  ok(by('enroll').hidden&&by('stats').innerText.includes('4 / 5'),'Five solo assignments');
  const solo=await save();fit();
  click('clear');window.confirm=()=>false;await load(solo);ok(by('study').hidden,'Declined import');
  window.confirm=()=>true;await load(solo);ok(await save()===solo,'Round-trip');
  click('clear');set('mode','pair');click('ready');click('plan');
  assign();click('start0');click('start1');click('cancel0');click('board1');
  ok(!by('time0').value&&by('time1').value!==''&&!by('save').disabled,'Independent platform timers');
  set('time0',35);set('time1',51);click('early');click('help');fit();
  ok(!by('question0')&&!document.body.innerText.includes('12.99'),'No price during observation');
  finish();ok(by('question0').hidden&&!by('answer0').value,'No price without permission');
  by('question0').closest('details').open=true;click('allow0');set('answer0','yes');fit();
  click('allow0');ok(by('question0').hidden&&!by('answer0').value,'Removed price consent');
  click('allow0');set('answer0','yes');
  by('question1').closest('details').open=true;click('allow1');set('answer1','yes');click('close');
  const earlier=await save();click('withdraw');await load(earlier);
  ok(by('message').className==='error','Reject stale export');
  const gone=await save();
  ok(!gone.includes('prices')&&!gone.includes('early')&&!gone.includes('seconds'),'Erase both');
  for(let j=1;j<20;j++){
    assign();
    if(j===2){set('out','join');click('verified');click('lock');}
    else{finish();click('close');}
  }
  ok(by('stats').innerText.includes('18 / 20')&&by('stats').innerText.includes('0 / 40'),'Keep withdrawals and missed starts');
  fit();click('stop');ok(!by('halt').hidden,'Hold overrides counts');
  const stop=await save();click('clear');await load(stop);ok(!by('halt').hidden,'Persistent hold');
  click('clear');ok(!by('entry').textContent&&!by('stats').textContent,'No retained observation');
  ok(performance.getEntriesByType('resource').every(r=>r.name.startsWith('file:')),'Unexpected remote request');
  document.documentElement.dataset.result='passed';
  if(window!==parent)parent.postMessage('passed','*');
}
require('./offline_browser.cjs')(exercise,'Wayfinding',['Wayfinding.js'],'wayfinding',process.env.WAYFINDING_CAPTURE_DIR);
