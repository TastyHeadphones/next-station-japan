'use strict';
// Exercise real local media. Simulate the user closing a tab with an outstanding slot.
// No native downloads. Browser flags in offline_browser.cjs also disable audio output.
async function exercise(){
    const base=document.createElement('base');
    base.href='__STUDY_FILE__';
    document.head.prepend(base);
    const by=id=>document.getElementById(id);
    const check=(condition,label)=>{if(!condition)throw Error(label);};
    const wait=async(test,label)=>{
        for(let i=0;i<300;i++){
            if(test())return;
            await new Promise(resolve=>setTimeout(resolve,25));
        }
        throw Error('Timed out: '+label+' '+(by('media')?.textContent||''));
    };
    const fit=()=>check(document.documentElement.scrollWidth<=innerWidth,'horizontal overflow');
    const click=id=>{check(by(id)&&!by(id).disabled&&!by(id).hidden,'cannot click '+id);by(id).click();};
    const select=(id,value)=>{by(id).value=value;by(id).dispatchEvent(new Event('change'));};
    const publicView=()=>{fit();check(!/slot|film|still|B5|track 1|assigned|Media failure/i.test(document.body.innerText),'revealed study');};
    let saved;
    URL.createObjectURL=blob=>{saved=blob;return 'blob:null/';};
    HTMLAnchorElement.prototype.click=()=>{};
    window.confirm=()=>true;
    const read=async()=>JSON.parse(await saved.text());
    const lang={1280:'en',860:'ja',375:'de',320:'ru'}[innerWidth];
    fit();
    check(by('language').options.length===10,'languages');
    check(by('assign').disabled,'missing files allowed');
    const model=window.TokyoStudy;
    let previous=model.blank(lang);
    for(let i=0;i<34;i++){
        previous=model.close(model.assign(previous,()=>i%2?.99:0),
            {status:'done',choice:'none',scope:'correct',route:'correct',exposure:'ended'});
    }
    previous=model.assign(previous,()=>.99);
    const input=new DataTransfer();
    input.items.add(new File([JSON.stringify(previous)],'backup.json',{type:'application/json'}));
    by('restore').files=input.files;
    by('restore').dispatchEvent(new Event('change'));
    await wait(()=>!!by('save'),'restore');
    check((await read()).rows[34].status==='lost','lost assignment');
    check(by('language').disabled&&by('language').value===lang,'locale unlocked');
    click('check');
    await wait(()=>by('check').textContent==='Both files ready','image and video preflight');
    check(by('assign').disabled,'consent not required');
    async function start(probability){
        Math.random=()=>probability;
        click('consent');click('assign');
        check(!document.querySelector('img,video')&&(await read()).rows.at(-1).status==='assigned','handoff leaked');
        publicView();
        click('begin');
        check(document.documentElement.lang===lang && document.querySelectorAll('.route').length===2,'mock captions');
        publicView();
    }
    Math.random=()=>0;
    click('consent');click('assign');click('decline');click('staff');
    check(!by('choice')&&!document.querySelector('img,video'),'nonstarter asked for choice');
    click('withdraw');
    check((await read()).rows.at(-1).status==='withdrawn','withdrawal before viewing');
    await start(.99);
    const ending=document.querySelector('video');
    await wait(()=>ending.currentTime>0,'video ready to finish');
    ending.currentTime=ending.duration-.15;
    await wait(()=>!!by('staff'),'automatic return at end of film');
    click('staff');select('choice','none');click('next');select('scope','correct');select('route','correct');click('record');
    check((await read()).rows.at(-1).exposure==='ended','ended film outcome');
    await start(0);
    await wait(()=>document.querySelector('img')?.complete && document.querySelector('img')?.naturalWidth===1280,'still visible');
    await document.querySelector('img').decode();
    click('done');publicView();click('staff');check(by('next'),document.body.innerText);
    check(by('next').disabled&&by('follow').hidden&&by('record').hidden,'private scoring order');
    select('choice','13');click('next');
    check(by('choice').disabled&&!by('follow').hidden&&by('record').disabled,'choice lock');
    select('scope','skip');select('route','unknown');fit();click('record');
    const row=(await read()).rows.at(-1);
    check(row.scope==='skip'&&row.route==='unknown'&&row.exposure==='early','skip lost');
    await start(.99);
    const v=document.querySelector('video');
    check(!v.autoplay&&v.muted&&v.defaultMuted&&!v.controls&&v.volume===0,'film is not silent');
    await wait(()=>v.currentTime>0 && v.videoWidth===1280,'muted video decodes');
    document.dispatchEvent(new KeyboardEvent('keydown',{key:'Escape'}));
    check(v.paused&&!v.hasAttribute('src'),'video not stopped');
    click('staff');click('withdraw');
    check((await read()).rows.at(-1).status==='withdrawn'&&!document.querySelector('table'),'interim results revealed');
    await start(0);
    await wait(()=>document.querySelector('img')?.complete && document.querySelector('img')?.naturalWidth===1280,'last image');
    if(innerWidth===860){
        await document.querySelector('img').decode();
        click('done');click('staff');
        select('choice','01');click('next');select('scope','correct');select('route','b2');click('record');
        check(!by('assign')&&document.querySelector('table')&&model.summary(await read()).decision==='inconclusive','final report');
        fit();
        select('slot','37');click('erase');
        check(!Object.hasOwn((await read()).rows[37],'choice'),'withdrawal left choice');
    }
    document.documentElement.dataset.result='passed';
}
const {pathToFileURL}=require('node:url');
const {join}=require('node:path');
const url=pathToFileURL(join(__dirname,'TokyoStudy.html')).href;
exercise.toString=()=>Function.prototype.toString.call(exercise).replace('__STUDY_FILE__',()=>url);
require('./offline_browser.cjs')(exercise,'TokyoStudy',['TokyoStudyModel.js','TokyoStudy.js'],'tokyo-study',
    process.env.TOKYO_STUDY_CAPTURE_DIR).catch(e=>{console.error(e);process.exitCode=1;});
