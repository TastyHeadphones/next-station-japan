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
    const action=name=>document.querySelector('[data-action="'+name+'"]');
    const slot=i=>document.querySelector('[data-index="'+i+'"]').click();
    const fit=()=>{
        ok(document.documentElement.scrollWidth<=innerWidth+1,'Horizontal overflow');
        for(const panel of document.querySelectorAll('article,aside,.options,#slots'))
            ok(panel.scrollWidth<=panel.clientWidth+1,'Overflow in '+panel.tagName);
    };
    const start=()=>{
        action('assign').click();
        ok(action('start').disabled,'Requires permission');
        by('permission').click();
        action('start').click();
        ok(action('close').disabled,'Cannot treat unknown as a pass');
        fit();
    };
    const upload=async contents=>{
        const transfer=new DataTransfer();
        transfer.items.add(new File([contents],'trial.json'));
        by('file').files=transfer.files;
        await by('file').onchange({target:by('file')});
    };
    let exported;
    URL.createObjectURL=blob=>{exported=blob;return 'blob:null/'};
    HTMLAnchorElement.prototype.click=()=>{};
    window.confirm=()=>true;
    const save=async()=>{by('save').click();return await exported.text();};
    fit();
    ok(document.querySelectorAll('#slots button').length===8 && by('result').innerText.includes('8 unknown'),'Fresh trial');
    start();
    for(const name of ['invite','consent','paired','tickets','ride','stop'])by(name+'-yes').click();
    ok(action('close').disabled,'Meeting check required');
    by('meet').value='second';
    by('meet').dispatchEvent(new Event('change',{bubbles:true}));
    action('close').click();
    ok(by('result').innerText.includes('1 successful'),'Optional second trip not required');
    const saved=await save();
    by('clear').click();
    await upload(saved);
    ok(by('result').innerText.includes('1 successful'),'Restores good file');
    await upload('{"name":"invalid"}');
    ok(by('feedback').classList.contains('error')&&by('result').innerText.includes('1 successful'),'Rejects unsupported data');
    for(const issue of ['stop','tickets']){
        by('clear').click();
        await upload(saved);
        slot(1);
        start();
        window.confirm=()=>false;
        by(issue+'-no').click();
        ok(by('hold').hidden,'Cancelled failure');
        window.confirm=()=>true;
        by(issue+'-no').click();
        ok(!by('hold').hidden && by('result').innerText.includes('1 failed'),'Stop the trial');
        action('withdraw').click();
        const state=JSON.parse(await save());
        ok(state.holds[issue] && state.slots[1].phase==='withdrawn' && !('invite' in state.slots[1]),'Deletes answers and retains hold');
        await upload(saved);
        ok(by('feedback').classList.contains('error'),'Old export cannot remove the hold');
        slot(2);
        ok(action('assign').disabled && !by('hold').hidden,'No more sessions allowed');
        fit();
    }
    by('clear').click();
    fit();
    ok(performance.getEntriesByType('resource').every(r=>r.name.startsWith('file:')),'Remote request');
    document.documentElement.dataset.result='passed';
    if(window!==parent)parent.postMessage('passed','*');
}

const tmp=fs.mkdtempSync(path.join(tmpdir(),'pair-trial-qa-'));
try {
    for(const file of ['PairTrialModel.js','PairTrial.js']){
        fs.copyFileSync(path.join(__dirname,file),path.join(tmp,file));
    }
    const file=path.join(tmp,'PairTrial.html');
    const html=fs.readFileSync(path.join(__dirname,'PairTrial.html'),'utf8');
    fs.writeFileSync(file,html.replace('</body>','<script defer src="check.js"></script></body>'));
    // Give asynchronous file reads time to finish before Chrome exhausts its virtual clock.
    fs.writeFileSync(path.join(tmp,'check.js'),'const pulse=setInterval(()=>{},2);('+exercise.toString()+')().catch(e=>{console.error(String(e),e.stack);document.documentElement.dataset.failure=e.message;}).finally(()=>clearInterval(pulse));');
    for(const width of [1280,860,375,320]){
        const input=width>=500?file:path.join(tmp,'frame.html');
        if(input!==file){
            fs.writeFileSync(input,'<style>body{margin:0}iframe{border:0}</style><script>onmessage=e=>document.documentElement.dataset.result=e.data</script><iframe width="'+width+'" height="1150" src="PairTrial.html"></iframe>');
        }
        const flags=['--headless','--mute-audio','--disable-audio-output','--disable-sync','--disable-background-networking',
            '--host-resolver-rules=MAP * ~NOTFOUND','--disable-default-apps','--no-first-run','--user-data-dir='+path.join(tmp,'profile'),
            '--enable-logging=stderr','--virtual-time-budget=16000','--dump-dom','--window-size='+Math.max(width,640)+',1190'];
        if(process.env.PAIR_TRIAL_CAPTURE_DIR)
            flags.push('--screenshot='+path.resolve(process.env.PAIR_TRIAL_CAPTURE_DIR,'pair-trial-'+width+'.png'));
        const result=spawnSync(browser,[...flags,pathToFileURL(input).href],{encoding:'utf8',timeout:25000});
        const errors=(result.stderr||'').split('\n').filter(line=>line.includes('CONSOLE')).join('\n');
        assert.equal(result.status,0,String(result.error||errors||result.stderr));
        assert.ok(result.stdout.includes('data-result="passed"'),errors||'Missing verification at '+width+'px '+result.stdout.slice(0,175)+' '+result.stdout.match(/id="feedback".*?</)?.[0]);
        console.log('Passed offline browser scenarios at '+width+'px');
    }
}finally{
    fs.rmSync(tmp,{recursive:true,force:true});
}
