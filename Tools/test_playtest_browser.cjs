// Optional visual and interaction test. Supply a local Chrome-compatible binary.
// No driver, downloads, network listeners, existing profiles or sound.
'use strict';
const fs=require('node:fs');
const path=require('node:path');
const {pathToFileURL}=require('node:url');
const {spawnSync}=require('node:child_process');
const {tmpdir}=require('node:os');
const assert=require('node:assert/strict');
const browser=process.argv[2];
if(!browser || !fs.existsSync(browser))throw Error('Pass the path to a local Chrome or Chromium executable');

async function exercise(){
    const ok=(value,label)=>{if(!value)throw Error(label);};
    const by=id=>document.getElementById(id);
    const click=id=>by(id).click();
    const visible=s=>by('result').innerText.includes(s);
    const fit=()=>{
        ok(document.documentElement.scrollWidth<=innerWidth+1,'Horizontal overflow');
        if(innerWidth<=690)for(const panel of document.querySelectorAll('.cards'))
            ok(panel.scrollWidth<=panel.clientWidth+1,'Comparison card overflow');
    };
    const page=id=>{document.querySelector('nav [data-view="'+id+'"]').click();fit();};
    const upload=async contents=>{
        const transfer=new DataTransfer();
        transfer.items.add(new File([contents],'study.csv'));
        by('upload').files=transfer.files;
        await by('upload').onchange({target:by('upload')});
    };
    fit();
    ok(visible('Start with the walk'),'Empty start');
    click('add');
    const form=by('sessionForm');
    const defaults={cohort:'demo',language:'en',minutes:'0',transfer:'missed',expectation:'driver',return7:'no',issue:'lost',
        start:'ticket',aid:'both',second:'no',assigned:'9.99',price:'9.99',intent:'no'};
    for(const [key,value] of Object.entries(defaults)){
        form.elements[key].value=value;
        form.elements[key].dispatchEvent(new Event('change',{bubbles:true}));
    }
    ok(!form.checkValidity(),'Consent required');
    ok(form.elements.price.querySelector('[value="14.99"]').disabled,'Prevent mismatched prices');
    form.querySelector('input[type=checkbox]').checked=true;
    form.requestSubmit();
    ok(!by('entry').open && visible('1 under 10 minutes'),'Manual entry');
    page('price');ok(visible('0 / 1'),'Skipped or no');
    page('walk');ok(visible('Demo · Transfer ticket'),'First activity breakdown');
    const follow=key=>document.querySelector('[data-follow="'+key+'"]');
    const counts=(key,values)=>{
        const f=follow(key);
        ['eligible','observed','returned'].forEach((k,i)=>f.elements[k].value=values[i]);
        f.requestSubmit();
    };
    counts('demo',['0','1','1']);
    ok(follow('demo').querySelector('[role=alert]').textContent,'Impossible return totals rejected');
    follow('pilot').elements.eligible.value='0';
    counts('demo',['1','1','1']);
    ok(visible('1 returned')&&follow('pilot').elements.eligible.value==='0','Return counts applied, other draft preserved');
    fit();
    page('reach');
    const reach=by('reachForm');
    Object.assign(reach.elements.net,{value:'3000'});
    reach.elements.launch.value='8000';reach.elements.conversion.value='15';reach.elements.other.value='0';
    reach.requestSubmit();
    ok(visible('17,333')&&visible('Cap spending'),'Gap');
    let exported;
    URL.createObjectURL=blob=>{exported=blob;return 'blob:null/'};
    HTMLAnchorElement.prototype.click=()=>{};
    click('save');
    const backup=await exported.text();
    ok(JSON.parse(backup).reach.launch==='8000'&&JSON.parse(backup).followup.demo.returned==='1','Demand and returns backup');
    click('example');
    ok(by('actions').hidden && visible('420'),'Isolated sample');
    page('reach');ok(by('reachForm').elements.launch.disabled,'Read only');
    page('walk');ok(follow('demo').elements.observed.disabled&&visible('87 returned'),'Example totals locked');
    by('result').querySelector('details').open=true;
    fit();
    page('price');ok(visible('Inconclusive'),'Example inference');
    page('log');ok(!by('csv')&&!document.querySelector('[data-remove]'),'Sample locked');
    click('back');page('reach');ok(visible('17,333'),'Restored inputs');
    page('log');ok(visible('Session log · 1'),'Restored sessions');
    click('import');
    await upload('name,email');
    ok(by('replace').disabled && by('importError').textContent,'Unsupported CSV rejected');
    await upload('row,cohort,language,minutes,transfer,expectation,return7,issue,price,intent\n1,pilot,ja,36,solo,passenger,yes,none,none,none');
    by('importForm').querySelector('input[type=checkbox]').checked=true;
    by('importForm').requestSubmit();
    page('walk');ok(visible('Pilot · Unknown')&&visible('No follow-up totals'),'Imported v1');
    page('log');click('csv');
    const upgraded=await exported.text();
    ok(upgraded.includes('start,aid,second,assigned')&&upgraded.includes('unknown,unknown,unknown,none'),'Migrated CSV');
    page('log');
    document.querySelector('[data-remove]').click();click('confirmRemove');
    ok(visible('Session log · 0'),'Removed row');
    click('import');await upload(backup);
    by('importForm').querySelector('input[type=checkbox]').checked=true;
    by('importForm').requestSubmit();
    page('reach');ok(visible('17,333'),'Restored JSON');
    page('walk');ok(visible('1 returned'),'Restored totals');
    page('log');document.querySelector('[data-remove]').click();
    ok(by('removeText').innerText.includes('clears demo follow-up'),'Removal warning');
    click('confirmRemove');page('walk');ok(!visible('1 returned'),'Removed totals');
    click('add');
    for(const [key,value] of Object.entries({...defaults,price:'none',intent:'none'})){
        form.elements[key].value=value;
        form.elements[key].dispatchEvent(new Event('change',{bubbles:true}));
    }
    ok(form.elements.intent.disabled,'Cannot answer an unseen offer');
    form.querySelector('input[type=checkbox]').checked=true;
    form.requestSubmit();
    page('price');ok(visible('0.0% – 100.0%'),'Unseen offer uncertainty');
    click('example');page('walk');
    ok(performance.getEntriesByType('resource').every(r=>r.name.startsWith('file:')),'Remote request');
    document.documentElement.dataset.result='passed';
    if(window!==parent)parent.postMessage('passed','*');
}

