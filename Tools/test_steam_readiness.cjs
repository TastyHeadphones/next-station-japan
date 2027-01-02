'use strict';
const assert=require('node:assert/strict');
const fs=require('node:fs'),path=require('node:path');
const m=require('./SteamReadiness');
const candidate={type:'game',app:999991,build:1234,targets:'both'};
const demo={demoApp:999993,demoBuild:9801};
const clean=m.start(candidate);
const alias=(n,both=true)=>Array.from({length:n},(_,i)=>(both&&i%2?'M':'W')+(i+1)+'/A'+(i+1)+'/N'+(1+i%2)).join(' ');
const setup={pair:alias(2),three:alias(3),four:alias(4),room:alias(17),install:alias(2),cloud:'W1/A1/N1 M2/A1/N1',
    switch:'W1/A1/N1 W1/A2/N1',copy:'W1/A1/N1 W1/A2/N1 M2/A1/N1 M2/A2/N1'};
function observation(id,extra={}){
    const kind=m.checks.find(q=>q.id===id).kind;
    return {id,state:'pass',reference:'QA-17',seats:setup[kind]||'',date:'2024-03-01',
        total:m.isCount(kind)?100:null,success:kind==='joinCount'?98:kind==='returnCount'?30:null,
        confirmed:true,resolved:false,...extra};
}
const add=(d,id,extra)=>{
    const r=observation(id,extra);
    if(m.demoCheck(id)&&r.state==='pass'&&!('demoApp' in r||'demoBuild' in r))Object.assign(r,demo);
    const scenarios=Object.keys(m.criteria(id,d.candidate));
    if(scenarios.length&&r.state==='pass'&&!Object.hasOwn(r,'proof'))
        r.proof=Object.fromEntries(scenarios.map(k=>[k,true]));
    return m.append(d,r);
};
const reject=(id,extra,d=clean)=>assert.throws(()=>add(d,id,extra));
assert.equal(m.report(m.empty()).pending.length,26);
assert.equal(m.report(clean).issues.length,0);
for(const d of [clean,m.empty()])assert.deepEqual(m.restore(m.backup(d)),d);
for(const edit of [{app:480},{app:-1},{build:0},{app:1.3},{build:'1234'},{type:'demo'},{targets:'linux'}])
    assert.throws(()=>m.start({...candidate,...edit}));
assert.throws(()=>m.append(m.empty(),observation('install')));
for(const edit of [{confirmed:false},{date:'2024-02-30'},{date:'2099-03-02'},{reference:'<b>'},{reference:'12345678901234567'},
    {reference:'QA-00'},{phone:'private'},{state:'local'},{resolved:true},{scope:'invalid'},{seats:'X'}])reject('rights',edit);
for(const seats of ['', 'W1/A1/N1 M1/A2/N2','W1/A1/N1 M2/A1/N2','W1/A1/N1 M2/A2/N1',
    'W1/A1/N1 W2/A2/N2','W33/A1/N1 M2/A2/N1','W1/A4/N2 M2/A33/N5','M1/A1/N1 W2/A2/N0'])reject('relay',{seats});
reject('relay',{seats:'M1/A1/N1 W2/A2/N2'},add(clean,'install'));
reject('cloud',{seats:alias(2)});
reject('conflict',{seats:'W1/A1/N1 W1/A1/N2'});
reject('isolation',{seats:alias(2)});
reject('isolation',{seats:'W1/A1/N1 W1/A1/N1'});
reject('load',{seats:alias(16)});
reject('loss',{seats:alias(3)});
reject('voice',{seats:alias(2)});
reject('invites',{seats:alias(2)});
const windows=m.start({...candidate,targets:'windows'});
reject('install',{},windows);
add(windows,'relay',{seats:alias(2,false)});
add(windows,'solo',{seats:alias(1)});
add(windows,'cloud',{seats:'W1/A1/N1 W3/A1/N1'});
for(const [id,minimum] of [['joins',98],['returns',30]]){
    for(const extra of [{success:minimum-1},{success:101},{total:99,success:99},{success:null},{success:99.8},{total:101,success:minimum}])reject(id,extra);
    add(clean,id,{state:'fail',success:0});
    add(clean,id,{state:'blocked',success:null,total:null});
}
const playtest=m.start({...candidate,type:'playtest'});
reject('budget',{},playtest);
assert.equal(m.report(playtest).total,19);
assert.equal(m.report(clean).total,26);
assert.equal(m.report(clean).groups[2].items.length,7);
assert.ok(m.report(clean).groups[2].items.some(q=>q.id==='demoCopy'));
assert.match(m.checks.find(q=>q.id==='voice').detail,/Ōtemachi B2.*B3.*3 m.*12 m/);
assert.ok(!m.report(playtest).pending.some(q=>q.id==='demoCopy'));
for(const state of ['pass','blocked','fail'])reject('demoCopy',{state},playtest);
assert.deepEqual(Object.keys(m.criteria('demoCopy',windows.candidate)),['WCancel','WCopy','WSwitch']);
assert.deepEqual(Object.keys(m.criteria('demoCopy',candidate)),['WCancel','WCopy','WSwitch','MCancel','MCopy','MSwitch']);
const copyWindows=add(windows,'demoCopy',{seats:setup.switch});
assert.deepEqual(m.restore(m.backup(copyWindows)),copyWindows);
assert.throws(()=>m.append(clean,observation('demoCopy')));
for(const seats of ['',setup.switch,'W1/A1/N1 W2/A2/N2 M3/A1/N1 M3/A2/N2',
    'W1/A1/N1 W1/A1/N2 M2/A2/N1 M2/A3/N2','W1/A1/N1 W1/A2/N2 M2/A1/N1 M2/A1/N2',
    'W1/A1/N1 W1/A2/N1 W1/A3/N1 M2/A1/N1','W1/A1/N1 W1/A2/N1 W2/A1/N1 W2/A2/N1',
    setup.copy+' M2/A3/N1'])reject('demoCopy',{seats});
