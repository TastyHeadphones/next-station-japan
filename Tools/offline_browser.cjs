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

module.exports=(exercise,name,files,prefix,captureDir,images=[])=>{
    const root=fs.mkdtempSync(path.join(tmpdir(),prefix+'-qa-'));
    const tmp=path.join(root,'Tools');
    try {
        fs.mkdirSync(tmp);
        if(images.length){
            fs.mkdirSync(path.join(root,'Docs'));
            for(const image of images){
                assert.equal(path.basename(image),image);
                fs.copyFileSync(path.join(__dirname,'../Docs',image),path.join(root,'Docs',image));
            }
        }
        for(const file of files){
            fs.copyFileSync(path.join(__dirname,file),path.join(tmp,file));
        }
        const file=path.join(tmp,name+'.html');
        const html=fs.readFileSync(path.join(__dirname,name+'.html'),'utf8');
        // Preserve the worksheet's own script policy. The calculator is self-contained.
        // Emit a completion or failure for narrow frames too. Blob reads
        // use real I/O even while Chromium advances its virtual timers.
        const check='const pulse=setInterval(()=>{},3);('+exercise.toString()+')().catch(e=>{console.error(String(e),e.stack);document.documentElement.dataset.failure=e.message;if(parent!==window)parent.postMessage({failure:String(e)},"*");}).finally(()=>clearInterval(pulse));';
        const code=files.length?'<script defer src="check.js"></script>':'<script>'+check+'</script>';
        if(files.length)fs.writeFileSync(path.join(tmp,'check.js'),check);
        fs.writeFileSync(file,html.replace('</body>',()=>code+'</body>'));
        for(const width of [1280,860,375,320]){
            const input=width>=500?file:path.join(tmp,'frame.html');
            if(input!==file){
                fs.writeFileSync(input,'<style>body{margin:0}iframe{border:0}</style><script>onmessage=e=>{if(e.source!==frames[0])return;const d=document.documentElement.dataset;if(e.data?.failure)d.failure=e.data.failure;else d.result=e.data}</script><iframe width="'+width+'" height="1150" src="'+name+'.html"></iframe>');
            }
            const flags=['--headless','--mute-audio','--disable-audio-output','--disable-sync','--disable-background-networking',
                '--host-resolver-rules=MAP * ~NOTFOUND','--disable-default-apps','--no-first-run','--user-data-dir='+path.join(tmp,'profile'),
                '--enable-logging=stderr','--virtual-time-budget=60000','--dump-dom','--window-size='+Math.max(width,640)+',1190'];
            if(captureDir)
                flags.push('--screenshot='+path.resolve(captureDir,prefix+'-'+width+'.png'));
            const result=spawnSync(browser,[...flags,pathToFileURL(input).href],{encoding:'utf8',timeout:60000});
            const errors=(result.stderr||'').split('\n').filter(line=>line.includes('CONSOLE')).join('\n');
            assert.equal(result.status,0,String(result.error||errors||result.stderr));
            const failure=result.stdout.match(/data-failure="([^"]*)"/);
            if(failure)assert.fail(name+' at '+width+'px: '+failure[1]);
            assert.ok(result.stdout.includes('data-result="passed"'),errors||'Missing verification at '+width+'px '+result.stdout.slice(0,175)+' '+result.stdout.match(/id="feedback".*?</)?.[0]);
            console.log('Passed offline browser scenarios at '+width+'px');
        }
    }finally{
        fs.rmSync(root,{recursive:true,force:true});
    }
};
