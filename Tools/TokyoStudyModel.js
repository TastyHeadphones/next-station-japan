// A fixed local comparison. A slot stays assigned after a missed session or withdrawal.
(function(root, factory) {
    if(typeof module === 'object' && module.exports) module.exports=factory();
    else root.TokyoStudy=factory();
})(globalThis, function(){
    'use strict';
    const languages=['en','zh-Hans','ru','es-ES','pt-BR','de','fr','ja','pl','ko'];
    const choices=['13','01','other','none','unclear','skip','unknown'];
    const scope=['correct','demoWalk','wrong','unclear','skip','unknown'];
    const route=['correct','b2','wrong','unclear','skip','unknown'];
    // No overlap, even for anonymous nonstarts. A pasted row from the other
    // protocol must fail validation instead of silently changing its meaning.
    const protocols=[
        {study:'Tokyo13-Glance',pictures:'still',motion:'film'},
        {study:'Tokyo13-Balance',pictures:'card',motion:'clip'}
    ];
    function protocol(version){
        check(version===1||version===2);
        return protocols[version-1];
    }
    function check(ok){if(!ok) throw Error('Invalid or out-of-order Tokyo study record.');}
    function keys(obj,fields){
        const names=fields.split(' ');
        check(obj && typeof obj==='object' && !Array.isArray(obj) &&
            Object.keys(obj).length===names.length && names.every(k=>Object.hasOwn(obj,k)));
    }
    function blank(language='en',version=1){
        check(languages.includes(language));
        return {study:protocol(version).study,version,language,rows:[]};
    }
    const open=s=>s.rows.at(-1)?.status==='assigned';
    function validate(s){
        keys(s,'language rows study version');
        const p=protocol(s.version);
        check(s.study===p.study && languages.includes(s.language) &&
            Array.isArray(s.rows) && s.rows.length<=40);
        let still=0,film=0;
        for(let i=0;i<s.rows.length;i++){
            const r=s.rows[i];
            if(r?.status==='done'){
                keys(r,s.version===1?'arm choice exposure route scope status':'arm choice exposure mask route scope status');
                if(s.version===2)check(['hidden','known','unsure'].includes(r.mask));
                check(['ended','early'].includes(r.exposure) && choices.includes(r.choice) &&
                    scope.includes(r.scope) && route.includes(r.route));
            }else{
                keys(r,'arm status');
                check(['lost','withdrawn','failed'].includes(r.status) ||
                    (r.status==='assigned' && i===s.rows.length-1));
            }
            check(r.arm===p.motion?++film<=20:r.arm===p.pictures && ++still<=20);
        }
        return s;
    }
    function assign(s,rand=Math.random){
        validate(s);
        check(!open(s) && s.rows.length<40);
        const p=protocol(s.version),left=20-s.rows.filter(r=>r.arm===p.pictures).length;
        const draw=rand();
        check(Number.isFinite(draw) && draw>=0 && draw<1);
        const arm=draw<left/(40-s.rows.length)?p.pictures:p.motion;
        return {...s,rows:[...s.rows,{arm,status:'assigned'}]};
    }
    function close(s,result){
        validate(s);
        check(open(s) && ['done','failed','lost'].includes(result?.status) && !Object.hasOwn(result,'arm'));
        return validate({...s,rows:[...s.rows.slice(0,-1),{...result,arm:s.rows.at(-1).arm}]});
    }
    function withdraw(s,i){
        validate(s);
        check(Number.isInteger(i) && i>=0 && i<s.rows.length);
        return {...s,rows:s.rows.map((r,j)=>i===j?{arm:r.arm,status:'withdrawn'}:r)};
    }
    // Never repeat an interrupted exposure. The saved allocation counts but
    // its answers are unknown. Restore only in an empty worksheet.
    function restore(data,expectedVersion){
        const s=validate(JSON.parse(data));
        if(expectedVersion!==undefined)check(s.version===expectedVersion);
        return open(s)?close(s,{status:'lost'}):s;
    }
    function summary(s){
        validate(s);
        function count(arm){
            const slots=s.rows.filter(r=>r.arm===arm);
            const tally=fn=>slots.filter(fn).length;
            const n=(k,v)=>tally(r=>r[k]===v);
            const answered=v=>v && !['skip','unknown'].includes(v);
            const critical=r=>r.scope==='demoWalk' || r.route==='b2';
            const unanswered=r=>!answered(r.route)||!answered(r.scope);
            const couldBeRight=v=>v==='correct'||!answered(v);
            const correct=r=>r.scope==='correct'&&r.route==='correct';
            const possible=r=>couldBeRight(r.route)&&couldBeRight(r.scope);
            const unmasked=r=>s.version===2&&r.mask!=='hidden';
            return {
                total:slots.length,chosen:n('choice','13'),first:n('choice','01'),other:n('choice','other'),
                none:n('choice','none'),unclear:n('choice','unclear'),choiceMissing:tally(r=>!answered(r.choice)),
                correct:tally(correct),missing:tally(unanswered),
                maxCorrect:tally(r=>unmasked(r)||possible(r)),
                ...(s.version===2?{hidden:n('mask','hidden'),known:n('mask','known'),unsure:n('mask','unsure'),
                    maskedCorrect:tally(r=>correct(r)&&!unmasked(r))}:{}),
                demoWalk:n('scope','demoWalk'),b2:n('route','b2'),critical:tally(critical),
                possible:tally(r=>critical(r)||unanswered(r)||unmasked(r)),
                early:n('exposure','early'),ended:n('exposure','ended'),
                withdrawn:n('status','withdrawn'),lost:n('status','lost'),failed:n('status','failed')
            };
        }
        const p=protocol(s.version),still=count(p.pictures),film=count(p.motion);
        let decision='pending';
        if(s.rows.length===40 && !open(s)){
            decision='inconclusive';
            const uncertain=still.possible>=2 || film.possible>=2;
            if(still.critical>=2 || film.critical>=2) decision='revise';
            // Follow-up measures understanding. A film must clear both internal
            // targets even when uncertain records are resolved in the card's favor.
            else if(s.version===2){
                if(!uncertain && film.maskedCorrect>=16 && film.maskedCorrect>=still.maxCorrect+3)
                    decision='testFilm';
            }else if(!uncertain && film.chosen>still.chosen+still.choiceMissing &&
                film.correct>=still.maxCorrect) decision='testFilm';
        }
        return {still,film,decision};
    }
    const isMotion=s=>s.rows.at(-1)?.arm===protocol(s.version).motion;
    return {languages,blank,validate,open,assign,close,withdraw,restore,summary,isMotion};
});