const tmp=fs.mkdtempSync(path.join(tmpdir(),'playtest-qa-'));
try {
    for(const file of ['PlaytestModel.js','Playtest.js']){
        fs.copyFileSync(path.join(__dirname,file),path.join(tmp,file));
    }
    const file=path.join(tmp,'Playtest.html');
    const html=fs.readFileSync(path.join(__dirname,'Playtest.html'),'utf8');
    fs.writeFileSync(file,html.replace('</body>','<script src="check.js"></script></body>'));
    fs.writeFileSync(path.join(tmp,'check.js'),'('+exercise.toString()+')();');
    for(const width of [1280,860,375,320]){
        const input=width>=500?file:path.join(tmp,'frame.html');
        if(input!==file){
            fs.writeFileSync(input,'<style>body{margin:0}iframe{border:0}</style><script>onmessage=e=>document.documentElement.dataset.result=e.data</script><iframe width="'+width+'" height="1150" src="Playtest.html"></iframe>');
        }
        const flags=['--headless','--mute-audio','--disable-audio-output','--disable-sync','--disable-background-networking',
            '--host-resolver-rules=MAP * ~NOTFOUND','--disable-default-apps','--no-first-run','--user-data-dir='+path.join(tmp,'profile'),
            '--enable-logging=stderr','--virtual-time-budget=3000','--dump-dom','--window-size='+Math.max(width,640)+',1190'];
        if(process.env.PLAYTEST_CAPTURE_DIR)
            flags.push('--screenshot='+path.resolve(process.env.PLAYTEST_CAPTURE_DIR,'playtest-'+width+'.png'));
        const result=spawnSync(browser,[...flags,pathToFileURL(input).href],{encoding:'utf8',timeout:25000});
        const errors=(result.stderr||'').split('\n').filter(line=>line.includes('CONSOLE')).join('\n');
        assert.equal(result.status,0,String(result.error||errors||result.stderr));
        assert.ok(result.stdout.includes('data-result="passed"'),errors||'Missing verification at '+width+'px');
        console.log('Passed offline browser scenarios at '+width+'px');
    }
}finally{
    fs.rmSync(tmp,{recursive:true,force:true});
}
