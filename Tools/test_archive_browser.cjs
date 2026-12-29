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

function exercise(){
    const ok=(condition,label)=>{if(!condition)throw Error(label);};
    const find=key=>document.querySelector('[data-act="'+key+'"]');
    const text=()=>document.getElementById('player').innerText;
    const check=label=>{
        ok(document.documentElement.scrollWidth<=window.innerWidth+1,'Page overflow on '+label);
        for(const box of document.querySelectorAll('article,aside,button,.choice,dd')){
            ok(box.clientWidth+1>=box.scrollWidth,'Overflow on '+label+' '+box.tagName);
        }
        ok(document.getElementById('state').textContent.length>0,'Missing state');
        ok(!document.querySelector('form,a,input,iframe,audio,video'),'Unexpected collection, navigation or playback');
    };
    const click=(key,match)=>{
        ok(find(key),'Missing button '+key);
        find(key).click();
        check(key);
        ok(document.activeElement.id==='state','Focus lost on '+key);
        if(match)ok(text().includes(match),'Missing '+match+' on '+key);
    };
    check('initial');
    click('base','Base game only');click('compare');
    click('annual','31 Jan 2029');click('deny','Choose how to travel');
    click('annual');click('approve');click('deny','Choose how to travel');click('reset');
    click('monthly','29 Feb 2028');click('approve','Checking payment');
    ok(!find('monthly')&&!find('annual'),'Offered duplicate');
    click('offline','unavailable');click('online','Checking payment');
    click('settle','Archive access active');
    ok(document.getElementById('events').textContent.includes('O3'),'Order missing');
    click('guest','Family member');
    ok(!find('cancel')&&!document.body.textContent.includes('O3'),'Owner details leaked');
    click('owner','Archive access active');
    click('renew','31 Mar 2028');
    click('fail','Payment needs attention');click('recover','2 May 2028');
    click('refund','Refund confirmed');click('compare','Choose how to travel');
    click('annual');click('approve');click('settle');click('chargeback','Chargeback recorded');
    click('reset');click('monthly');click('approve');click('settle');
    click('cancel','Renewal cancelled');
    ok(!find('annual')&&!find('renew'),'Overlapping terms');
    click('resume','Archive access active');click('cancel');
    click('end','Paid term ended');click('compare');
    click('annual');click('approve');click('settle','28 Feb 2029');
    click('close','Renewal cancelled');click('end','Archive service closed');
    click('reset','Choose how to travel');
    if(innerWidth>600){
        click('monthly');click('approve');click('settle');click('fail');
        document.getElementById('ledger').open=true;
    }
    ok(performance.getEntriesByType('resource').every(r=>r.name.startsWith('file:')),'Remote request');
    window.scrollTo(0,0);
    document.documentElement.dataset.result='passed';
}

const tmp=fs.mkdtempSync(path.join(tmpdir(),'archive-qa-'));
try {
    for(const file of ['ArchiveModel.js','ArchiveClub.js']){
        fs.copyFileSync(path.join(__dirname,file),path.join(tmp,file));
    }
    const file=path.join(tmp,'ArchiveClub.html');
    const html=fs.readFileSync(path.join(__dirname,'ArchiveClub.html'),'utf8');
    fs.writeFileSync(file,html.replace('</body>','<script src="check.js"></script></body>'));
    fs.writeFileSync(path.join(tmp,'check.js'),'('+exercise.toString()+')();');
    for(const width of [1280,860,375,320]){
        const input=width>=500?file:path.join(tmp,'frame.html');
        if(input!==file){
            fs.writeFileSync(input,'<style>body{margin:0}iframe{border:0}</style><script>onmessage=e=>document.documentElement.dataset.result=e.data</script><iframe width="'+width+'" height="1150" src="ArchiveClub.html"></iframe>');
            fs.writeFileSync(path.join(tmp,'check.js'),'('+exercise.toString()+')();parent.postMessage(document.documentElement.dataset.result,"*");');
        }
        const flags=['--headless','--mute-audio','--disable-audio-output','--disable-sync','--disable-background-networking',
            '--host-resolver-rules=MAP * ~NOTFOUND','--disable-default-apps','--no-first-run','--user-data-dir='+path.join(tmp,'profile'),
            '--enable-logging=stderr','--virtual-time-budget=500','--dump-dom','--window-size='+Math.max(width,640)+',1190'];
        if(process.env.ARCHIVE_CAPTURE_DIR)
            flags.push('--screenshot='+path.resolve(process.env.ARCHIVE_CAPTURE_DIR,'archive-'+width+'.png'));
        const result=spawnSync(browser,[...flags,pathToFileURL(input).href],{encoding:'utf8',timeout:25000});
        const errors=(result.stderr||'').split('\n').filter(line=>line.includes('CONSOLE')).join('\n');
        assert.equal(result.status,0,String(result.error||errors||result.stderr));
        assert.ok(result.stdout.includes('data-result="passed"'),errors||'Missing verification at '+width+'px');
        console.log('Passed offline browser scenarios at '+width+'px');
    }
}finally{
    fs.rmSync(tmp,{recursive:true,force:true});
}
