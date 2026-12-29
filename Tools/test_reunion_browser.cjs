'use strict';
// Only synthetic values in an isolated local copy. No file leaves the browser.
async function exercise(){
  const by=id=>document.getElementById(id);
  const ok=(test,label)=>{if(!test)throw Error(label);};
  const action=a=>document.querySelector('[data-action="'+a+'"]');
  const slot=i=>document.querySelector('[data-slot="'+i+'"]').click();
  const click=a=>{ok(action(a)&&!action(a).disabled,'Not available '+a);action(a).click();};
  const set=(k,v)=>{
    const f=by('value-'+k);ok(f,'Missing '+k);f.value=v;
    f.dispatchEvent(new Event('change',{bubbles:true}));
  };
  const fit=()=>{
    ok(document.documentElement.scrollWidth<=innerWidth+1,'Page overflow');
    for(const el of document.querySelectorAll('article,aside,.check,.stations,#slots,table,select')){
      if(el.clientWidth>0)ok(el.scrollWidth<=el.clientWidth+1,el.tagName+' overflow '+el.className+' '+el.id);
    }
  };
  const upload=async text=>{
    const list=new DataTransfer();list.items.add(new File([text],'reunion.json'));
    by('file').files=list.files;
    await by('file').onchange({target:by('file')});
  };
  let exported;
  URL.createObjectURL=blob=>{exported=blob;return 'blob:null/';};
  HTMLAnchorElement.prototype.click=()=>{};
  window.confirm=()=>true;
  const save=async()=>{by('save').click();return exported.text();};
  const plan=(compare=false,price=0)=>{
    by('design').value=compare?'compare':'pilot';by('price').value=String(price);
    ok(by('lock').disabled,'Review rule required');by('agree').click();by('lock').click();
    ok(by('setup').hidden && !by('live').hidden && exported,'Lock creates file');fit();
  };
  const start=()=>{
    ok(action('start').disabled,'Permission before reveal');by('permission').click();
    click('start');ok(action('finish').disabled,'Unknown cannot pass');fit();
  };
  const pass=()=>{
    set('paired','yes');set('split','yes');click('clock');click('arrive');click('meet');
    ok(by('value-met').value==='yes'&&by('value-elapsed').value!=='','Meeting timed');
    set('elapsed',222);set('after',223);
    ok(by('feedback').classList.contains('error'),'Reject reversed intervals');
    set('after',67);
    for(const key of ['same','both','unaided','kept','off'])set(key,'yes');
    ok(!action('finish').disabled,'Optional answers can remain skipped');fit();
  };
  fit();ok(by('save').disabled && by('live').hidden,'No mock observations');
  plan(true,1299);
  const original=await save();
  ok(JSON.parse(original).rows.length===16,'Balanced comparison plan');
  slot(2);ok(!action('start'),'Cannot pick and choose');click('next');
  start();pass();set('intent','one');click('finish');
  const completed=await save();
  const d=JSON.parse(completed);
  ok(d.rows[0].elapsed===222 && d.rows[0].after===67 && d.rows[0].intent==='one','Export preserves entries');
  await upload(original);
  ok(by('feedback').classList.contains('error'),'Protect completed assignment');
  await upload('{"bogus":true}');
  ok(by('feedback').classList.contains('error'),'Reject foreign JSON');
  by('clear').click();window.confirm=()=>false;
  await upload(completed);ok(by('live').hidden,'Cancel restore');window.confirm=()=>true;
  await upload(completed);ok(await save()===completed,'Exact restore');
  start();set('paired','yes');set('split','yes');set('met','no');set('barrier','wait');
  click('finish');click('next');click('miss');click('next');start();click('lost');fit();
  for(let i=4;i<16;i++){click('next');click('miss');}
  ok(by('verdict').innerText.includes('Investigate') && by('summary').innerText.includes('Standard ·'),'Results at fixed endpoint');fit();
  by('clear').click();
  for(const k of ['kept','off']){
    plan();start();ok(!by('value-intent'),'Price opt out');
    set('paired','yes');window.confirm=()=>false;set(k,'no');
    ok(by('hold').hidden && by('value-'+k).value==='unknown','Cancelled failure');
    window.confirm=()=>true;set(k,'no');ok(!by('hold').hidden,'Stop study');fit();
    const held=await save();click('withdraw');
    const erased=JSON.parse(await save());
    ok(erased.holds[k] && !('paired'in erased.rows[0]),'Withdrawal deletes answers, keeps hold');
    await upload(held);ok(by('feedback').classList.contains('error'),'Protect withdrawal');
    slot(1);ok(!action('start'),'No further sessions');fit();by('clear').click();
  }
  plan(false,999);start();set('paired','yes');set('split','yes');fit();window.scrollTo(0,0);
  ok(performance.getEntriesByType('resource').every(r=>r.name.startsWith('file:')),'Nonlocal request');
  document.documentElement.dataset.result='passed';
  if(window!==parent)parent.postMessage('passed','*');
}
require('./offline_browser.cjs')(exercise,'Reunion',['Reunion.js'],'reunion',process.env.REUNION_CAPTURE_DIR);
