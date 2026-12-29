// Check both studies without a network, survey data, accounts or a real storefront.
'use strict';
async function exercise(){
    const by=id=>document.getElementById(id);
    const check=(ok,msg)=>{if(!ok)throw Error(location.hash+' '+msg)};
    const image=by('scene'),nav=document.querySelector('nav');
    const fit=()=>check(document.documentElement.scrollWidth<=innerWidth+1,'Page overflow');
    const loaded=()=>new Promise((resolve,reject)=>{
        if(image.complete && image.naturalWidth)resolve();
        else {
            image.addEventListener('load',resolve,{once:true});
            image.addEventListener('error',()=>reject(Error('Missing image')),{once:true});
        }
    });
    async function open(hash){
        history.replaceState(null,'','#'+hash);
        dispatchEvent(new HashChangeEvent('hashchange'));
        await loaded();
        check(!nav.hidden && !by('more').hidden && !by('more').disabled,'Disabled preview');
        fit();
    }
    check(nav.hidden,'An invalid link should not start a study');
    for(const language of ['en','ja']){
        let offer,details;
        for(const focus of ['walk','rail','routes','weather']){
            const key=focus+(language==='ja'?'-ja':'');
            await open(key);
            const file={routes:'LocalSun',weather:'AfterDark'}[focus]||'AkasakaStairs';
            check(image.src.endsWith('/'+file+'.jpg') && image.naturalWidth>0,'Wrong frame');
            check(document.documentElement.lang===language,'Language');
            check(by('pairs').hidden===(focus!=='routes'),'Transfer diagram');
            if(focus==='routes')check(by('pairs').children.length===4,'Missing transfer');
            if(focus==='weather'){
                check(/demo|体験版/.test(by('station').textContent),'Free features');
                check(/Yamanote Line|山手線/.test(document.querySelector('h1').textContent),'Paid route');
            }
            const text=['body','more','stop'].map(k=>by(k).textContent).join(' ');
            offer??=text;
            check(text.includes('9.99') && /share interior designs|共通の内装/.test(text) && text===offer,'Different price or prompt');
            by('more').click();
            await loaded();
            check(image.src.endsWith('/AkasakaStairs.jpg') && by('pairs').hidden,'Different destination');
            details??=by('body').textContent;
            check(by('more').hidden && details===by('body').textContent && details.includes('29'),'Different offer');
            fit();
            by('stop').click();
            check(nav.hidden,'Unable to finish');
        }
        for(const focus of ['routes','weather']){
            await open(focus+(language==='ja'?'-ja':''));
            by('stop').click();
            check(nav.hidden && document.querySelector('figure').hidden,'Unable to decline');
        }
    }
    await open('routes');
    check(performance.getEntriesByType('resource').every(r=>r.name.startsWith('file:')),'Remote request');
    document.documentElement.dataset.result='passed';
    if(window!==parent)parent.postMessage('passed','*');
}
require('./offline_browser.cjs')(exercise,'NextTrip',[],'next-trip',process.env.NEXT_TRIP_CAPTURE_DIR,
    ['LocalSun.jpg','AfterDark.jpg','AkasakaStairs.jpg']);