for(const seats of [setup.copy,'W1/A1/N1 W2/A2/N1','W1/A1/N1 W1/A1/N2'])reject('demoCopy',{seats},windows);
add(clean,'demoCopy',{seats:'W1/A1/N1 M2/A3/N2 W1/A2/N1 M2/A4/N2'});
reject('demoCopy',{proof:copyWindows.entries[0].proof});
const copyBlocked=add(clean,'demoCopy',{state:'blocked',seats:''});
reject('demoCopy',{reference:'QA-18'},copyBlocked);
add(copyBlocked,'demoCopy',{reference:'QA-18',resolved:true});
assert.match(m.report(playtest).groups[0].items.find(q=>q.id==='solo').detail,/subscribed Playtest access/);
assert.match(m.report(clean).groups[0].items.find(q=>q.id==='solo').detail,/without Steam/);
// Keep the worksheet aligned with the actual local rehearsal configuration.
const rehearsal=fs.readFileSync(path.join(__dirname,'steam_release.py'),'utf8')
    .split('REHEARSAL_PRODUCTS = {')[1].split('}')[0].match(/\d+/g).map(Number);
assert.equal(rehearsal.length,9);
for(const app of rehearsal){
    for(const type of ['playtest','game']){
        assert.throws(()=>m.start({...candidate,type,app}),/rehearsal/);
        assert.throws(()=>m.restore(JSON.stringify({...clean,candidate:{...candidate,type,app}})),/rehearsal/);
    }
    for(const id of ['demo','demoCopy']){
        reject(id,{...demo,demoApp:app});
        const fake=add(clean,id);
        fake.entries[0].demoApp=app;
        fake.entries[0].scope=fake.entries[0].scope.replace('/demo/'+demo.demoApp+'/', '/demo/'+app+'/');
        assert.throws(()=>m.restore(JSON.stringify(fake)),/demo App ID/);
    }
    assert.equal(m.start({...candidate,build:app}).candidate.build,app);
}
const live={
    invites:['cross','ticket','stay','switch','sender'],
    relay:['route','recovery','fallback'],
    train:['moving','boarding','seat','transfer','terminal'],
    chat:['consent','roster','removal','sharing','location'],
    voice:['permission','filters','levels','range'],
    handoff:['authority','privacy','consent'],
    loss:['election','retry','staleOwner','reunion','exclusion','fallback']
};
for(const d of [clean,playtest]){
    for(const id of ['solo','load',...Object.keys(live)]){
        assert.throws(()=>m.append(d,observation(id)));
        const passed=add(d,id);
        assert.deepEqual(m.restore(m.backup(passed)),passed);
        const record=passed.entries[0];
        if(live[id])assert.deepEqual(Object.keys(record.proof),live[id]);
        for(const k of Object.keys(record.proof)){
            reject(id,{proof:{...record.proof,[k]:false}},d);
            const incomplete={...record.proof};delete incomplete[k];
            reject(id,{proof:incomplete},d);
            const partial={...record,proof:incomplete};
            assert.throws(()=>m.restore(JSON.stringify({...passed,entries:[partial]})));
        }
        reject(id,{state:'blocked',proof:record.proof},d);
        delete record.proof;
        if(id==='invites')record.seats=alias(2);
        const old=m.restore(JSON.stringify(passed));
        assert.equal(old.entries.length,1);
        assert.ok(m.report(old).pending.some(row=>row.id===id));
        add(old,id,{reference:'NEW-12'});
    }
    // A previously complete scorecard cannot clear the current live Steam checks.
    const complete=m.report(d).pending.reduce((data,q)=>add(data,q.id),d);
    const previousJourney=JSON.parse(m.backup(complete));
    delete previousJourney.entries.find(r=>r.id==='train').proof;
    const needsRide=m.restore(JSON.stringify(previousJourney));
    assert.deepEqual(m.report(needsRide).pending.map(q=>q.id),['train']);
    assert.equal(m.report(add(needsRide,'train',{reference:'QA-42'})).pending.length,0);
    // The earlier four checks cannot distinguish local continuation from
    // two surviving clients seeing each other's fresh movement.
    const previousLoss=JSON.parse(m.backup(complete));
    const before=previousLoss.entries.find(r=>r.id==='loss');
    delete before.proof.staleOwner;
    delete before.proof.reunion;
    reject('loss',{proof:before.proof},d);
    const needsLoss=m.restore(JSON.stringify(previousLoss));
    assert.deepEqual(m.report(needsLoss).pending.map(q=>q.id),['loss']);
    assert.deepEqual(m.restore(m.backup(needsLoss)),previousLoss);
    reject('loss',{reference:before.reference},needsLoss);
    assert.equal(m.report(add(needsLoss,'loss',{reference:'QA-43'})).pending.length,0);
    before.proof.retry=false;
    assert.throws(()=>m.restore(JSON.stringify(previousLoss)));
    // The exact prior layouts are historical only. Unrelated scenario
    // confirmations, including the host-election sequence, stay current.
    const lastVersion=JSON.parse(m.backup(complete));
    const prior={invites:{cross:true,ticket:true},chat:{consent:true,roster:true,removal:true}};
    for(const row of lastVersion.entries){
        if(row.id==='invites')row.seats=alias(2);
        if(prior[row.id]){
            row.proof=prior[row.id];
            reject(row.id,{proof:row.proof},d);
            const bad={...row,proof:{...row.proof,[Object.keys(row.proof)[0]]:false}};
            assert.throws(()=>m.restore(JSON.stringify({...lastVersion,entries:[bad]})));
        }
        if(row.id==='relay'||row.id==='voice')delete row.proof;
    }
    let oldFile=m.restore(JSON.stringify(lastVersion));
    assert.deepEqual(m.restore(m.backup(oldFile)),lastVersion);
    const revised=['invites','relay','chat','voice'];
    assert.deepEqual(m.report(oldFile).pending.map(q=>q.id),revised);
    for(const id of revised){
        reject(id,{reference:'QA-17'},oldFile);
        oldFile=add(oldFile,id,{reference:'NEW-8'});
    }
    assert.equal(m.report(m.restore(m.backup(oldFile))).pending.length,0);
    const lostSeat=JSON.parse(m.backup(complete));
    lostSeat.entries.find(r=>r.id==='invites').seats=alias(2);
    assert.throws(()=>m.restore(JSON.stringify(lostSeat)));
    const legacy=JSON.parse(m.backup(complete));
    for(const row of legacy.entries)if(live[row.id])delete row.proof;
    legacy.entries.find(r=>r.id==='invites').seats=alias(2);
    let restored=m.restore(JSON.stringify(legacy));
    assert.equal(restored.entries.length,m.report(d).total);
    assert.deepEqual(m.report(restored).pending.map(q=>q.id),Object.keys(live));
    for(const id of Object.keys(live)){
        reject(id,{reference:'QA-17'},restored);
        restored=add(restored,id,{reference:'NEW-42'});
    }
    assert.equal(m.report(m.restore(m.backup(restored))).pending.length,0);
    // A later proofless entry must reopen the check even after a valid pass.
    const stale={...legacy.entries.find(r=>r.id==='loss'),reference:'OLD-5'};
    assert.equal(m.report(m.restore(JSON.stringify({...restored,entries:[...restored.entries,stale]}))).next.id,'loss');
}
reject('solo',{proof:{offline:true,recovery:true}},playtest);
reject('solo',{proof:{denied:true,admitted:true,recovery:true}});
reject('load',{proof:{tokyo:true,shiosai:true,expires:false,ticket:true}});
reject('invites',{proof:{cross:true,ticket:false}});
add(playtest,'solo',{state:'blocked',seats:''});
const full=m.checks.reduce((d,q)=>add(d,q.id),clean);
assert.equal(m.report(full).pending.length,0);
assert.equal(m.report(full).next,undefined);
assert.deepEqual(m.restore(m.backup(full)),full);
const issue=add(full,'chat',{state:'fail',reference:'BUG-12'});
assert.equal(m.report(issue).pending.length,2);
assert.equal(m.report(issue).next.id,'chat');
reject('defects',{reference:'QA-18'},issue);
reject('chat',{reference:'BUG-12',resolved:true},issue);
reject('chat',{reference:'QA-18'},issue);
reject('chat',{date:'2023-03-01',reference:'QA-18',resolved:true},issue);
const retest=add(issue,'chat',{reference:'QA-18',resolved:true});
assert.equal(m.report(retest).next.id,'defects');
assert.equal(m.report(add(retest,'defects',{reference:'OK-23'})).pending.length,0);
// An incident review dated before the latest resolution cannot clear the candidate.
const lateFix=add(add(full,'chat',{state:'fail',reference:'BUG-14',date:'2024-03-05'}),
    'chat',{reference:'QA-19',resolved:true,date:'2024-03-10'});
