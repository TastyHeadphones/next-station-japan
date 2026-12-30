// Optional visual and interaction test. Supply a local Chrome-compatible binary.
// No driver, downloads, network listeners, existing profiles or sound.
'use strict';
const fs=require('node:fs');
const path=require('node:path');
const {pathToFileURL}=require('node:url');
const {spawn}=require('node:child_process');
const {tmpdir}=require('node:os');
const assert=require('node:assert/strict');
const browser=process.argv[2];
if(!browser || !fs.existsSync(browser))throw Error('Pass the path to a local Chrome or Chromium executable');

// Blob and file reads run in real time. A headless --dump-dom with a virtual
// time budget can finish before these reads, even with an active timer.
// Use Chromium's local debugging pipe to await the actual result instead.
// No TCP port. Only one request is outstanding at any time.
async function verify(file,width,screenshot){
    const flags=['--headless','--mute-audio','--disable-audio-output','--disable-sync','--disable-background-networking',
        '--host-resolver-rules=MAP * ~NOTFOUND','--disable-default-apps','--no-first-run',
        '--user-data-dir='+path.join(path.dirname(file),'profile'),'--remote-debugging-pipe','about:blank'];
    const child=spawn(browser,flags,{stdio:['ignore','ignore','pipe','pipe','pipe'],timeout:60000,killSignal:'SIGKILL'});
    const [input,output]=child.stdio.slice(3);
    let seq=0,request,buffer='',errors='',startupError;
    const closed=new Promise(resolve=>{
        child.on('error',e=>{startupError=e;});
        child.on('close',(code,signal)=>{
            request?.reject(startupError||Error('Browser closed before result: '+(signal||code)+' '+errors));
            resolve(code);
        });
    });
    child.stderr.on('data',chunk=>{errors=(errors+chunk).slice(-1500);});
    input.on('error',e=>request?.reject(e));
    output.setEncoding('utf8');
    output.on('data',chunk=>{
        buffer+=chunk;
        let end;
        while((end=buffer.indexOf('\0'))>=0){
            const msg=JSON.parse(buffer.slice(0,end));
            buffer=buffer.slice(end+1);
            if(!request||msg.id!==seq)continue;
            if(msg.error)request.reject(Error(msg.error.message));
            else request.resolve(msg.result);
            request=null;
        }
    });
    let sessionId;
    const call=(method,params={})=>new Promise((resolve,reject)=>{
        request={resolve,reject};
        input.write(JSON.stringify({id:++seq,method,params,sessionId})+'\0');
    });
    try{
        const {targetId}=await call('Target.createTarget',{url:'about:blank'});
        sessionId=(await call('Target.attachToTarget',{targetId,flatten:true})).sessionId;
        // Exercise the exact viewport, including widths below Chrome's
        // minimum window size, without an iframe and postMessage handoff.
        await call('Emulation.setDeviceMetricsOverride',{width,height:width<500?1150:1190,deviceScaleFactor:1,mobile:false});
        const nav=await call('Page.navigate',{url:pathToFileURL(file).href});
        assert.ok(!nav.errorText,nav.errorText);
        const {result,exceptionDetails}=await call('Runtime.evaluate',{awaitPromise:true,returnByValue:true,expression:`
            (async()=>{
                if(document.readyState!=='complete')
                    await new Promise(resolve=>window.addEventListener('load',resolve,{once:true}));
                await window.offlineTrial;
                const d=document.documentElement.dataset;
                return {result:d.result,failure:d.failure,width:innerWidth};
            })()`});
        assert.ok(!exceptionDetails,exceptionDetails?.text);
        assert.equal(result.value.width,width,'Unexpected viewport');
        assert.ok(!result.value.failure,result.value.failure);
        assert.equal(result.value.result,'passed','Missing verification');
        if(screenshot){
            const {data}=await call('Page.captureScreenshot',{format:'png'});
            fs.writeFileSync(screenshot,Buffer.from(data,'base64'));
        }
        sessionId=undefined;
        await call('Browser.close');
        assert.equal(await closed,0,errors);
    }catch(e){
        child.kill('SIGKILL');
        await closed;
        throw Error(path.basename(file)+' at '+width+'px: '+e.message,{cause:e});
    }
}

module.exports=async(exercise,name,files,prefix,captureDir,images=[])=>{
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
        const check='window.offlineTrial=('+exercise.toString()+')().catch(e=>{document.documentElement.dataset.failure=String(e);});';
        const code=files.length?'<script defer src="check.js"></script>':'<script>'+check+'</script>';
        if(files.length)fs.writeFileSync(path.join(tmp,'check.js'),check);
        fs.writeFileSync(file,html.replace('</body>',()=>code+'</body>'));
        for(const width of [1280,860,375,320]){
            await verify(file,width,captureDir&&path.resolve(captureDir,prefix+'-'+width+'.png'));
            console.log('Passed offline browser scenarios at '+width+'px');
        }
    }finally{
        fs.rmSync(root,{recursive:true,force:true});
    }
};
