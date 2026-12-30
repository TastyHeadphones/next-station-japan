'use strict';
// Exercise real local media. Simulate the user closing a tab with an outstanding slot.
// No native downloads. Browser flags in offline_browser.cjs also disable audio output.
async function exercise(){
    const version=Number('__PROTOCOL__'),balance=version===2;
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
    const publicView=()=>{fit();check(!/slot|film|still|track 1|assigned|Media failure|scoring|unknown/i.test(document.body.innerText),'revealed study');};
    const staff=()=>{
        click('staff');
        if(balance)check(!/slot|film|card|still|early|Reached end/i.test(document.body.innerText)&&!by('picture'),'scorer could infer assignment');
    };
    const next=()=>{
        click('next');
        if(balance){
            check(!by('choice')&&!by('scope')&&by('follow').hidden,'choice not separated from scoring');
            click('score');
            check(!by('first')&&!by('choice')&&!/slot|film|card|still|early|Reached end|to Tokyo|via Tokyo/.test(document.body.innerText),'scoring leak');
        }else check(by('choice').disabled,'legacy choice lock');
        check(!by('follow').hidden&&by('record').disabled,'answers not required');
    };
    const desk=()=>{
        if(!balance)return;
        check(!document.querySelector('table')&&!by('save'),'scorer saw allocation');
        click('desk');
    };
    const record=()=>{
        if(balance){
            check(by('record').disabled,'mask status optional');
            select('mask','hidden');
        }
        click('record');desk();
    };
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
    check(by('protocol').value==='2','wrong default study');
    if(!balance)select('protocol','1');
    const restore=s=>{
        const input=new DataTransfer();
        input.items.add(new File([JSON.stringify(s)],'backup.json',{type:'application/json'}));
        by('restore').files=input.files;
        by('restore').dispatchEvent(new Event('change'));
    };
    restore(model.blank(lang,balance?1:2));
    await wait(()=>by('message').textContent.includes('Invalid file'),'mixed protocol rejected');
    check(!saved,'incompatible import triggered save');
    let previous=model.blank(lang,version);
    for(let i=0;i<34;i++){
        previous=model.close(model.assign(previous,()=>i%2?.99:0),
            {status:'done',choice:'none',scope:'correct',route:'correct',exposure:'ended',...(balance?{mask:'hidden'}:{})});
    }
    previous=model.assign(previous,()=>.99);
    restore(previous);
    await wait(()=>!!by('save'),'restore');
    check((await read()).rows[34].status==='lost','lost assignment');
    check(by('language').disabled&&by('language').value===lang,'locale unlocked');
    check(by('protocol').disabled&&by('protocol').value===String(version),'protocol unlocked');
    if(balance && innerWidth===1280){
        // A bad second frame must block both arms, never fall back to the single image.
        const Image=window.Image;
        const probes=[];
        window.Image=function(){
            const image=new Image();probes.push(image);return image;
        };
        try{click('check');}finally{window.Image=Image;}
        const lower=probes.find(image=>image.src.endsWith('/TokyoB5.jpg'));
        check(lower,'second frame missing from preflight');
        lower.dispatchEvent(new Event('error'));
        await wait(()=>!by('check').disabled,'failed preflight recovery');
        click('consent');
        check(by('media').textContent.includes('TokyoB5.jpg')&&by('assign').disabled,'failed preflight allowed draw');
        click('consent');
    }
    click('check');
    await wait(()=>by('check').textContent===(balance?'Three files ready':'Both files ready'),'image and video preflight');
    check(by('assign').disabled,'consent not required');
    let wording,filmArea;
    async function start(probability){
        Math.random=()=>probability;
        click('consent');click('assign');
        check(!document.querySelector('img,video')&&(await read()).rows.at(-1).status==='assigned','handoff leaked');
        publicView();
        click('begin');
        check(document.documentElement.lang===lang && document.querySelectorAll('.route').length===2,'mock captions');
        const caption=by('edition')?.innerText;
        check(balance?(caption.includes('M (B2) → JO (B5)')&&caption.length>50):!caption,'edition line');
        const words=caption+document.querySelector('.routes').innerText;
        if(wording)check(wording===words,'text changed by assignment');
        wording=words;
        if(probability===0){
            const images=[...document.querySelectorAll('#picture img')];
            check(images.length===version,'wrong image count');
            check(images[0].src.endsWith('/Tokyo.jpg')&&(!balance||images[1].src.endsWith('/TokyoB5.jpg')),'incorrect frames');
            await Promise.all(images.map(i=>i.decode()));
            check(images.every(i=>i.naturalWidth===1280&&i.naturalHeight===720),'image dimensions');
            if(balance){
                const [a,b]=images.map(i=>i.getBoundingClientRect());
                check(b.left>=a.right||b.top>=a.bottom,'overlapping panels');
                if(innerWidth>=641){
                    const combined=a.width*a.height+b.width*b.height;
                    check(Math.abs(combined/filmArea-1)<.01,'unequal desktop media area');
                }
            }
        }
        publicView();
    }
    Math.random=()=>0;
    click('consent');click('assign');click('decline');staff();
    check(!by('choice')&&!document.querySelector('img,video'),'nonstarter asked for choice');
    click('withdraw');desk();
    check((await read()).rows.at(-1).status==='withdrawn','withdrawal before viewing');
    await start(.99);
    const ending=document.querySelector('video');
    await wait(()=>ending.currentTime>0,'video ready to finish');
    filmArea=ending.getBoundingClientRect().width*ending.getBoundingClientRect().height;
    ending.currentTime=ending.duration-.15;
    await wait(()=>!!by('staff'),'automatic return at end of film');
    staff();select('choice','none');next();select('scope','correct');select('route','correct');record();
    check((await read()).rows.at(-1).exposure==='ended','ended film outcome');
    await start(0);
    await wait(()=>document.querySelector('img')?.complete && document.querySelector('img')?.naturalWidth===1280,'still visible');
    await document.querySelector('img').decode();
    click('done');publicView();staff();check(by('next'),document.body.innerText);
    check(by('next').disabled&&by('follow').hidden&&by('record').hidden,'private scoring order');
    select('choice','13');next();

    select('scope','skip');select('route','unknown');fit();record();
    const row=(await read()).rows.at(-1);
    check(row.choice==='13'&&row.scope==='skip'&&row.route==='unknown'&&row.exposure==='early'&&(!balance||row.mask==='hidden'),'skip lost');
    await start(.99);
    const v=document.querySelector('video');
    check(!v.autoplay&&v.muted&&v.defaultMuted&&!v.controls&&v.volume===0,'film is not silent');
    await wait(()=>v.currentTime>0 && v.videoWidth===1280,'muted video decodes');
    document.dispatchEvent(new KeyboardEvent('keydown',{key:'Escape'}));
    check(v.paused&&!v.hasAttribute('src'),'video not stopped');
    staff();click('withdraw');desk();
    check((await read()).rows.at(-1).status==='withdrawn'&&!document.querySelector('table'),'interim results revealed');
    await start(0);
    await wait(()=>document.querySelector('img')?.complete && document.querySelector('img')?.naturalWidth===1280,'last image');
    if(innerWidth===860){
        await document.querySelector('img').decode();
        click('done');staff();
        select('choice','01');next();select('scope','correct');select('route','b2');record();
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
const version=process.env.TOKYO_STUDY_VERSION||'2';
if(!['1','2'].includes(version))throw Error('Choose 1 (Glance) or 2 (Balance)');
exercise.toString=()=>Function.prototype.toString.call(exercise).replace('__PROTOCOL__',version).replace('__STUDY_FILE__',()=>url);
require('./offline_browser.cjs')(exercise,'TokyoStudy',['TokyoStudyModel.js','TokyoStudy.js'],'tokyo-study',
    process.env.TOKYO_STUDY_CAPTURE_DIR).catch(e=>{console.error(e);process.exitCode=1;});