reject('defects',{reference:'OK-25',date:'2024-03-09'},lateFix);
// An earlier retest entered later cannot roll back the review cutoff.
const blocked=add(lateFix,'budget',{state:'blocked',reference:'BUG-16',date:'2024-03-06'});
const unblocked=add(blocked,'budget',{resolved:true,reference:'QA-20',date:'2024-03-07'});
reject('defects',{reference:'OK-27',date:'2024-03-08'},unblocked);
assert.equal(m.report(add(unblocked,'defects',{reference:'OK-28',date:'2024-03-10'})).pending.length,0);
const staleRow={...lateFix.entries.find(r=>r.id==='defects'),reference:'OK-25',date:'2024-03-09'};
const staleFile=m.restore(JSON.stringify({...lateFix,entries:[...lateFix.entries,staleRow]}));
assert.equal(staleFile.entries.length,lateFix.entries.length+1);
assert.deepEqual(m.report(staleFile).pending.map(q=>q.id),['defects']);
assert.deepEqual(m.report(m.restore(m.backup(staleFile))).pending.map(q=>q.id),['defects']);
assert.equal(m.report(add(staleFile,'defects',{reference:'OK-26',date:'2024-03-10'})).pending.length,0);
assert.equal(m.report(add(lateFix,'defects',{reference:'OK-26',date:'2024-03-10'})).pending.length,0);
assert.equal(full.entries.length,26);
// Isolate missing stamp-copy evidence with every other check current.
const previous=m.restore(JSON.stringify({...full,entries:full.entries.filter(r=>r.id!=='demoCopy')}));
assert.equal(previous.entries.length,25);
assert.deepEqual(m.report(previous).pending.map(q=>q.id),['demoCopy']);
assert.equal(m.report(add(previous,'demoCopy')).pending.length,0);
const copyRow=full.entries.find(r=>r.id==='demoCopy');
for(const k of Object.keys(copyRow.proof)){
    const proof={...copyRow.proof};
    delete proof[k];
    reject('demoCopy',{proof});
    const changed=JSON.parse(m.backup(full));
    changed.entries.find(r=>r.id==='demoCopy').proof[k]=false;
    assert.throws(()=>m.restore(JSON.stringify(changed)));
}
const unverified=JSON.parse(m.backup(full));
delete unverified.entries.find(r=>r.id==='demoCopy').proof;
assert.throws(()=>m.restore(JSON.stringify(unverified)));
// Historical checks had no link to the associated demo binary. Keep their
// evidence but require both checks again, including a copy proof if missing.
function preDemo(data){
    const legacy=JSON.parse(m.backup(data));
    for(const r of legacy.entries.filter(r=>m.demoCheck(r.id))){
        delete r.demoApp;delete r.demoBuild;
        r.scope=r.scope.split('/demo/')[0];
    }
    return legacy;
}
for(const removeProof of [false,true]){
    const old=preDemo(full);
    if(removeProof)delete old.entries.find(r=>r.id==='demoCopy').proof;
    const restored=m.restore(JSON.stringify(old));
    assert.equal(restored.entries.length,26);
    assert.deepEqual(m.report(restored).pending.map(q=>q.id),['demo','demoCopy']);
    assert.equal(m.report(restored).demo,null);
    reject('demo',{},restored);
    const renewed=add(add(restored,'demoCopy',{reference:'FIX-1'}),'demo',{reference:'FIX-2'});
    assert.equal(m.report(m.restore(m.backup(renewed))).pending.length,0);
}
for(const id of ['demo','demoCopy']){
    const other=id==='demo'?'demoCopy':'demo';
    assert.throws(()=>m.append(clean,observation(id)));
    for(const edit of [{demoApp:999992},{demoBuild:1400},{demoApp:480,demoBuild:1234},
        {...demo,demoApp:candidate.app},{...demo,demoApp:false},{...demo,demoBuild:0},
        {...demo,demoBuild:'9801'},{...demo,demoBuild:1.2},{...demo,demoBuild:4294967296},
        {...demo,state:'blocked'},{...demo,state:'fail'}])reject(id,edit);
    const invalid=JSON.parse(m.backup(full));
    invalid.entries.find(r=>r.id===id).demoBuild++;
    assert.throws(()=>m.restore(JSON.stringify(invalid)));
    for(const change of [{...demo,demoBuild:9802},{...demo,demoApp:999994}]){
        const switched=add(full,id,{...change,reference:'NEW-11'});
        const reloaded=m.restore(m.backup(switched)),status=m.report(reloaded);
        assert.deepEqual(status.pending.map(q=>q.id),[other]);
        assert.deepEqual(status.demo,{app:change.demoApp,build:change.demoBuild});
        assert.equal(m.report(full).pending.length,0);
        // A rollback must not automatically restore an earlier sign-off.
        const rolledBack=add(reloaded,id,{...demo,reference:'OLD-12'});
        assert.equal(m.report(rolledBack).next.id,other);
        assert.equal(m.report(add(rolledBack,other,{reference:'BACK-13'})).pending.length,0);
        const mismatch=add(reloaded,other,{...demo,reference:'MIX-14'});
        assert.equal(m.report(mismatch).next.id,id);
        assert.equal(m.report(add(reloaded,other,{...change,reference:'MATCH-15'})).pending.length,0);
    }
    // A newly tested build never clears an unresolved issue on the other check.
    const failed=add(full,other,{state:'fail',reference:'BUG-11'});
    const updated=add(failed,id,{...demo,demoBuild:9802,reference:'NEW-12'});
    assert.deepEqual(m.report(updated).issues.map(q=>q.id),[other]);
    reject('defects',{reference:'PASS-13'},updated);
    reject(other,{...demo,demoBuild:9802,reference:'FIX-14'},updated);
    const fixed=add(updated,other,{...demo,demoBuild:9802,reference:'FIX-14',resolved:true});
    assert.equal(m.report(fixed).next.id,'defects');
}
reject('solo',demo);
reject('budget',demo);
reject('demo',demo,playtest);
assert.equal(m.report(playtest).demo,null);
const mixed=JSON.parse(m.backup(full));
mixed.entries.find(r=>r.id==='demoCopy').seats=setup.switch;
assert.throws(()=>m.restore(JSON.stringify(mixed)));
for(const bad of ['{','null', ' '.repeat(m.maxBytes+1), '{"__proto__":{}}',
    JSON.stringify({...full,candidate:{...candidate,build:8}}),JSON.stringify({...full,version:'other'}),
    JSON.stringify({...full,passed:true}),JSON.stringify({...full,entries:Array(1001).fill(full.entries[0])}),
    JSON.stringify({...full,entries:[{...full.entries[1],reference:'<svg onload=>'}]})])assert.throws(()=>m.restore(bad));
