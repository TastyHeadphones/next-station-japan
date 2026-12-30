// In-game labels in Words.Codes order. Keep the answer key off the preview.
(function(){
'use strict';
const model=window.TokyoStudy;
const by=id=>document.getElementById(id), main=document.querySelector('main');
const languages=['English','简体中文','Русский','Español','Português (BR)','Deutsch','Français','日本語','Polski','한국어'];
const labels=[
  [
    "Demo & full game",
    "Full game only",
    "Climb from B3 and look for the red rings."
  ],
  [
    "试玩版和完整版",
    "仅完整版",
    "从地下3层上楼，寻找红色圆环。"
  ],
  [
    "Демо и полная игра",
    "Только полная игра",
    "Поднимитесь с B3 и ищите красные кольца."
  ],
  [
    "Demo y juego completo",
    "Solo juego completo",
    "Sube desde B3 y busca los aros rojos."
  ],
  [
    "Demo e jogo completo",
    "Só no jogo completo",
    "Suba do B3 e procure os anéis vermelhos."
  ],
  [
    "Demo und Vollversion",
    "Nur Vollversion",
    "Steig von B3 hinauf und folge den roten Ringen."
  ],
  [
    "Démo et jeu complet",
    "Jeu complet uniquement",
    "Montez depuis le B3 et cherchez les anneaux rouges."
  ],
  [
    "デモ版・完全版",
    "完全版のみ",
    "地下3階から上がり、赤い丸印を探す。"
  ],
  [
    "Demo i pełna gra",
    "Tylko pełna gra",
    "Wejdź wyżej z B3 i szukaj czerwonych okręgów."
  ],
  [
    "체험판과 본편",
    "본편 전용",
    "지하 3층에서 올라가 빨간 고리를 찾으세요."
  ]
];
const copy=[
 ['Look for the shop windows on the way to your next train.','View for up to one minute. You can finish or stop at any time.','Begin','Done','Please return the screen to the facilitator.','Facilitator','Tokyo Station'],
 ['换乘途中，留意路旁的商店橱窗。','最多观看一分钟。可随时结束或退出。','开始','结束','请将屏幕交还给主持人。','主持人','东京站'],
 ['По пути к следующему поезду обратите внимание на витрины.','Просмотр займёт до минуты. Можно закончить в любой момент.','Начать','Готово','Верните устройство ведущему.','Ведущий','Станция Токио'],
 ['Fíjate en los escaparates de camino al siguiente tren.','Tienes hasta un minuto. Puedes terminar cuando quieras.','Empezar','Terminar','Devuelve la pantalla a quien dirige la sesión.','Moderador','Estación de Tokio'],
 ['Observe as vitrines a caminho do próximo trem.','Você tem até um minuto. Pode encerrar a qualquer momento.','Começar','Concluir','Devolva a tela a quem conduz a sessão.','Moderador','Estação de Tóquio'],
 ['Achte auf dem Weg zum nächsten Zug auf die Schaufenster.','Du hast bis zu eine Minute Zeit. Du kannst jederzeit aufhören.','Ansehen','Fertig','Gib den Bildschirm bitte an die Testleitung zurück.','Testleitung','Bahnhof Tokyo'],
 ['Repérez les vitrines en allant prendre votre prochain train.','Vous avez une minute au maximum. Vous pouvez arrêter à tout moment.','Commencer','Terminer','Rendez l’appareil à la personne qui anime la séance.','Équipe du test','Gare de Tokyo'],
 ['次の電車に向かう途中、店のショーウィンドウにご注目ください。','ご覧いただける時間は最長1分です。いつでも終了できます。','見る','終了','画面を係の人にお戻しください。','係の人用','東京駅'],
 ['W drodze do kolejnego pociągu zwróć uwagę na witryny sklepów.','Masz najwyżej minutę. Możesz zakończyć w dowolnej chwili.','Zacznij','Zakończ','Oddaj urządzenie osobie prowadzącej.','Prowadzący','Stacja Tokio'],
 ['다음 열차를 타러 가는 길에 상점 진열창을 살펴보세요.','최대 1분 동안 볼 수 있습니다. 언제든지 끝낼 수 있습니다.','시작','완료','진행자에게 기기를 돌려주세요.','진행자용','도쿄역']
];
// Same journeyThrough line as the game, in both Balance conditions.
const through=[
  "You can ride through Tokyo Station in the demo. Changing there on foot takes the full game.",
  "试玩版可乘车经过东京站。在东京站步行换乘需要完整版。",
  "В демо можно проехать через станцию Tokyo. Пеший переход там доступен в полной игре.",
  "En la demo puedes pasar por la estación de Tokio. Cambiar allí a pie requiere el juego completo.",
  "Na demo dá para passar pela estação de Tóquio. A troca a pé nessa estação exige o jogo completo.",
  "Die Demo führt durch den Bahnhof Tokyo. Zu Fuß umsteigen kannst du dort nur in der Vollversion.",
  "La démo passe par la gare de Tokyo. Pour y changer de train à pied, il faut le jeu complet.",
  "デモ版でも東京駅を通る電車に乗れます。東京駅で歩いて乗り換えられるのは完全版のみです。",
  "W demie przejedziesz przez stację Tokyo. Piesza przesiadka na niej wymaga pełnej gry.",
  "체험판에서도 도쿄역을 지나는 열차를 탈 수 있습니다. 도쿄역 도보 환승은 본편에서만 가능합니다."
];
const packaged=/\/Study\/[^/]*$/i.test(location.pathname);
const num=n=>String(n).padStart(2,'0');
let s=model.blank('en',2),ready=false,interrupt=null;
const balance=()=>s.version===2;
const assets=()=>packaged?'../Tokyo/':'../Builds/'+(balance()?'BalanceTest':'GlanceTest')+'/Tokyo/';
const images=()=>balance()?['Tokyo.jpg','TokyoB5.jpg']:['Tokyo.jpg'];
const title=()=>balance()?'Balance 0.10.29':'Glance 0.10.28';
const brand='<span class="brand">Next Station Japan</span>';
function show(html,publicView=false){
    document.body.className=publicView?'view':'';
    document.documentElement.lang=publicView?s.language:'en';
    by('message').textContent='';
    main.innerHTML=html;
    main.focus({preventScroll:true});
    window.scrollTo(0,0);
}
function save(){
    const url=URL.createObjectURL(new Blob([JSON.stringify(s)],{type:'application/json'}));
    const a=document.createElement('a');
    a.download=s.study+'-'+num(s.rows.length)+(model.open(s)?'-assigned':'-closed')+'.json';
    a.href=url;a.click();setTimeout(()=>URL.revokeObjectURL(url),2000);
}
function silent(){
    const v=document.createElement('video');
    v.playsInline=true;v.defaultMuted=true;v.muted=true;v.volume=0;v.autoplay=false;
    v.disablePictureInPicture=true;v.disableRemotePlayback=true;
    v.onvolumechange=()=>{if(!v.muted)v.muted=true;if(v.volume)v.volume=0;};
    v.oncontextmenu=e=>e.preventDefault();
    return v;
}
function mediaCheck(){
    const v=silent();
    const stills=images().map(name=>new Promise((resolve,reject)=>{
        const img=new Image();
        img.onload=()=>img.naturalWidth===1280 && img.naturalHeight===720?resolve():reject();
        img.onerror=reject;
        img.src=assets()+name;
    }));
    const film=new Promise((resolve,reject)=>{
        v.onloadedmetadata=()=>v.videoWidth===1280 && v.videoHeight===720 &&
            Math.abs(v.duration-60)<.2?resolve():reject();
        v.onerror=reject;v.preload='metadata';v.src=assets()+'Tokyo.mp4';
    });
    let timer;
    const expiry=new Promise((_,reject)=>{timer=setTimeout(reject,12000);});
    return Promise.race([Promise.all([...stills,film]),expiry]).finally(()=>{
        clearTimeout(timer);v.removeAttribute('src');v.load();
    });
}
function summary(){
    const {decision,still,film}=model.summary(s);
    if(decision==='pending')return '<p>Comparison hidden until all 40 slots close. Include missed observations and withdrawals.</p>';
    const verdict={revise:'Revise the preview. At least two viewers in one group made a key error.',
        testFilm:balance()?'Test the film further. It clears both proposed comprehension targets even under the adverse scoring check.':'Test the film further. More viewers chose 13 without lower comprehension, even allowing for omissions.',
        inconclusive:'Inconclusive. Keep both versions for review.'}[decision];
    const rows=[['Assigned','total'],['Chose 13','chosen'],['Chose 01','first'],['Another trip','other'],['No trip','none'],
        ['Unclear choice','unclear'],['Choice missing','choiceMissing'],['Both parts correct','correct'],['Either part missing','missing'],
        ['Walk in demo','demoWalk'],['Stayed on B2','b2'],['Either key error','critical'],['Reached end','ended'],
        ['Finished early','early'],['Media failure','failed'],['Lost','lost'],['Withdrawn','withdrawn']];
    if(balance())rows.push(['Scorer unaware','hidden'],['Scorer knew','known'],['Scorer unsure','unsure'],
        ['Correct with masking','maskedCorrect'],['Upper bound on correct','maxCorrect'],['Possible key errors','possible']);
    return '<p class="note">'+verdict+'</p><table><thead><tr><th>Outcome</th><th>'+(balance()?'Card':'Still')+'</th><th>Film</th></tr></thead><tbody>'+
        rows.map(([label,k])=>'<tr><th scope="row">'+label+'</th><td>'+still[k]+'</td><td>'+film[k]+'</td></tr>').join('')+
        '</tbody></table><p class="small">Counts per 20 assigned. Key errors can overlap. Skips, lost sessions and withdrawals count as missing. This measures preview comprehension and stated preference only.</p>';
}
function desk(){
    const n=s.rows.length;
    const report=`<section class="box"><h2>${n} / 40 closed</h2><progress aria-label="Closed slots" value="${n}" max="40"></progress>${summary()}</section>`;
    const rule=balance()?`<p><b>Exploratory rule.</b> Consider another film test only with at least 16 correct, masked film explanations and at least three more than the card’s upper bound. Trip choice is separate.</p>
    <p>Count unknown or compromised scoring against the film when it could change the decision. The upper bound allows every unmasked or possibly correct missing explanation to be right. Possible errors include unmasked and incomplete explanations.</p>`:
        '<p>Test the film further only if more people choose 13 with no drop in correct answers.</p>';
    const closed=`<section class="box private"><h2>Fieldwork closed</h2>
    <p>Export the final study and remove older copies.</p>
    <p>Revise the preview if two people in one group make either key error. If uncertainty could trigger revision, hold the decision.</p>${rule}
    <p class="small">These small groups cannot establish a format advantage or sales.</p></section>`;
    const readyLabel=balance()?'Three files ready':'Both files ready';
    const setup=n===40?'':`<section class="box private">
    <h2>Next viewer · ${num(n+1)} / 40</h2>
    ${packaged?'':`<label>Study<select id="protocol" ${n?'disabled':''}>
    <option value="2">Balance · Two images or film</option>
    <option value="1">Glance · One image or film</option></select></label>`}
    <p>Use 40 fresh viewers in one language. A draw assigns 20 to ${balance()?'the two-image card':'the single image'} and 20 to the film. Keep this desk private.</p>
    ${balance()?'<p class="note">Keep a separate scorer away from the preview, files and first choice. Hand over only after locking that choice.</p>':''}
    <label>Preview language<select id="language" ${n?'disabled':''}>${languages.map((l,i)=>'<option value="'+model.languages[i]+'">'+l+'</option>').join('')}</select></label>
    <button id="check" ${ready?'disabled':''}>${ready?readyLabel:'Check local media'}</button>
    <p class="small" id="media" role="status">1280 × 720 · 60 seconds · Silent</p>
    <p>Ask privately in the chosen language. “May we keep anonymous answers and your assigned slot locally? You may skip, stop or withdraw answers at any time. If you withdraw, only your slot and group remain.”</p>
    <label class="check"><input type="checkbox" id="consent">Consent confirmed. I explained the deletion date and gave the viewer slot ${num(n+1)} for withdrawal.</label>
    <button class="primary" id="assign" disabled>Save assignment &amp; hand over</button>
    <p class="small">Keep downloads and scores out of sight. Give control only once the welcome screen appears. Take the screen back before opening facilitator controls.</p>
    </section>`;
    show(`<div class="mast">${brand}<span class="kicker">Coordinator · ${title()}</span></div>
    <h1>Tokyo Station</h1><div class="layout">${n===40?report:setup}<aside>${n===40?closed:report}
    <section class="box private"><h2>Local files</h2><p class="small">No automatic storage or uploads. Keep one current JSON per study. Match the protocol before restore. Reloading clears the page. Restoring an open slot marks it lost.</p>
    ${n?`<button id="save">Save JSON</button>
        <details><summary>Withdraw answers</summary><label>Assigned slot<select id="slot">${s.rows.map((r,i)=>'<option value="'+i+'">'+num(i+1)+(r.status==='withdrawn'?' · withdrawn':'')+'</option>').join('')}</select></label>
        <button class="danger" id="erase">Erase &amp; save</button></details>`:
        '<label>Restore latest JSON<input type="file" id="restore" accept=".json,application/json"></label>'}
    </section></aside></div>`);
    if(n<40){
        if(!packaged){
            by('protocol').value=String(s.version);
            by('protocol').onchange=()=>{
                if(n)return;
                s=model.blank(s.language,Number(by('protocol').value));
                ready=false;desk();
            };
        }
        by('language').value=s.language;
        by('language').onchange=()=>{
            if(!n)s=model.blank(by('language').value,s.version);
            by('consent').checked=false;enable();
        };
        const enable=()=>{by('assign').disabled=!ready||!by('consent').checked;};
        by('consent').onchange=enable;
        by('check').onclick=async()=>{
            by('check').disabled=true;by('media').textContent='Checking local media…';
            if(!n)by('restore').disabled=true;
            if(!packaged)by('protocol').disabled=true;
            try{
                await mediaCheck();ready=true;by('check').textContent=readyLabel;
                by('media').textContent='Local media verified. Check that the assigned file was saved before handoff.';
            }catch{
                by('check').disabled=false;by('media').textContent='Check '+images().join(', ')+' and Tokyo.mp4 in '+assets()+' and try again.';
            }
            if(!n)by('restore').disabled=false;
            if(!packaged&&!n)by('protocol').disabled=false;
            enable();
        };
        by('assign').onclick=()=>{if(!ready||!by('consent').checked)return;s=model.assign(s);save();handoff();};
    }
    if(n){
        by('save').onclick=save;
        by('erase').onclick=()=>{
            const i=Number(by('slot').value);
            if(confirm('Permanently erase answers for slot '+num(i+1)+'? Delete previous backup files too.')){
                s=model.withdraw(s,i);save();desk();
            }
        };
    }else by('restore').onchange=async e=>{
        const f=e.target.files[0];if(!f)return;
        try{
            if(f.size>16000)throw Error();
            const original=s,data=await f.text();
            if(s!==original)return;
            const loaded=model.restore(data,s.version);
            if(s.rows.length || !confirm('Load '+loaded.rows.length+' slots? Any interrupted slot will be closed as lost.'))return;
            s=loaded;desk();
            if(model.open(JSON.parse(data)))save();
        }catch{by('message').textContent='Invalid file for this study. Select the matching study in an empty tab.';}
        finally{e.target.value='';}
    };
}
function handoff(){
    const i=model.languages.indexOf(s.language),c=copy[i],l=labels[i];
    function back(exposure){
        interrupt=null;
        show(`<div class="handoff">${brand}<p>${c[4]}</p><button id="staff" class="staff">${c[5]}</button></div>`,true);
        by('staff').onclick=()=>score(exposure);
    }
    show(`<div class="handoff">${brand}<p>${c[1]}</p>
        <button id="begin">${c[2]}</button> <button id="decline" class="staff">${c[3]}</button></div>`,true);
    by('decline').onclick=()=>back('lost');
    by('begin').onclick=()=>{
        const film=model.isMotion(s);
        function route(n,edition,stops,line){
            return '<section class="route"><div class="meta"><strong>'+n+'</strong>'+edition+
                '</div><h2>'+stops+'</h2><div class="rail"></div><p>'+line+'</p></section>';
        }
        const japanese=s.language==='ja';
        const caption=balance()?`<div id="edition"><strong>13 · ${c[6]}<span>M (B2) → JO (B5)</span></strong><p>${through[i]}</p></div>`:'';
        show(`<div class="mast">${brand}<button id="done">${c[3]}</button></div><div class="${balance()?'comparison':'spread'}">
        ${caption}<div id="picture"></div><div class="routes">
        ${route('01',l[0],japanese?'日本橋 → 大手町 → 東京':'Nihombashi → Ōtemachi → Tokyo',l[2])}
        ${route('13',l[1],japanese?'大手町 → 東京 → 新橋':'Ōtemachi → Tokyo → Shimbashi',c[0])}</div></div>`,true);
        const media=film?silent():null;
        let started=false,finished=false,timer;
        function finish(exposure){
            if(finished)return;
            finished=true;clearTimeout(timer);
            if(film){media.pause();media.removeAttribute('src');media.load();}
            back(exposure);
        }
        function begin(){
            if(finished||started)return;
            started=true;clearTimeout(timer);timer=setTimeout(()=>finish(film && media.currentTime<59.5?'failed':'ended'),60000);
        }
        timer=setTimeout(()=>finish('failed'),10000);
        interrupt=()=>finish(started?'early':'lost');
        by('done').onclick=interrupt;
        if(film){
            by('picture').append(media);
            media.setAttribute('aria-label',c[6]);
            media.onerror=()=>finish('failed');
            media.onended=()=>finish('ended');
            media.onplaying=begin;
            media.src=assets()+'Tokyo.mp4';
            media.play().catch(()=>finish('failed'));
        }else{
            const stills=images();
            let remaining=stills.length;
            if(balance())by('picture').className='diptych';
            for(const [index,name] of stills.entries()){
                const image=new Image();
                image.alt=c[6]+(balance()?' · '+(index+1)+' / 2':'');
                image.onerror=()=>finish('failed');
                image.onload=()=>{if(--remaining===0)begin();};
                by('picture').append(image);
                image.src=assets()+name;
            }
        }
    };
}
document.addEventListener('visibilitychange',()=>{if(document.hidden)interrupt?.();});
document.addEventListener('keydown',e=>{if(e.key==='Escape'){if(interrupt)interrupt();else by('decline')?.click();}});
function score(exposure){
    const n=s.rows.length;
    const failed=exposure==='failed'||exposure==='lost';
    if(exposure==='failed')ready=false;
    function select(id,title,options){
        return '<label>'+title+'<select id="'+id+'"><option value="">Select one</option>'+
            Object.entries({...options,unclear:'Unclear / unsure',skip:'Declined to answer',unknown:'Not observed'})
            .map(([k,text])=>'<option value="'+k+'">'+text+'</option>').join('')+'</select></label>';
    }
    const stepOne=select('choice','First choice',{'01':'01 · to Tokyo','13':'13 · via Tokyo','other':'Another trip','none':'No trip'});
    const mask=balance()?`<label>While scoring, did you know the preview format or the first choice?
    <select id="mask"><option value="">Select one</option>
    <option value="hidden">No, both remained hidden</option>
    <option value="known">Yes, I knew one or both</option>
    <option value="unsure">Unsure</option></select></label>`:'';
    const questions=`<p class="ask">“What could you do in the demo? How would you catch the train for Shimbashi?”</p>
    ${select('scope','Demo access',{correct:'Subway available, walk to JO only in full game',demoWalk:'Expects the walk in the demo',wrong:'Other incorrect answer'})}
    ${select('route','Walking route',{correct:balance()?'Leave M and go down on foot to board JO':'JO on B5, track 1',b2:'Expects to stay on B2',wrong:'Other incorrect answer'})}
    ${balance()?'<p class="small">Accept equivalent descriptions of the subway and lower train. Repeating the route label alone is insufficient. No track number required.</p>':''}
    ${mask}`;
    let first;
    show(`<div class="mast">${brand}<span class="kicker">${balance()?'Private':'Private · Slot '+num(n)}</span></div>
    <section class="box panel">
    <div id="first"><h1>${balance()?'Coordinator':'Facilitator'}</h1>
    <p>Keep this screen private. Ask aloud without giving hints.</p>
    ${failed?'<p class="note">No usable observation. Close without answers. If a viewer withdrew, erase their responses below.</p>':
    `${balance()?'':'<p class="kicker">'+(exposure==='ended'?'Reached end':'Finished early')+'</p>'}
    <p class="ask">“Which trip, if any, would you like to try next?”</p>${stepOne}
    <button class="primary" disabled id="next">Lock choice &amp; continue</button>`}</div>
    <div id="follow" hidden></div>
    <div class="row"><button class="primary" id="record" ${failed?'':'hidden disabled'}>${failed?'Close as missing':'Save answers &amp; finish'}</button>
    <button id="withdraw" class="danger">Withdraw &amp; save</button></div></section>`);
    function explain(){
        const follow=by('follow');
        follow.innerHTML=(balance()?
            '<h1>Scorer</h1><p>Keep this screen private. Ask aloud. Avoid asking how the preview was presented or which trip they chose.</p>':'')+questions;
        follow.hidden=false;
        by('record').hidden=false;
        function canRecord(){
            by('record').disabled=!by('scope').value||!by('route').value||(balance()&&!by('mask').value);
        }
        by('scope').onchange=by('route').onchange=canRecord;
        if(balance())by('mask').onchange=canRecord;
        if(balance())main.focus();
        else by('scope').focus();
        window.scrollTo(0,0);
    }
    if(!failed){
        by('choice').onchange=()=>{by('next').disabled=!by('choice').value;};
        by('next').onclick=()=>{
            first=by('choice').value;
            if(balance()){
                by('first').innerHTML='<h1>Hand over to the scorer</h1><p>Keep the first answer and the presentation private. Ask the viewer to describe only the trip.</p><button class="primary" id="score">Scorer only</button>';
                by('score').onclick=()=>{by('first').remove();explain();};
                main.focus();
                window.scrollTo(0,0);
            }else{
                by('choice').disabled=true;by('next').hidden=true;explain();
            }
        };
    }
    function returnDesk(){
        save();
        if(!balance())return desk();
        show(`<div class="handoff">${brand}<p>Scoring closed. Return the screen to the coordinator.</p>
            <button id="desk">Coordinator only</button></div>`);
        by('desk').onclick=desk;
    }
    by('record').onclick=()=>{
        s=model.close(s,failed?{status:exposure}:{status:'done',exposure,choice:first,
            scope:by('scope').value,route:by('route').value,...(balance()?{mask:by('mask').value}:{})});
        returnDesk();
    };
    by('withdraw').onclick=()=>{
        if(!confirm('Erase this session and retain only the assigned slot?'))return;
        s=model.withdraw(s,n-1);returnDesk();
    };
}
desk();
})();
