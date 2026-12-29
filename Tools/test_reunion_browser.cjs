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
    for(const el of document.querySelectorAll('article,aside,.check,.stations,#slots,table,select,details,.opinions')){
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
  const roleClick=(role,action)=>{
    const section=by('survey-'+role);
    section.open=true;
    const button=section.querySelector('[data-action="'+action+'"]');
    ok(button,'Private interview action');button.click();
  };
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
  start();pass();set('intent','one');
  const legacy=JSON.parse(await save());legacy.version='nsj-reunion/1';
  for(const k in legacy.rows[0])if(/^(host|guest)/.test(k))delete legacy.rows[0][k];
  by('clear').click();await upload(JSON.stringify(legacy));
  ok(!action('finish').disabled && by('value-intent').value==='one','Existing observation restored');
  ok(!by('value-hostTiming') && !by('value-guestMarker'),'No inferred permission');
  roleClick('host','allow');
  ok(!by('value-guestReason') && by('value-hostReason').value==='unknown','One participant only');
  set('hostReason','yes');set('hostMarker','no');set('hostTiming','unsure');fit();
  roleClick('guest','allow');
  ok(!by('survey-host').open && by('survey-guest').open,'Only selected passenger visible');
  set('guestMarker','declined');set('guestTiming','unseen');set('guestReason','none');fit();
  click('finish');
  ok(by('summary').innerText.includes('1 / 32 shared trips')&&by('summary').innerText.includes('1 no reason'),
    'Personal reasons use the planned people denominator');
  ok(!by('survey-host').open && !by('survey-guest').open,'Conceal after finish');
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
  slot(0);roleClick('host','remove');
  const retained=JSON.parse(await save()).rows[0];
  ok(retained.guestTiming==='unseen' && retained.hostReason==='unknown' && retained.intent==='one','Delete private answers only');
  await upload(completed);ok(by('feedback').classList.contains('error'),'No deleted role restoration');
  click('next');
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
  plan(false,0);start();pass();roleClick('host','allow');set('hostTiming','declined');
  ok(!by('value-intent') && by('value-hostTiming').getAttribute('aria-label').includes('Host'),'Optional outside price test');
  fit();by('survey-host').scrollIntoView({block:'center'});
  await new Promise(resolve=>setTimeout(resolve,320));
  const target=by('value-hostMarker'),box=target.getBoundingClientRect();
  ok(document.elementFromPoint(box.x+8,box.y+8)===target,'Visible unobstructed marker input');
  if(window===parent)window.scrollTo(0,0);
  ok(performance.getEntriesByType('resource').every(r=>r.name.startsWith('file:')),'Nonlocal request');
  document.documentElement.dataset.result='passed';
  if(window!==parent)parent.postMessage('passed','*');
}
require('./offline_browser.cjs')(exercise,'Reunion',['Reunion.js'],'reunion',process.env.REUNION_CAPTURE_DIR);