console.log('Passed readiness rules, demo identity and rollback, stamp copying, isolation, group switching, relay recovery, companion and voice privacy, host migration, thresholds, retests and legacy restore.');

// Optional browser exercise. The file is copied to a temporary folder with
// synthetic input only. Use a separate, muted, offline Chromium process.
async function exercise(){
    const el=id=>document.getElementById(id),click=id=>el(id).click();
    const ok=(condition,message)=>{if(!condition)throw Error(message);};
    const fit=()=>ok(document.documentElement.scrollWidth<=innerWidth+1,'Page width');
    function select(id,v){el(id).value=v;el(id).dispatchEvent(new Event('change'));}
    const save=async()=>{
        let blob;
        URL.createObjectURL=b=>{blob=b;return 'blob:null/'};
        HTMLAnchorElement.prototype.click=()=>{};
        click('save');return blob.text();
    };
    const upload=async text=>{
        const transfer=new DataTransfer();transfer.items.add(new File([text],'review.json'));
        el('upload').files=transfer.files;await el('upload').onchange();
    };
    const log=()=>document.querySelector('#list [data-check=relay]').click();
    fit();ok(el('save').disabled&&el('workspace').hidden,'Starts empty');
    select('product','game');select('targets','both');select('appid','480');select('buildid','1234');
    el('create').requestSubmit();ok(el('createError').textContent,'Rejected sample');
    select('appid','4294967001');el('create').requestSubmit();
    ok(el('createError').textContent.includes('rehearsal'),'Rejected rehearsal');
    select('appid','999991');el('create').requestSubmit();fit();
    ok(el('decision').textContent.includes('0 / 26'),'Empty build');
    document.querySelector('#list [data-check=load]').click();select('state','pass');
    ok(el('scenarios').querySelectorAll('input:required').length===4,'Both worlds, ticket and timeout');
    select('state','blocked');ok(el('scenarios').hidden&&!el('scenarios').children.length,'Blocker takes no confirmations');
    el('entry').close();
    document.querySelector('#list [data-check=train]').click();select('state','pass');
    ok(el('scenarios').querySelectorAll('input:required').length===5,'Shared journey evidence');
    el('entry').close();
    log();select('state','pass');el('reference').value='qa-42';el('seats').value='W1/A1/N1 M2/A1/N2';
    ok(!el('review').checkValidity(),'Requires human review');
    el('confirmed').checked=true;
    ok(!el('review').checkValidity(),'Requires relay and recovery observations');
    for(const box of el('scenarios').querySelectorAll('input'))box.checked=true;
    el('review').requestSubmit();
    ok(el('entry').open&&el('entryError').textContent,'Wrong setup');
    ok(el('entry').scrollWidth<=el('entry').clientWidth,'Dialog width');
    el('seats').value='W1/A1/N1 M2/A2/N2';el('review').requestSubmit();
    ok(!el('entry').open&&el('decision').textContent.includes('1 / 26'),'Saved result');
    const backup=await save();
    ok(JSON.parse(backup).entries[0].reference==='QA-42','Backup content');
    log();select('state','blocked');el('reference').value='bug-1';el('confirmed').checked=true;
    el('review').requestSubmit();ok(el('decision').textContent.includes('Resolve issues'),'Blocked after pass');
    log();select('state','pass');ok(el('resolved').required,'Retest confirmation');
    el('entry').close();
    click('restore');await upload('{"foo":"<script>"}');
    ok(el('apply').disabled&&el('importError').textContent,'Invalid restore blocked');
    await upload(backup);ok(!el('apply').disabled&&!el('agree').checked&&!el('confirmReplace').checkValidity(),'Restore preview');
    el('agree').checked=true;el('confirmReplace').requestSubmit();fit();
    ok(el('decision').textContent.includes('1 / 26')&&el('printout').textContent.includes('QA-42'),'Restored and printable');
    document.querySelector('[data-stage="2"]').click();
    ok(el('list').textContent.includes('Group return'),'Stage navigation');
    document.querySelector('#list [data-check=demoCopy]').click();select('state','pass');
    const checks=el('scenarios').querySelectorAll('input:required');
    ok(checks.length===6&&el('entry').scrollWidth<=el('entry').clientWidth,'Copy checks on both platforms');
    el('reference').value='qa-43';el('confirmed').checked=true;el('seats').value='W1/A1/N1 W1/A2/N1';
    ok(!el('review').checkValidity(),'Requires copy and cancellation evidence');
    for(const box of checks)box.checked=true;
    ok(!el('review').checkValidity()&&!el('testedDemo').hidden,'Copy pass needs demo IDs');
    select('demoApp','999993');select('demoBuild','9801');
    el('review').requestSubmit();ok(el('entry').open&&el('entryError').textContent,'Missing Mac evidence');
    el('seats').value='W1/A1/N1 W1/A2/N1 M2/A1/N2 M2/A2/N2';el('review').requestSubmit();
    ok(!el('entry').open&&el('decision').textContent.includes('2 / 26'),'Copy signoff');
    ok(JSON.parse(await save()).entries[1].proof.MSwitch&&el('printout').textContent.includes('QA-43'),'Saved copy proofs');
    const demoLabel='Demo · App 999993 · Build ';
    ok(el('demoLabel').textContent===demoLabel+'9801','Demo in scorecard heading');
    const boundary=(ref,build)=>{
        document.querySelector('#list [data-check=demo]').click();select('state','pass');
        ok(!el('demoBuild').value&&!el('demoApp').value&&el('demoRule').textContent.includes('9801'),'Recheck demo version');
        el('reference').value=ref;el('confirmed').checked=true;el('seats').value='W1/A1/N1 M2/A2/N2';
        select('demoApp','999993');select('demoBuild',build);
        ok(el('entry').scrollWidth<=el('entry').clientWidth&&el('review').checkValidity(),'Demo evidence fits');
    };
    boundary('QA-44','9801');
    select('demoApp','999991');el('review').requestSubmit();
    ok(el('entry').open&&el('entryError').textContent,'Base App ID cannot be its own demo');
    select('demoApp','999993');el('review').requestSubmit();
    ok(!el('entry').open&&el('decision').textContent.includes('3 / 26'),'Matching demo');
    const matched=await save();
    boundary('QA-45','9802');el('entry').querySelector('[data-close]').click();
    ok(await save()===matched,'Cancelling a demo change preserves the scorecard');
    boundary('QA-45','9802');el('review').requestSubmit();fit();
    ok(!el('entry').open&&el('decision').textContent.includes('2 / 26')&&
        el('list').textContent.includes('Test again with the current demo'),'New build revokes previous copy pass');
    ok(el('printout').textContent.includes(demoLabel+'9801')&&el('printout').textContent.includes(demoLabel+'9802'),
        'Print records both versions');
    const changed=await save();
    click('restore');await upload(changed);
    ok(el('preview').textContent.includes(demoLabel+'9802')&&el('preview').textContent.includes('24 outstanding checks'),
        'Preview binds matching new demo');
    el('agree').checked=true;el('confirmReplace').requestSubmit();fit();
    ok(el('demoLabel').textContent===demoLabel+'9802','Demo survives backup');
    document.querySelector('#list [data-check=demoCopy]').click();select('state','blocked');
    ok(el('testedDemo').hidden&&el('demoApp').disabled&&el('demoBuild').disabled,'A missing demo can be recorded as blocked');
    el('entry').close();
    document.querySelector('[data-filter=issues]').click();ok(!el('list').querySelector('article'),'Empty filter');
    click('reset');el('agree').checked=true;el('confirmReplace').requestSubmit();
    ok(el('workspace').hidden&&el('save').disabled,'Reset');
    select('product','playtest');select('targets','windows');select('appid','999992');select('buildid','1234');
    el('create').requestSubmit();document.querySelector('#list [data-check=solo]').click();
    ok(!document.querySelector('#list [data-check=demoCopy]')&&el('demoLabel').hidden&&el('testedDemo').hidden,'No paid stamp copy check for Playtest');
    ok(el('detail').textContent.includes('subscribed Playtest access'),'Playtest specific instructions');
    select('state','pass');el('seats').value='W1/A1/N1';el('reference').value='QA-92';el('confirmed').checked=true;
    ok(!el('review').checkValidity(),'Require specific startup outcomes');
    for(const box of el('scenarios').querySelectorAll('input'))box.checked=true;
    el('review').requestSubmit();ok(el('decision').textContent.includes('1 / 19'),'Reviewed Playtest admission');
    ok(JSON.parse(await save()).entries[0].proof.denied,'Exported admission evidence');
    for(const [id,expected] of [['chat',5],['handoff',3],['loss',6],['invites',5],['voice',4],['train',5]]){
        document.querySelector('#list [data-check="'+id+'"]').click();select('state','pass');
        const boxes=[...el('scenarios').querySelectorAll('input:required')];
        ok(boxes.length===expected&&el('entry').scrollWidth<=el('entry').clientWidth,id+' scenarios fit');
        el('reference').value='QA-93';el('confirmed').checked=true;
        el('seats').value='W1/A1/N1 W2/A2/N2 W3/A3/N2'+(id==='loss'?' W4/A4/N1':'');
        for(const box of boxes.slice(1))box.checked=true;
        ok(!el('review').checkValidity(),id+' requires every scenario');
        boxes[0].checked=true;el('review').requestSubmit();ok(!el('entry').open,id+' accepted');
    }
    const liveBackup=JSON.parse(await save());
    ok(liveBackup.entries[1].proof.roster&&liveBackup.entries[2].proof.authority&&liveBackup.entries[3].proof.election&&liveBackup.entries[6].proof.terminal,
        'Exported live scenarios');
    ok(el('decision').textContent.includes('7 / 19')&&el('printout').textContent.includes('2 / 2')&&
        el('printout').textContent.includes('B switched to C')&&el('printout').textContent.includes('ended guidance')&&
        el('printout').textContent.includes('fresh movement in both directions'),'Printed live evidence');
    click('restore');delete liveBackup.entries[3].proof.election;
    await upload(JSON.stringify(liveBackup));ok(el('apply').disabled,'Partial host loss record rejected');
    liveBackup.entries[3].proof.election=true;
    delete liveBackup.entries[3].proof.staleOwner;
    delete liveBackup.entries[3].proof.reunion;
    await upload(JSON.stringify(liveBackup));
    ok(!el('apply').disabled&&el('preview').textContent.includes('13 outstanding checks'),'Earlier host proof alone reopens');
    el('agree').checked=true;el('confirmReplace').requestSubmit();fit();
    ok(el('decision').textContent.includes('6 / 19')&&el('printout').textContent.includes('2 / 2')&&
        !el('printout').textContent.includes('fresh movement in both directions'),'No invented host observations');
    click('restore');
    for(const row of liveBackup.entries.slice(1))delete row.proof;
    liveBackup.entries[1].proof={consent:true,roster:true,removal:true};
    liveBackup.entries[4].proof={cross:true,ticket:true};
    liveBackup.entries[4].seats='W1/A1/N1 W2/A2/N2';
    await upload(JSON.stringify(liveBackup));
    ok(!el('apply').disabled&&el('preview').textContent.includes('18 outstanding checks'),'Legacy live checks reopened');
    el('agree').checked=true;el('confirmReplace').requestSubmit();fit();
    ok(el('decision').textContent.includes('1 / 19')&&el('printout').textContent.includes('Earlier criteria only')&&
        el('printout').textContent.includes('A pending action did not affect')&&
        !el('printout').textContent.includes('ended guidance')&&!el('printout').textContent.includes('B switched to C'),
        'Legacy evidence retained without live signoff');
    click('restore');await upload(backup);el('agree').checked=true;el('confirmReplace').requestSubmit();
    ok(performance.getEntriesByType('resource').every(r=>r.name.startsWith('file:')),'Local only');
    window.scrollTo(0,0);document.documentElement.dataset.result='passed';
    if(window!==parent)parent.postMessage('passed','*');
}
const browser=process.argv[2];
if(browser){
    const {spawnSync}=require('node:child_process'),{pathToFileURL}=require('node:url');
    const tmp=fs.mkdtempSync(path.join(require('node:os').tmpdir(),'nsj-readiness-'));
    try{
        fs.copyFileSync(path.join(__dirname,'SteamReadiness.js'),path.join(tmp,'SteamReadiness.js'));
        const page=path.join(tmp,'SteamReadiness.html');
        fs.writeFileSync(page,fs.readFileSync(path.join(__dirname,'SteamReadiness.html'),'utf8').replace('</body>','<script src="qa.js"></script></body>'));
        // Virtual time can run to the dump deadline before File.text() or
        // Blob.text() completes. Keep yielding between tasks until QA settles.
        fs.writeFileSync(path.join(tmp,'qa.js'),'const pendingQA=setInterval(()=>{},4);('+exercise.toString()+`)().catch(error=>{
            const message='failed: '+error.message;
            document.documentElement.dataset.result=message;
            if(window!==parent)parent.postMessage(message,'*');
        }).finally(()=>clearInterval(pendingQA));`);
        for(const width of [1280,860,375,320]){
            const file=width>=600?page:path.join(tmp,'frame.html');
            if(file!==page)fs.writeFileSync(file,'<style>body{margin:0}iframe{border:0}</style><script>const tick=setInterval(()=>{},4);onmessage=e=>{document.documentElement.dataset.result=e.data;clearInterval(tick)}</script><iframe width="'+width+'" height="1200" src="SteamReadiness.html"></iframe>');
            const flags=['--headless','--mute-audio','--disable-audio-output','--disable-sync','--disable-background-networking',
                '--host-resolver-rules=MAP * ~NOTFOUND','--disable-default-apps','--no-first-run','--user-data-dir='+path.join(tmp,'profile'),
                '--enable-logging=stderr','--virtual-time-budget=30000','--dump-dom','--window-size='+Math.max(width,640)+',1200'];
            if(process.env.READINESS_CAPTURE_DIR)flags.push('--screenshot='+path.resolve(process.env.READINESS_CAPTURE_DIR,'readiness-'+width+'.png'));
            const result=spawnSync(browser,[...flags,pathToFileURL(file).href],{encoding:'utf8',timeout:25000});
            const errors=(result.stderr||'').split('\n').filter(line=>line.includes('CONSOLE')).join('\n');
            assert.equal(result.status,0,String(result.error||errors||result.stderr));
            const outcome=result.stdout.match(/data-result="([^"]*)"/)?.[1];
            assert.equal(outcome,'passed',width+'px '+(errors||outcome||'Missing verification'));
            console.log('Passed offline browser interactions at '+width+'px');
        }
    }finally{fs.rmSync(tmp,{recursive:true,force:true});}
}
