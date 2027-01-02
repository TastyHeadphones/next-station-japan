// Optional browser interaction test for RideView.html.
// Usage: node test_ride_view_browser.cjs /path/to/chrome [captureDir]
// Uses offline_browser.cjs: local Chromium over a debugging pipe, no network,
// no driver, no downloads. Capture the download in memory.
'use strict';
const fs=require('node:fs');
const path=require('node:path');
const assert=require('node:assert/strict');
const offlineBrowser=require('./offline_browser.cjs');

// The page must be self-contained: inline script only.
const html=fs.readFileSync(path.join(__dirname,'RideView.html'),'utf8');
assert.ok(!/<script\b[^>]*\bsrc\s*=/i.test(html),'RideView.html must not load external scripts');
assert.ok(/<script\b[^>]*>[\s\S]*?\S[\s\S]*?<\/script>/i.test(html),'RideView.html must contain an inline script');

// Runs inside the page. Must not reference anything outside its own body.
async function exercise(){
    const $=s=>document.querySelector(s);
    const fail=m=>{throw Error(m);};
    const ok=(c,m)=>{if(!c)fail(m);};
    const sleep=ms=>new Promise(r=>setTimeout(r,ms));
    const waitFor=async(cond,what,ms=5000)=>{
        const end=Date.now()+ms;
        while(!cond()){
            if(Date.now()>end)fail('Timed out waiting for '+what+'; status: '+JSON.stringify(status.textContent));
            await sleep(20);
        }
    };
    const hex=async bytes=>[...new Uint8Array(await crypto.subtle.digest('SHA-256',bytes))]
        .map(b=>b.toString(16).padStart(2,'0')).join('');
    const tryRecord=async()=>{try{return await window.makeRecord();}catch{return null;}};

    const input=$('#report'),status=$('#status'),save=$('#save'),form=$('form#ride'),notes=$('#notes');
    ok(input&&input.type==='file','Missing file input #report');
    ok(status,'Missing #status');
    ok(save,'Missing #save');
    ok(form,'Missing form#ride');
    ok(notes&&notes.tagName==='TEXTAREA','#notes must be a textarea');
    ok(typeof window.makeRecord==='function','window.makeRecord must be a function');
    ok([...document.scripts].every(s=>!s.src),'External script found');

    const selects=[...form.querySelectorAll('select')];
    ok(selects.length===5,'Expected five selects in #ride, found '+selects.length);
    const outcomes=['clear','issue','unseen'];
    for(const s of selects){
        ok(s.value==='','Select '+(s.name||s.id)+' must default to empty');
        const values=[...s.options].map(o=>o.value).filter(Boolean).sort();
        ok(JSON.stringify(values)===JSON.stringify([...outcomes].sort()),
            'Select '+(s.name||s.id)+' options must be clear, issue, unseen; got '+values.join(','));
        ok(![...s.options].some(o=>o.value&&o.defaultSelected),'Select '+(s.name||s.id)+' preselects an answer');
    }
    ok(save.disabled,'#save must be disabled before a report is loaded');

    const good={stage:'complete',windowsGameplayVerified:true,mode:'windows-play',edition:'local',soloRide:true,passed:true,pairedRun:{session:'a'.repeat(32)},
        rides:[{line:'M'},{line:'T'},{line:'JY',renderer:'Direct3D 11'}]};

    const load=async text=>{
        const bytes=new TextEncoder().encode(text);
        const dt=new DataTransfer();
        dt.items.add(new File([bytes],'Full-WindowsQA.json',{type:'application/json'}));
        input.files=dt.files;
        input.dispatchEvent(new Event('change',{bubbles:true}));
        return bytes;
    };
    const loadGood=async text=>{
        const bytes=await load(text);
        await waitFor(()=>status.textContent.includes('Direct3D 11')&&!save.disabled,'ready state');
        return hex(bytes);
    };
    const loadBad=async(text,label)=>{
        const before=status.textContent;
        await load(text);
        await waitFor(()=>status.textContent!==before&&save.disabled,'rejection of '+label);
        // Let any pending file read settle, then confirm nothing re-enabled saving.
        await sleep(300);
        ok(save.disabled,'#save re-enabled after '+label);
    };
    const choose=async values=>{
        selects.forEach((s,i)=>{
            s.value=values[i];
            s.dispatchEvent(new Event('input',{bubbles:true}));
            s.dispatchEvent(new Event('change',{bubbles:true}));
        });
        await sleep(0);
    };
    const setNotes=async text=>{
        notes.value=text;
        notes.dispatchEvent(new Event('input',{bubbles:true}));
        notes.dispatchEvent(new Event('change',{bubbles:true}));
        await sleep(0);
    };
    const noOverflow=where=>{
        const w=document.documentElement.clientWidth;
        ok(document.documentElement.scrollWidth<=w,'Horizontal overflow '+where+': '+document.documentElement.scrollWidth+'>'+w);
        for(const el of document.body.querySelectorAll('*')){
            const r=el.getBoundingClientRect();
            if(!r.width||getComputedStyle(el).position==='fixed')continue;
            ok(r.left>=-1&&r.right<=w+1,
                '<'+el.tagName.toLowerCase()+(el.id?'#'+el.id:'')+'> overflows viewport '+where);
        }
    };

    noOverflow('before load');

    // Ready.
    const goodSha=await loadGood(JSON.stringify(good));

    // No automatic answers after a report loads.
    ok(selects.every(s=>s.value===''),'Selects were filled automatically');
    ok(notes.value==='','Notes were filled automatically');
    ok(!form.checkValidity(),'Form must be incomplete until every select is answered');
    {
        const r=await tryRecord();
        ok(!r||!outcomes.includes(r.outcome),'makeRecord produced an outcome with no answers');
    }
    noOverflow('when ready');

    // All clear.
    await choose(['clear','clear','clear','clear','clear']);
    ok(!notes.required,'Notes must not be required without an issue');
    ok(form.checkValidity(),'All-clear form should be valid without notes');
    {
        const r=await window.makeRecord();
        ok(r&&r.outcome==='clear','All clear should give outcome clear, got '+(r&&r.outcome));
        ok(String(r.fullSha256).toLowerCase()===goodSha,'fullSha256 must match file bytes');
        ok(r.notes==='','Notes should be empty, got '+JSON.stringify(r.notes));
    }

    // Clear and unseen, no issue.
    await choose(['clear','unseen','clear','clear','unseen']);
    ok(!notes.required,'Notes must not be required for unseen');
    {
        const r=await window.makeRecord();
        ok(r&&r.outcome==='unseen','Clear+unseen should give outcome unseen, got '+(r&&r.outcome));
    }

    // Mixed outcomes with an issue: notes become required.
    await choose(['clear','issue','unseen','clear','unseen']);
    ok(notes.required,'Notes must be required when any select is issue');
    ok(!form.checkValidity(),'Form with an issue and empty notes must be invalid');
    {
        const r=await tryRecord();
        ok(!r||r.outcome!=='issue'||r.notes,'makeRecord returned an issue without notes');
    }
    const text='JY line flickers at the tunnel exit on Direct3D 11. '+'Long note without spaces: '+'x'.repeat(300);
    await setNotes(text);
    ok(form.checkValidity(),'Form with an issue and notes should be valid');
    {
        const r=await window.makeRecord();
        ok(r&&r.outcome==='issue','Mixed outcomes with an issue should give outcome issue, got '+(r&&r.outcome));
        ok(String(r.fullSha256).toLowerCase()===goodSha,'fullSha256 must match file bytes');
        ok(r.notes===text,'makeRecord notes must match #notes');
        ok(r.mode==='ride-view-v1'&&Object.keys(r.checks).length===5,'Missing observation fields');
    }
    const original=HTMLAnchorElement.prototype.click;
    const makeUrl=URL.createObjectURL;
    let blob,download;
    try{
        URL.createObjectURL=file=>{download=file;return makeUrl.call(URL,file);};
        HTMLAnchorElement.prototype.click=function(){
            ok(this.download==='RideView.json','Expected the observation filename');
            blob=this.href;
        };
        save.click();
    }finally{ HTMLAnchorElement.prototype.click=original;URL.createObjectURL=makeUrl; }
    ok(await download.text()===JSON.stringify(window.makeRecord(),null,2),'Downloaded data differs');
    ok(blob&&blob.startsWith('blob:'),'Expected a local download');
    noOverflow('with mixed outcomes and long notes');

    // Bad demo replacements reset #save. Reload a good report between each.
    const bad=[
        ['demo edition',{...good,edition:'demo'}],
        ['demo mode',{...good,mode:'windows-demo'}],
        ['incomplete',{...good,stage:'cleanup'}],
        ['failed run',{...good,passed:false}],
        ['not solo',{...good,soloRide:false}],
        ['short session',{...good,pairedRun:{session:'a'.repeat(31)}}],
        ['missing renderer',{...good,rides:[{line:'M'},{line:'T'},{line:'JY'}]}],
    ];
    for(const [label,report] of bad){
        await loadGood(JSON.stringify(good));
        ok(!save.disabled,'#save should be enabled before replacing with '+label);
        await loadBad(JSON.stringify(report),label);
        if(label==='missing renderer')
            ok(!status.textContent.includes('Direct3D 11'),'Status still claims Direct3D 11 after '+label);
        const r=await tryRecord();
        ok(!r||String(r.fullSha256).toLowerCase()!==goodSha,'makeRecord kept the previous report after '+label);
    }
    await loadGood(JSON.stringify(good));
    await loadBad('{"mode":"windows-play",','malformed JSON');
    noOverflow('after rejection');

    // A different valid file gives its own hash; no answers carried over automatically.
    const otherSha=await loadGood(JSON.stringify(good,null,2));
    ok(otherSha!==goodSha,'Test files should differ');
    await choose(['unseen','clear','clear','clear','clear']);
    await setNotes('');
    {
        const r=await window.makeRecord();
        ok(r&&r.outcome==='unseen','Expected unseen, got '+(r&&r.outcome));
        ok(String(r.fullSha256).toLowerCase()===otherSha,'fullSha256 must follow the replacement file');
    }
    ok(!save.disabled,'#save should be enabled when ready');
    ok(status.textContent.includes('Direct3D 11'),'Ready status must mention Direct3D 11');
    noOverflow('final ready state');

    document.documentElement.dataset.result='passed';
}

offlineBrowser(exercise,'RideView',[],'rideview',process.argv[3]).catch(e=>{
    console.error(e);
    process.exitCode=1;
});
