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
const assets=/\/Study\/[^/]*$/i.test(location.pathname)?'../Tokyo/':'../Builds/GlanceTest/Tokyo/';
const num=n=>String(n).padStart(2,'0');
let s=model.blank(),ready=false,interrupt=null;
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
    a.download='Tokyo-'+num(s.rows.length)+(model.open(s)?'-assigned':'-closed')+'.json';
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
    const img=new Image(),v=silent();
    const check=good=>{if(!good)throw Error('Media not ready');};
    const image=new Promise((resolve,reject)=>{img.onload=resolve;img.onerror=reject;img.src=assets+'Tokyo.jpg';});
    const film=new Promise((resolve,reject)=>{v.onloadedmetadata=resolve;v.onerror=reject;v.preload='metadata';v.src=assets+'Tokyo.mp4';});
    let timer;
    const expiry=new Promise((_,reject)=>{timer=setTimeout(reject,12000);});
    return Promise.race([Promise.all([image,film]),expiry]).then(()=>{
        check(img.naturalWidth===1280 && img.naturalHeight===720 && v.videoWidth===1280 &&
            v.videoHeight===720 && Math.abs(v.duration-60)<.2);
    }).finally(()=>{clearTimeout(timer);v.removeAttribute('src');v.load();});
}
function summary(){
    const {decision,still,film}=model.summary(s);
    if(decision==='pending')return '<p>Comparison hidden until all 40 slots close. Include missed observations and withdrawals.</p>';
    const verdict={revise:'Revise the preview. At least two viewers in one group made a key error.',
        testFilm:'Test the film further. More viewers chose 13 without lower comprehension, even allowing for omissions.',
        inconclusive:'Inconclusive. Keep both versions for review.'}[decision];
    const rows=[['Assigned','total'],['Chose 13','chosen'],['Chose 01','first'],['Another trip','other'],['No trip','none'],
        ['Unclear choice','unclear'],['Choice missing','choiceMissing'],['Both parts correct','correct'],['Either part missing','missing'],
        ['Walk in demo','demoWalk'],['Stayed on B2','b2'],['Either key error','critical'],['Reached end','ended'],
        ['Finished early','early'],['Media failure','failed'],['Lost','lost'],['Withdrawn','withdrawn']];
    return '<p class="note">'+verdict+'</p><table><thead><tr><th>Outcome</th><th>Still</th><th>Film</th></tr></thead><tbody>'+
        rows.map(([label,k])=>'<tr><th scope="row">'+label+'</th><td>'+still[k]+'</td><td>'+film[k]+'</td></tr>').join('')+
        '</tbody></table><p class="small">Counts per 20 assigned. Key errors can overlap. Skips, lost sessions and withdrawals count as missing. This measures preview comprehension and stated preference only.</p>';
}
function desk(){
    const n=s.rows.length;
    const report=`<section class="box"><h2>${n} / 40 closed</h2><progress aria-label="Closed slots" value="${n}" max="40"></progress>${summary()}</section>`;
    const closed=`<section class="box private"><h2>Fieldwork closed</h2>
    <p>Export the final study and remove older copies.</p>
    <p>Revise the preview if two people in one group make either key error. Test the film further only if more people choose 13 with no drop in correct answers. Missed answers that could overturn either rule leave the result inconclusive.</p></section>`;
    const setup=n===40?'':`<section class="box private">
    <h2>Next viewer · ${num(n+1)} / 40</h2>
    <p>Use fresh viewers in one language. Keep this page private. A draw assigns one preview per person from 20 stills and 20 films.</p>
    <label>Preview language<select id="language" ${n?'disabled':''}>${languages.map((l,i)=>'<option value="'+model.languages[i]+'">'+l+'</option>').join('')}</select></label>
    <button id="check" ${ready?'disabled':''}>${ready?'Both files ready':'Check local media'}</button>
    <p class="small" id="media" role="status">1280 × 720 · 60 seconds · Silent</p>
    <p>Ask privately in the chosen language. “May we keep anonymous answers and your assigned slot locally? You may skip, stop or withdraw answers at any time. If you withdraw, only your slot and group remain.”</p>
    <label class="check"><input type="checkbox" id="consent">Consent confirmed. I explained the deletion date and gave the viewer slot ${num(n+1)} for withdrawal.</label>
    <button class="primary" id="assign" disabled>Save assignment &amp; hand over</button>
    <p class="small">Keep downloads and scores out of sight. Give control only once the welcome screen appears. Take the screen back before opening facilitator controls.</p>
    </section>`;
    show(`<div class="mast">${brand}<span class="kicker">Facilitator only · Glance 0.10.28</span></div>
    <h1>Tokyo Station</h1><div class="layout">${n===40?report:setup}<aside>${n===40?closed:report}
    <section class="box private"><h2>Local files</h2><p class="small">No automatic storage or uploads. Keep one current JSON file. Reloading clears the page. Restoring an open slot marks it lost.</p>
    ${n?`<button id="save">Save JSON</button>
        <details><summary>Withdraw answers</summary><label>Assigned slot<select id="slot">${s.rows.map((r,i)=>'<option value="'+i+'">'+num(i+1)+(r.status==='withdrawn'?' · withdrawn':'')+'</option>').join('')}</select></label>
        <button class="danger" id="erase">Erase &amp; save</button></details>`:
        '<label>Restore latest JSON<input type="file" id="restore" accept=".json,application/json"></label>'}
    </section></aside></div>`);
    if(n<40){
        by('language').value=s.language;
        by('language').onchange=()=>{if(!n)s=model.blank(by('language').value);};
        const enable=()=>{by('assign').disabled=!ready||!by('consent').checked;};
        by('consent').onchange=enable;
        by('check').onclick=async()=>{
            by('check').disabled=true;by('media').textContent='Checking both local files…';
            if(!n)by('restore').disabled=true;
            try{
                await mediaCheck();ready=true;by('check').textContent='Both files ready';
                by('media').textContent='Local media verified. Check that the assigned file was saved before handoff.';
            }catch{
                by('check').disabled=false;by('media').textContent='Check both 720p files at '+assets+' and try again.';
            }
            if(!n)by('restore').disabled=false;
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
            const data=await f.text(),loaded=model.restore(data);
            if(s.rows.length || !confirm('Load '+loaded.rows.length+' slots? Any interrupted slot will be closed as lost.'))return;
            s=loaded;desk();
            if(model.open(JSON.parse(data)))save();
        }catch{by('message').textContent='Unable to read this study. Check the file and version.';}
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
        const film=s.rows.at(-1).arm==='film';
        function route(n,edition,stops,line){
            return '<section class="route"><div class="meta"><strong>'+n+'</strong>'+edition+
                '</div><h2>'+stops+'</h2><div class="rail"></div><p>'+line+'</p></section>';
        }
        const japanese=s.language==='ja';
        show(`<div class="mast">${brand}<button id="done">${c[3]}</button></div><div class="spread">
        <div id="picture"></div><div class="routes">
        ${route('01',l[0],japanese?'日本橋 → 大手町 → 東京':'Nihombashi → Ōtemachi → Tokyo',l[2])}
        ${route('13',l[1],japanese?'大手町 → 東京 → 新橋':'Ōtemachi → Tokyo → Shimbashi',c[0])}</div></div>`,true);
        const media=film?silent():new Image();
        if(film)media.setAttribute('aria-label',c[6]);else media.alt=c[6];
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
        media.onerror=()=>finish('failed');
        timer=setTimeout(()=>finish('failed'),10000);
        interrupt=()=>finish(started?'early':'lost');
        by('done').onclick=interrupt;
        by('picture').append(media);
        if(film){
            media.onended=()=>finish('ended');
            media.onplaying=begin;
            media.src=assets+'Tokyo.mp4';
            media.play().catch(()=>finish('failed'));
        }else{media.onload=begin;media.src=assets+'Tokyo.jpg';}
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
    show(`<div class="mast">${brand}<span class="kicker">Private · Slot ${num(n)}</span></div>
    <section class="box panel">
    <h1>Facilitator</h1>
    <p>Keep this screen private. Ask aloud without giving hints.</p>
    ${failed?'<p class="note">Unable to observe this slot. Close without answers. If a viewer withdrew, erase their responses below.</p>':
    `<p class="kicker">${exposure==='ended'?'Reached end':'Finished early'}</p>
    <p class="ask">“Which trip, if any, would you like to try next?”</p>${stepOne}
    <button class="primary" disabled id="next">Lock choice &amp; continue</button>
    <div id="follow" hidden>
    <p class="ask">“What could you do in the demo? How would you catch the train for Shimbashi?”</p>
    ${select('scope','Demo access',{correct:'Subway available, walk to JO only in full game',demoWalk:'Expects the walk in the demo',wrong:'Other incorrect answer'})}
    ${select('route','Walking route',{correct:'JO on B5, track 1',b2:'Expects to stay on B2',wrong:'Other incorrect answer'})}
    </div>`}
    <div class="row"><button class="primary" id="record" ${failed?'':'hidden disabled'}>${failed?'Close as missing':'Save answers &amp; finish'}</button>
    <button id="withdraw" class="danger">Withdraw &amp; save</button></div></section>`);
    if(!failed){
        by('choice').onchange=()=>{by('next').disabled=!by('choice').value;};
        by('next').onclick=()=>{
            by('choice').disabled=true;by('next').hidden=true;
            by('follow').hidden=false;by('record').hidden=false;by('scope').focus();
        };
        by('scope').onchange=by('route').onchange=()=>{by('record').disabled=!by('scope').value||!by('route').value;};
    }
    by('record').onclick=()=>{
        s=model.close(s,failed?{status:exposure}:{status:'done',exposure,choice:by('choice').value,
            scope:by('scope').value,route:by('route').value});
        save();desk();
    };
    by('withdraw').onclick=()=>{
        if(!confirm('Erase this session and retain only the assigned slot?'))return;
        s=model.withdraw(s,n-1);save();desk();
    };
}
desk();
})();
