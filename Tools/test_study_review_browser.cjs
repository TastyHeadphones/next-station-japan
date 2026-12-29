'use strict';
// Synthetic source data stays inside the isolated, audio-disabled test browser.
const vm=require('node:vm'),fs=require('node:fs'),path=require('node:path');
const source=fs.readFileSync(path.join(__dirname,'Revenue.html'),'utf8').match(/<script id="model">([^]*?)<\/script>/)[1];
const rev=vm.runInNewContext(source+'\n({paidRows,defaults})');
const csv=rev.paidRows(rev.defaults(),{nextCash:4000,handling:.4,eligible0:12,unknown0:3,
    bought0:5,reversed0:2,gross0:40,returned0:14}).map(r=>r.join(',')).join('\r\n');
async function exercise(){
    const report=REVENUE_TEST_EXPORT;
    const by=id=>document.getElementById(id);
    const ok=(b,label)=>{if(!b)throw Error(label);};
    const contains=(id,value)=>by(id).textContent.includes(value);
    const fit=label=>ok(document.documentElement.scrollWidth<=innerWidth+1,'Overflow '+label);
    const input=(id,value)=>{
        by(id).value=String(value);
        by(id).dispatchEvent(new Event('input',{bubbles:true}));
    };
    let saved;
    HTMLAnchorElement.prototype.click=()=>{};
    HTMLInputElement.prototype.click=function(){
        if(this.type!=='file')HTMLElement.prototype.click.call(this);
    };
    URL.createObjectURL=f=>{saved=f;return 'blob:null/';};
    const button=k=>document.querySelector('[data-source="'+k+'"]');
    async function open(key,text){
        (key==='plan'?by('restore'):button(key)).click();
        const dt=new DataTransfer();
        dt.items.add(new File([text],'DO-NOT-SAVE-THIS-FILENAME'));
        by('open').files=dt.files;
        await by('open').onchange();
        ok(!by('open').files.length,'Release file handle');
    }
    fit('empty');
    ok(button('study').disabled && contains('priority','Verify the first journey'),'Initial state');
    by('export').click();
    ok((await saved.text()).includes('No export reviewed.'),'Empty review');
    by('consent').click();
    await open('study',JSON.stringify(studyModel.example()));
    ok(by('feedback').textContent && !button('study').disabled,'Reject synthetic study');
    const s=studyModel.blank();
    const sample={row:'912893',cohort:'demo',language:'ja',minutes:'16',transfer:'solo',expectation:'passenger',
        return7:'yes',issue:'none',price:'none',intent:'none',start:'ticket',aid:'guide',second:'unknown',assigned:'none'};
    s.rows=[sample,{...sample,row:'912894'}];
    s.followup.demo={eligible:'2',observed:'1',returned:'1'};
    await open('study',JSON.stringify(s));
    ok(button('study').disabled && contains('study','50.0% – 100.0%'),'Validated study import');
    await open('paid','bad data');
    ok(by('feedback').textContent && !button('paid').disabled,'Reject wrong CSV');
    await open('paid',report.replace('handlingPerReversal,0.4','handlingPerReversal,80'));
    ok(contains('feedback','unchanged Paid evidence')&&!button('paid').disabled,'Reject stale next expense');
    await open('paid',report);
    ok(button('paid').disabled && contains('paid','1,104') && contains('paid','828'),'Calculator export');
    fit('sources');
    by('showBuyers').click();fit('buyer protocol');
    if(innerWidth>=860){
        input('target',500);input('gain',.1);input('loss',5);
        by('lock').click();
        const plan=JSON.parse(await saved.text());
        ok(plan.minimumGainCentsPerAssignedPair===10&&plan.allowedDropBasisPoints===500&&plan.pairsPerOffer===500,'Precommitted unit conversion');
    }else{
        const plan=StudyReviewModel.dumpPlan({target:500,gain:10,loss:500});
        await open('plan',plan.replace('14','17'));
        ok(by('feedback').textContent&&!by('planning').hidden,'Refuse a different endpoint');
        await open('plan',plan);
        ok(contains('rules','500 pairs')&&contains('rules','$0.10')&&contains('rules','5.00 pp'),'Reopen locked plan');
    }
    ok(by('planning').hidden && by('totals').hidden,'No observation without confirmation');
    by('approved').click();fit('entry');
    const a={n:500,unknown:0,two:100,one:30,reversed:10,proceeds:1100,support:100,known:80,returned:50};
    const b={...a,n:499,two:180,proceeds:1350};
    [a,b].forEach((v,i)=>Object.entries(v).forEach(([k,x])=>input(k+i,x)));
    by('apply').click();
    ok(contains('result','Collect the planned sample')&&!contains('result','Studio receipts'),'No early preference');
    input('n1',500);input('returned1',100);by('apply').click();
    ok(contains('feedback','Returns') && !contains('result','Replication threshold met'),'Reject impossible follow-up');
    input('known1','');input('returned1','');input('unknown1',5);
    by('apply').click();
    ok(contains('result','Reconcile paid outcomes'),'Unresolved outcomes block decision');
    input('unknown1',0);by('apply').click();
    ok(contains('result','Replication threshold met')&&contains('result','$0.5000'),'Registered retest');
    fit('comparison');
    input('n1',490);by('export').click();
    ok(contains('feedback','edited buyer totals'),'No stale results in export');
    input('n1',500);by('apply').click();
    by('showSources').click();
    const m=PairTrialModel;
    let trial=m.change(m.blank(),0,'assign');
    trial=m.change(trial,0,'start',true);
    trial=m.change(trial,0,'set','tickets','no');
    trial=m.change(trial,0,'withdraw');
    await open('pairs',m.dump(trial));
    ok(button('pairs').disabled && contains('priority','Stop paired sessions') && contains('pairs','Ticket loss'),'Safety hold overrides commercial result');
    by('export').click();
    const text=await saved.text();
    ok(text.includes('Stop paired sessions')&&text.includes('Ticket loss')&&text.includes('50.0% – 100.0%')&&text.includes('$0.5000'),'Complete summary');
    ok(!/912893|DO-NOT-SAVE|permission|phase:/.test(text),'Discard identifiers');
    by('showBuyers').click();
    by('approved').click();
    ok(by('totals').hidden && !by('n0').value,'Remove approval');
    by('export').click();
    ok(!(await saved.text()).includes('$0.5000'),'Purged buyer totals');
    by('showSources').click();window.scrollTo(0,0);fit('final');
    ok(performance.getEntriesByType('resource').every(r=>r.name.startsWith('file:')),'No remote request');
    document.documentElement.dataset.result='passed';
    if(window!==parent)parent.postMessage('passed','*');
}
const scenario=vm.runInNewContext('('+exercise.toString().replace('REVENUE_TEST_EXPORT',()=>JSON.stringify(csv))+')');
require('./offline_browser.cjs')(scenario,'StudyReview',
    ['PlaytestModel.js','PairTrialModel.js','StudyReviewModel.js','StudyReview.js'],'study-review',process.env.STUDY_REVIEW_CAPTURE_DIR);
