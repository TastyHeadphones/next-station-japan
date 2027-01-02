'use strict';
// No saved score. The same rules replay each observation on entry and restore.
const SteamReadiness = (() => {
    const stages=['Invite a private group','Widen testing','Consider paid release'];
    const checks=[
        [0,'account','Publisher access','owner','Confirm agreements, verification, assigned app, branch access, depots and entitled testers. Confirm the intended product in the dashboard.'],
        [0,'rights','Rights & disclosures','owner','Clear title, assets, fonts, historical references, territories and notices. Review the content survey and AI disclosures against the actual build.'],
        [0,'care','Tester safeguards','owner','Approve consent, privacy notice, optional communications, reporting route, named support coverage, escalation, response times and evidence deletion plan.'],
        [0,'package','Private distribution','owner','Match signed packages to the source and build. Verify launch options, package grants, update and rollback plan. Exclude sample IDs, local QA flags and the network lab.'],
        [0,'install','Clean Steam install','install','Launch from a clean library on each target. Exercise controller and display changes, update and rollback. Verify Windows identity and any advertised Mac notarization.'],
        [0,'solo','Offline launch & recovery','install','Launch the installed base game without Steam or internet. Finish a solo journey with Cloud disabled and lobbies unavailable. Restart and check local progress on every target.'],
        [1,'invites','Invites & visibility','three','Test cold and in-game invites, private visibility, incompatible builds and the overlay. A hosts B. C hosts a second private ride and invites B. Check both groups after each choice.'],
        [1,'relay','Relay & interruption','pair','Verify the actual relay path and swap host roles. Interrupt connectivity and sleep one machine. Check timeouts, reconnect and return to solo.'],
        [1,'train','Shared journey','three','Join a moving service, contest one seat, compare doors and meet across lines. Try both loop directions and different entrances at Ōtemachi.'],
        [1,'ticket','Ticket & identity','pair','Preview, decline, then opt in at the origin. Miss a train, recover and finish separately. Verify appearances at the gates and separate stamps after restart.'],
        [1,'chat','Moderation & consent','three','Pair two guests as travel companions. Keep the host as a witness. Try mute, block and chat off separately. Change the roster during a pending action, including a return by the same account.'],
        [1,'voice','Voice privacy','three','Use separate authorized audio hardware. Verify default off, opt-in, permission denial, focus loss, mute and bilateral blocks. Test both directions between Ōtemachi B2 and the B3 platform and stopped train. Expect silence across a 3 m height gap. On the same open transfer stairs at Tokyo or Shinjuku, speech can continue below 12 m. Exclude recordings.'],
        [1,'handoff','Planned handoff','three','Transfer through Manage. Verify the old host stays, exactly one owner is ready, invitations stay private, seats persist and mutes and exclusions survive.'],
        [1,'loss','Unexpected host loss','four','Run two separate tests in motion. Lose the successor during reconnect, then test a dead host still listed as ready. Have a developer verify both Steam owner and roster sequences. Mark Blocked if either cannot be observed.'],
        [1,'load','Capacity & refusal','room','Test both worlds at 4, 8 and 16 passengers. Refuse the 17th guest and have that same guest retry. Test expiry separately. Review sustained frame times, memory, bandwidth and disconnects.'],
        [1,'cloud','Cloud round trip','cloud','Confirm quota for both files. Use one account on two clean machines in sequence. Verify offline gains, stamp union, maximum journey count and disabled Cloud recovery.'],
        [1,'conflict','Cloud failures','cloud','With expendable saves, test client conflicts, incompatible records, forced exit, quota failure and recovery. Confirm the other machine receives both files.'],
        [1,'isolation','Account isolation','switch','Switch accounts on one device and restart. Verify blocks, progress and journals stay separate from each other and offline guest progress.'],
        [1,'defects','Critical incidents','owner','Review every unresolved crash, privacy issue, lost save, blocked route and serious synchronization defect. Pass only after fixes and regression evidence. Use the review date, on or after the latest resolved retest.'],
        [2,'demo','Demo boundary','install','Check the associated demo against its own recorded build on each target. Verify separate local saves and no multiplayer or Cloud. Confirm accurate paid differences and no guest promise.'],
        [2,'demoCopy','Demo stamp copy','copy','Use the installed demo and full game on each target. Earn overlapping and distinct Tokyo and Shiosai stamps. In the full game, open Travel journal → Copy demo stamps. Verify the recipient and additions before confirming.'],
        [2,'joins','Eligible joins','joinCount','Use one complete authorized cohort across networks. Include failed joins and crashes. Exclude deliberate refusal tests under a rule agreed in advance. Minimum 98% of at least 100 attempts.'],
        [2,'returns','Group return','returnCount','Count distinct eligible testers with a full seven-day window, including non-returners. Require at least 30% returning to group play among 100 or more testers.'],
        [2,'value','Paid value & demand','owner','Review the independent demo study, price uncertainty, repeated scenery and reasons to upgrade. Separate stated interest from observed purchases. Validate all advertised languages.'],
        [2,'budget','Commercial sign-off','owner','Use actual terms, full-precision contributions, refunds, labor, support, runway and conservative demand. Require a funded plan without subscriptions or speculative DLC.'],
        [2,'store','Store & operations','owner','Verify tested claims, regional prices, review status, release timing, live support and rollback coverage. Require account-holder review before any release.']
    ].map(([stage,id,title,kind,detail])=>({stage,id,title,kind,detail}));
    const version='nsj.steam-readiness/1', maxBytes=500000;
    const empty=()=>({version,candidate:null,entries:[]});
    const copyTargets=c=>c.targets==='both'?['W','M']:['W'];
    function criteria(id,c){
        if(id==='demoCopy'&&c.type==='game'){
            const proof={};
            for(const target of copyTargets(c)){
                const os=target==='W'?'Windows':'Apple silicon';
                proof[target+'Cancel']=os+' · Cancel left the demo and full journals unchanged.';
                proof[target+'Copy']=os+' · Only missing marks were added and survived restart. Originals and journey counts stayed intact.';
                proof[target+'Switch']=os+' · After sync and restart under the same OS login, the second Steam account received no stamps automatically or after declining.';
            }
            return proof;
        }
        if(id==='solo')return c.type==='playtest'?{
            denied:'Unavailable Steam, forced offline mode and a base-game-only account each prevented Playtest gameplay.',
            admitted:'Steam initialized with the correct App ID and subscribed Playtest access. The authorized tester could play.',
            recovery:'After admission, the tester lost connectivity, recovered in solo play and completed a journey.'
        }:{
            offline:'The base game started with Steam closed and no internet.',
            recovery:'A solo trip completed and local progress survived restart without Cloud or lobbies.'
        };
        if(id==='invites')return {
            cross:'Tokyo → Shiosai and Shiosai → Tokyo invitations led to the intended world only after acceptance.',
            ticket:'Declining, expiry and failed admission each left an existing solo transfer ticket intact.',
            stay:'B stayed with A after cancelling during Connecting, even after a late reply. B also stayed when the destination was full or space could not be confirmed.',
            switch:'With space confirmed, B switched to C and could move. A no longer saw B in the group.',
            sender:'Blocking a known inviter closed the offer. Unblocking did not revive it. A fresh invitation still worked.'
        };
        if(id==='relay')return {
            route:'Both endpoints confirmed relay with POP on a live Steam connection in both hosting directions.',
            recovery:'Riders reconnected and could move after a short interruption. We also checked recovery from sleep. Pairing again required fresh consent.',
            fallback:'A prolonged outage returned the rider to solo travel with the active ticket intact. No stale join followed.'
        };
        if(id==='train')return {
            moving:'A guest joined a moving service. All three riders agreed on the next stop and door side in both loop directions.',
            boarding:'A rider and platform observer saw the same doors open and close. Boarding and leaving worked only through open doors.',
            seat:'Two guests tried the same seat. All three saw one occupant. The seat became available after the occupant stood.',
            transfer:'We entered Ōtemachi from different lines and met on foot. Riders on different floors stayed out of view until their paths met.',
            terminal:'At a terminus, a waiting guest and a late joiner saw the arriving rider on the correct side before and after reversal.'
        };
        if(id==='chat')return {
            consent:'Chat off and one-way mute worked. Blocking stopped contact both ways, including after reconnect. Unblocking left the witness unaffected.',
            roster:'A pending action did not affect a replacement or a returning guest in the same row. New guests inherited no filters.',
            removal:'A removed guest could not regain access by retrying or through a host change.',
            sharing:'Mute, block and chat off each ended guidance on both screens. Undoing each required a fresh invitation and acceptance to pair again.',
            location:'Blocking cleared the old location, ticket offer and meeting shortcut. Live updates stopped both ways. Unblocking required a fresh position.'
        };
        if(id==='voice')return {
            permission:'Default off, one-sided opt-in and permission denial kept voice silent. After focus loss a held key could not resume capture.',
            filters:'Mute stopped incoming speech. Block stopped both directions. Reconnect and host changes required fresh opt-in.',
            levels:'No speech crossed from B2 to the B3 platform or stationary train, or back. Riders on a shared open staircase could talk within range.',
            range:'Speech stopped at 12 m. Returning within range allowed new speech without replaying queued audio.'
        };
        if(id==='handoff')return {
            authority:'Only the elected host could manage the ride. The former host stayed as a guest. A first-time guest awaiting admission could not take over.',
            privacy:'The group stayed private. New connections had fresh Steam relay evidence. Mutes and exclusions survived.',
            consent:'Seats persisted. Nearby voice and companion guidance required fresh consent.'
        };
        if(id==='loss')return {
            election:'On the first reconnect, Steam still named the missing host as owner. The observer remained a member while that host was absent from the roster.',
            retry:'The observer reached 2 / 2 and rejoined the eligible successor or hosted after election. The ticket and movement continued.',
            staleOwner:'In a separate run the first retry failed. At the second retry the dead owner was still listed as a ready member. A replacement took over before another dial to the old host.',
            reunion:'After that election the rider kept the same seat, ticket and camera. Two survivors saw fresh movement in both directions. Only the new host could manage riders.',
            exclusion:'A blocked or excluded host was never accepted. Loss of the observer’s own membership stopped recovery.',
            fallback:'With no eligible host, recovery ended in solo travel without a third retry.'
        };
        if(id==='load')return {
            tokyo:'In Tokyo, the refused 17th guest retried within 90 seconds and joined the same group after a vacancy.',
            shiosai:'In Shiosai, that same guest repeated the refusal and successful retry without restarting.',
            expires:'In each world, a separate retry expired after 90 seconds without a join or stale action.',
            ticket:'A cross-world full-room refusal and timeout preserved the solo ticket and its current step.'
        };
        return {};
    }
    function describe(check,c){
        return check.id==='solo'&&c?.type==='playtest'?{...check,title:'Playtest admission & recovery',
            detail:'Require Steam initialization, matching App ID and subscribed Playtest access at launch. Verify denied launches, then disconnect an admitted tester and complete a solo trip on each target.'}:check;
    }
    const demoCheck=id=>id==='demo'||id==='demoCopy';
    const demoIds=r=>Object.hasOwn(r,'demoApp')||Object.hasOwn(r,'demoBuild');
    const scope=(c,r)=>[c.type,c.app,c.build,c.targets,...(demoIds(r)?['demo',r.demoApp,r.demoBuild]:[])].join('/');
    // Preserve previous proof layouts in history. A partial current
    // result must match an actual older layout to be readable even as history.
    const previous={invites:['cross','ticket'],chat:['consent','roster','removal'],
        loss:['election','retry','exclusion','fallback']};
    function earlier(r,c){
        if(r.state!=='pass')return false;
        if(demoCheck(r.id)&&!demoIds(r))return true;
        if(!Object.hasOwn(r,'proof'))return Object.keys(criteria(r.id,c)).length>0;
        const fields=previous[r.id];
        return !!(fields&&r.proof&&Object.keys(r.proof).length===fields.length&&fields.every(k=>Object.hasOwn(r.proof,k)));
    }
    const requireThat=(condition,message)=>{if(!condition)throw Error(message);};
    function keys(obj,names){
        requireThat(obj && typeof obj==='object' && !Array.isArray(obj) &&
            Object.keys(obj).sort().join('|')===names.slice().sort().join('|') &&
            names.every(k=>Object.hasOwn(obj,k)),'Unexpected fields or missing information.');
    }
    const number=n=>Number.isSafeInteger(n)&&n>0&&n<=4294967295;
    // Mirror the synthetic app and depot IDs excluded by check_steam_set.py.
    // Build numbers are a separate namespace.
    const samples=new Set([480,4294967001,4294967002,4294967012,4294967003,4294967004,
        4294967014,4294967005,4294967006,4294967016]);
    const assignedApp=n=>number(n)&&!samples.has(n);
    function start(c){
        keys(c,['app','build','type','targets']);
        requireThat(assignedApp(c.app)&&number(c.build),'Use the assigned numeric App ID and Steam build ID. Sample and rehearsal IDs are excluded.');
        requireThat(['game','playtest'].includes(c.type)&&['windows','both'].includes(c.targets),'Choose the product and target platforms.');
        return {...empty(),candidate:{...c}};
    }
    const need={pair:2,three:3,four:4,room:17};
    const isCount=k=>['joinCount','returnCount'].includes(k);
    const usesSeats=k=>k!=='owner'&&!isCount(k);
    function instructions(k,c){
        const both=c.targets==='both';
        const systems=both?' Cover both Windows and Apple silicon.':' Use Windows devices.';
        if(need[k])return 'List '+need[k]+' separate accounts on '+need[k]+' separate machines across at least two networks.'+systems+
            (k==='room'?' Put the refused guest last. Keep this guest on the same machine and account for both worlds.':'');
        if(k==='install')return (both?'List two machines.':'List one machine.')+systems;
        if(k==='cloud')return 'List the same account on two different machines, used in sequence.'+systems;
        if(k==='switch')return 'List two different accounts used on one machine in sequence.';
        if(k==='copy')return 'List two different Steam accounts used in sequence under one OS login on '+
            (both?'each machine, one Windows and one Apple silicon. Enter four slots.':'one Windows machine. Enter two slots.');
        return '';
    }
    function seats(k,c,text,registry,pass){
        requireThat(typeof text==='string'&&text.length<=240,'Invalid device list.');
        if(!usesSeats(k)){requireThat(text==='','This review takes no device list.');return;}
        const tokens=text===''?[]:text.split(' ');
        requireThat(tokens.length<=17,'Record up to 17 seats.');
        const devices=new Set(), accounts=new Set(), networks=new Set(), platforms=new Set(), copyAccounts=new Map();
        for(const token of tokens){
            const match=/^([WM])([1-9]|[12][0-9]|3[0-2])\/A([1-9]|[12][0-9]|3[0-2])\/N([1-8])$/.exec(token);
            requireThat(match,'Use numbered aliases only, such as W1/A1/N1. Machine and account slots run from 1 to 32. Network slots run from 1 to 8.');
            const [,os,d,a,n]=match;
            requireThat(c.targets==='both'||os==='W','This candidate is Windows only.');
            requireThat(!registry.has(d)||registry.get(d)===os,'Machine '+d+' already has a different platform. Use another slot.');
            registry.set(d,os);devices.add(d);accounts.add(a);networks.add(n);platforms.add(os);
            if(k==='copy'){
                if(!copyAccounts.has(os))copyAccounts.set(os,new Set());
                copyAccounts.get(os).add(a);
            }
        }
        if(!pass)return;
        if(k==='copy'){
            // The registry binds each physical machine to one platform. Require
            // exactly one machine and two distinct accounts per selected target.
            const targets=copyTargets(c);
            requireThat(tokens.length===targets.length*2 && devices.size===targets.length &&
                targets.every(os=>copyAccounts.get(os)?.size===2),instructions(k,c));
            return;
        }
        const count=need[k]||(k==='install'&&c.targets==='windows'?1:2);
        const ready=tokens.length===count&&devices.size===(k==='switch'?1:count)&&
            (k==='install'||accounts.size===(k==='cloud'?1:count))&&
            (!need[k]||networks.size>=2)&&(k==='switch'||c.targets==='windows'||platforms.size===2);
        requireThat(ready,instructions(k,c));
    }
    function today(){
        const now=new Date();
        return new Date(now.getTime()-now.getTimezoneOffset()*60000).toISOString().slice(0,10);
    }
    function replay(data){
        keys(data,['version','candidate','entries']);
        requireThat(data.version===version&&Array.isArray(data.entries)&&data.entries.length<=1000,'Use a matching backup with up to 1,000 observations.');
        if(!data.candidate){requireThat(data.candidate===null&&!data.entries.length,'Missing candidate.');return empty();}
        const result=start(data.candidate), devices=new Map(),latest=new Map();
        const now=today();
        for(const r of data.entries){
            keys(r,['scope','id','date','state','reference','seats','total','success','confirmed','resolved',
                ...(r&&demoIds(r)?['demoApp','demoBuild']:[]),
                ...(r&&Object.hasOwn(r,'proof')?['proof']:[])]);
            const check=checks.find(item=>item.id===r.id);
            requireThat(check&&['pass','fail','blocked'].includes(r.state),'Unknown check or result.');
            requireThat(check.stage!==2||data.candidate.type==='game','Playtest evidence cannot sign off a paid build.');
            const pass=r.state==='pass',last=latest.get(r.id),old=earlier(r,data.candidate);
            if(demoIds(r)){
                requireThat(pass&&demoCheck(r.id)&&assignedApp(r.demoApp)&&
                    r.demoApp!==data.candidate.app&&number(r.demoBuild),
                    'Use the separate demo App ID and its Steam build ID for a passed demo check.');
                requireThat(!old,'A demo copy pass requires every stamp check.');
            }
            requireThat(r.scope===scope(data.candidate,r),'Observation belongs to a different app, build or platform scope.');
            if(Object.hasOwn(r,'proof')){
                const required=old&&previous[r.id]?previous[r.id]:Object.keys(criteria(r.id,data.candidate));
                requireThat(pass&&required.length>0,'Only revised passing checks take scenario confirmations.');
                keys(r.proof,required);
                requireThat(required.every(k=>r.proof[k]===true),'Verify each scenario before recording a pass.');
            }
            if(pass&&r.id==='defects')requireThat(![...latest.values()].some(entry=>entry.id!=='defects'&&entry.state!=='pass'),
                'Resolve open failures and blockers before clearing the incident review.');
            requireThat(typeof r.date==='string'&&/^20\d\d-\d\d-\d\d$/.test(r.date)&&Number.isFinite(Date.parse(r.date))&&
                new Date(r.date).toISOString().slice(0,10)===r.date&&r.date<=now&&(!last||last.date<=r.date),
                'Choose a valid date, no later than today and no earlier than the previous result for this check.');
            requireThat(typeof r.reference==='string'&&/^[A-Z]{2,8}-[1-9]\d{0,5}$/.test(r.reference),'Enter only a record reference such as QA-17. No personal information.');
            requireThat(r.confirmed===true,'Confirm the evidence and its scope.');
            requireThat(r.resolved===Boolean(pass&&last&&last.state!=='pass'),'Confirm a retest resolved the previous failure or blocker.');
            requireThat(!last||!pass||!result.entries.some(e=>e.id===r.id&&e.reference===r.reference),'Use a new evidence reference for the retest.');
            seats(old&&r.id==='invites'?'pair':check.kind,data.candidate,r.seats,devices,pass);
            if(isCount(check.kind)&&r.state!=='blocked'){
                requireThat(number(r.total)&&r.total<=1000000&&Number.isInteger(r.success)&&r.success>=0&&r.success<=r.total,'Enter valid whole counts with a positive total up to one million.');
                const minimum=check.kind==='joinCount'?98:30;
                requireThat(!pass||r.total>=100&&100*r.success>=minimum*r.total,'Below the minimum. Record a failure or blocker instead.');
            }else requireThat(r.total===null&&r.success===null,'This result takes no counts.');
            latest.set(r.id,r);result.entries.push(r.proof?{...r,proof:{...r.proof}}:{...r});
        }
        return result;
    }
    // Latest date a retest resolved a failure or blocker outside the incident review.
    const resolvedOn=entries=>entries.reduce((d,e)=>e.resolved&&e.id!=='defects'&&e.date>d?e.date:d,'');
    const stale=(date,r)=>r.id==='defects'&&r.state==='pass'&&r.date<date;
    function append(data,r){
        requireThat(data.candidate,'Select a candidate first.');
        requireThat(!stale(resolvedOn(data.entries),r),'Date the incident review no earlier than the latest resolved retest.');
        requireThat(r.state!=='pass'||!demoCheck(r.id)||demoIds(r),'Record the demo App ID and Steam build ID.');
        requireThat(!earlier(r,data.candidate),'Verify each scenario before recording a pass.');
        return replay({...data,entries:[...data.entries,{scope:scope(data.candidate,r),...r}]});
    }
    function report(data){
        const {candidate,entries}=replay(data);
        const latest=new Map(),lastFix=resolvedOn(entries);
        let demo=null;
        for(const row of entries){
            if(row.state!=='pass'&&latest.get('defects')?.state==='pass')latest.delete('defects');
            // The demo can ship independently. Switching back to a previous
            // binary still needs a fresh check of the other side of the pair.
            if(demoIds(row)){
                if(demo&&(demo.app!==row.demoApp||demo.build!==row.demoBuild)){
                    const other=row.id==='demo'?'demoCopy':'demo';
                    if(latest.get(other)?.state==='pass')latest.delete(other);
                }
                demo={app:row.demoApp,build:row.demoBuild};
            }
            // Retain old evidence in history without upgrading an earlier attestation.
            if(earlier(row,candidate)||stale(lastFix,row))latest.delete(row.id);
            else latest.set(row.id,row);
        }
        const groups=stages.map((title,index)=>{
            const items=checks.filter(q=>q.stage===index).map(q=>({...describe(q,candidate),last:latest.get(q.id)}));
            return {title,items,locked:candidate?.type==='playtest'&&index===2,
                done:items.filter(q=>q.last?.state==='pass').length,
                issues:items.filter(q=>q.last&&q.last.state!=='pass').length};
        });
        const active=groups.filter(g=>!g.locked);
        const pending=active.flatMap(g=>g.items).filter(q=>q.last?.state!=='pass');
        const issues=pending.filter(q=>q.last);
        return {groups,issues,pending,demo,next:issues[0]||pending[0],total:active.reduce((sum,g)=>sum+g.items.length,0)};
    }
    function restore(text){
        requireThat(typeof text==='string'&&text.length<=maxBytes,'Backup exceeds 500 KB.');
        let data;
        try{data=JSON.parse(text);}catch{throw Error('Invalid JSON. Choose an exported scorecard.');}
        return replay(data);
    }
    return {checks,stages,empty,start,append,restore,report,criteria,earlier,demoCheck,backup:data=>JSON.stringify(replay(data)),maxBytes,
            isCount,usesSeats,instructions,today};
})();
if(typeof module!=='undefined')module.exports=SteamReadiness;

if(typeof document!=='undefined')(() => {
    const api=SteamReadiness, $=id=>document.getElementById(id);
    const outcomes={pass:'Passed',fail:'Failed',blocked:'Blocked',open:'Unreviewed'};
    let data=api.empty(),filter='all',dirty=false,current,pending,sequence=0;
    const scenarios=document.createElement('div');
    scenarios.id='scenarios';scenarios.className='stack';
    $('resolution').before(scenarios);
    const name=c=>(c.type==='game'?'Base game':'Steam Playtest')+' · App '+c.app+' · Build '+c.build;
    const demoName=d=>'Demo · App '+d.app+' · Build '+d.build;
    const platforms=c=>c.targets==='both'?'Windows + Apple silicon':'Windows only';
    const observations=n=>n+(n===1?' observation':' observations');
    const history=q=>data.entries.filter(r=>r.id===q.id);
    function summary(r){
        const proof=api.criteria(r.id,data.candidate);
        return r.date+' · '+outcomes[r.state]+' · '+r.reference+(r.resolved?' · Retested':'')+
            (r.demoApp?' · '+demoName({app:r.demoApp,build:r.demoBuild}):'')+
            (r.total!==null?' · '+r.success+' of '+r.total+' ('+(100*r.success/r.total).toFixed(2)+'%)':'')+
            (r.seats?' · '+r.seats:'')+
            (api.earlier(r,data.candidate)?' · Earlier criteria only':'')+
            (r.proof?' · '+Object.keys(proof).filter(key=>r.proof[key]).map(key=>proof[key]).join(' '):'');
    }
    function log(q){
        const rows=history(q);
        return rows.length?'<ol>'+rows.map(r=>'<li>'+summary(r)+'</li>').join('')+'</ol>':'';
    }
    function draw(){
        const c=data.candidate;
        $('setup').hidden=!!c;$('workspace').hidden=!c;
        $('save').disabled=$('print').disabled=!c;
        $('printout').replaceChildren();
        if(!c){$('create').reset();$('createError').textContent='';return;}
        $('candidate').textContent=name(c);
        $('scope').textContent=platforms(c)+' · '+observations(data.entries.length)+' · '+(dirty?'Export needed':'No pending changes');
        const {groups,issues,pending:open,next,total,demo}=api.report(data);
        $('demoLabel').hidden=!demo;
        $('demoLabel').textContent=demo?demoName(demo):'';
        const hold=groups.find(g=>!g.locked&&g.items.length!==g.done);
        const headline=hold?(issues.length?'Hold · Resolve issues':'Hold · Collect evidence'):'Owner review due';
        const subtitle=hold?'Next decision · '+hold.title:c.type==='game'?'All current checks have supporting records. Confirm independently before proceeding.':'Private testing checks recorded. Paid review requires a separate base game file.';
        $('decision').innerHTML='<div class="tag">Publisher review</div><h2>'+headline+'</h2><p>'+subtitle+'</p>'+
            '<div class="score"><b>'+(total-open.length)+' / '+total+'</b> checks passed</div><progress aria-label="Passed checks" max="'+total+'" value="'+(total-open.length)+'"></progress>'+
            (next?'<button data-check="'+next.id+'">Next · '+next.title+' →</button>':'');
        $('issueCount').textContent=issues.length+' failed or blocked';
        $('issueCount').className='badge'+(issues.length?' fail':'');
        $('stages').innerHTML=groups.map((g,i)=>'<div class="stage">'+
            (g.locked?'<h3>'+g.title+'</h3><p>Requires a base game candidate</p>':
            '<button data-stage="'+i+'">'+(i+1)+' · '+g.title+' →</button><p>'+g.done+' of '+g.items.length+' passed · '+g.issues+' issues</p>')+'</div>').join('');
        for(const b of document.querySelectorAll('[data-filter]'))b.setAttribute('aria-pressed',String(b.dataset.filter===filter));
        $('listTitle').textContent=typeof filter==='number'?groups[filter].title:'Evidence log';
        let list='',print='<h1>Steam readiness</h1><h2>'+name(c)+'</h2>'+(demo?'<p>'+demoName(demo)+'</p>':'')+
            '<p>'+platforms(c)+' · '+headline+' · '+(total-open.length)+' / '+total+' passed</p><p>Self-reported evidence. Independent publisher review is required.</p>';
        groups.forEach((g,i)=>{
            print+='<h2 class="section">'+g.title+'</h2>';
            if(g.locked){print+='<p>Requires separate base game review.</p>';return;}
            let rows='';
            for(const q of g.items){
                const state=q.last?.state||'open',records=log(q),previous=history(q).at(-1);
                print+='<section><h3>'+q.title+' · '+outcomes[state]+'</h3><p>'+q.detail+'</p>'+records+'</section>';
                if(!(filter===i||filter==='all'||filter==='open'&&state!=='pass'||filter==='issues'&&['fail','blocked'].includes(state)||filter==='pass'&&state==='pass'))continue;
                const label=previous?'Retest':'Record';
                rows+='<article><div><span class="badge '+state+'">'+outcomes[state]+'</span><h3>'+q.title+'</h3><p>'+q.detail+'</p>'+
                    (previous?(!q.last?'<p class="danger">'+(api.demoCheck(q.id)?'Test again with the current demo and record both demo IDs.':'Review again after a later issue or revised criteria.')+'</p>':'')+'<details><summary>History · '+previous.reference+' · '+previous.date+'</summary>'+records+'</details>':'')+'</div>'+
                    '<button data-check="'+q.id+'" aria-label="'+label+' '+q.title+'">'+label+'</button></article>';
            }
            if(rows)list+='<div class="tag">'+(i+1)+' / '+g.title+'</div>'+rows;
        });
        $('printout').innerHTML=print;
        $('list').innerHTML=list||'<p class="section">No checks match this view. Select All to see every applicable check.</p>';
    }
    $('create').onsubmit=event=>{
        event.preventDefault();
        try{
            data=api.start({app:Number($('appid').value),build:Number($('buildid').value),type:$('product').value,targets:$('targets').value});
            dirty=true;filter='all';$('saved').textContent='';draw();
        }catch(e){$('createError').textContent=e.message;}
    };
    function choices(){
        const k=current.kind,pass=$('state').value==='pass',prior=history(current).at(-1);
        const proof=pass?Object.entries(api.criteria(current.id,data.candidate)):[];
        scenarios.hidden=!proof.length;
        scenarios.innerHTML=proof.map(([key,detail])=>'<label class="tick"><input required type="checkbox" data-proof="'+key+'">'+detail+'</label>').join('');
        const resolve=!!(pass&&prior&&prior.state!=='pass');
        $('resolution').hidden=!resolve;$('resolved').required=resolve;$('resolved').checked=false;
        const demo=pass&&api.demoCheck(current.id);
        $('testedDemo').hidden=!demo;
        for(const id of ['demoApp','demoBuild']){$(id).disabled=!demo;$(id).required=demo;}
        if(demo){
            const priorDemo=api.report(data).demo;
            $('demoRule').textContent=priorDemo?demoName(priorDemo)+'. Recording a different demo reopens the other passed demo check.':
                'Read both numbers from the associated demo in Steamworks. Both demo checks need the same build.';
        }
        const count=api.isCount(k)&&$('state').value!=='blocked';
        $('counts').hidden=!count;
        for(const id of ['total','success']){$(id).disabled=!count;$(id).required=count;}
        $('attest').textContent=(k==='owner'?'The responsible owner reviewed this decision. ':
            count?'I reviewed the full eligible cohort for this candidate. ':pass?'I verified this on the stated real machines and authorized accounts. ':'I verified the recorded issue or blocker. ')+
            'The reference supports this result for this build.';
        $('entryError').textContent='';$('confirmed').checked=false;
    }
    function openCheck(id){
        current=api.report(data).groups.flatMap(group=>group.items).find(q=>q.id===id);
        $('review').reset();$('reviewTitle').textContent=current.title;$('detail').textContent=current.detail;
        $('date').max=$('date').value=api.today();
        $('stations').hidden=!api.usesSeats(current.kind);$('seatRule').textContent=api.instructions(current.kind,data.candidate);
        $('seats').placeholder=current.kind==='copy'?'W1/A1/N1 W1/A2/N1'+(data.candidate.targets==='both'?' M2/A1/N1 M2/A2/N1':''):
            'W1/A1/N1 '+(data.candidate.targets==='both'?'M':'W')+'2/A2/N2'+(current.kind==='three'?' W3/A3/N1':'');
        $('denom').textContent=current.kind==='joinCount'?'Eligible attempts':'Eligible testers';
        $('numer').textContent=current.kind==='joinCount'?'Successful joins':'Returned within 7 days';
        choices();$('entry').showModal();
    }
    document.addEventListener('click',event=>{
        const b=event.target.closest('button');
        if(!b)return;
        if(b.hasAttribute('data-close'))b.closest('dialog').close();
        if(b.dataset.check)openCheck(b.dataset.check);
        if(b.dataset.filter||b.dataset.stage){
            filter=b.dataset.filter??Number(b.dataset.stage);draw();$('listTitle').focus();
        }
    });
    $('state').onchange=choices;
    $('review').onsubmit=event=>{
        event.preventDefault();
        const counts=!$('counts').hidden;
        try{
            data=api.append(data,{id:current.id,state:$('state').value,date:$('date').value,
                ...($('testedDemo').hidden?{}:{demoApp:Number($('demoApp').value),demoBuild:Number($('demoBuild').value)}),
                ...(scenarios.hidden?{}:{proof:Object.fromEntries([...scenarios.querySelectorAll('input')].map(box=>[box.dataset.proof,box.checked]))}),
                reference:$('reference').value.trim().toUpperCase(),seats:$('seats').value.trim().toUpperCase().replace(/\s+/g,' '),
                total:counts?$('total').valueAsNumber:null,success:counts?$('success').valueAsNumber:null,
                confirmed:$('confirmed').checked,resolved:$('resolved').checked});
            dirty=true;$('saved').textContent=current.title+' recorded. Export to keep this change.';
            $('entry').close();draw();
            ($('list').querySelector('[data-check="'+current.id+'"]')||$('listTitle')).focus({preventScroll:true});
        }catch(e){$('entryError').textContent=e.message;}
    };
    $('save').onclick=()=>{
        const c=data.candidate,link=document.createElement('a');
        const url=URL.createObjectURL(new Blob([api.backup(data)],{type:'application/json'}));
        link.href=url;link.download='nsj-'+c.type+'-'+c.app+'-'+c.build+'-review.json';link.click();
        setTimeout(()=>URL.revokeObjectURL(url),3000);
        dirty=false;draw();$('saved').textContent='Export requested. Confirm the file reached your downloads before leaving.';
    };
    $('print').onclick=()=>window.print();
    function replace(reset){
        sequence++;pending=reset?api.empty():null;
        $('confirmReplace').reset();$('importError').textContent='';$('apply').disabled=!reset;
        $('chooser').hidden=reset;$('replaceTitle').textContent=reset?'Clear this session?':'Restore a scorecard';
        $('apply').textContent=reset?'Clear & restart':'Replace';
        $('preview').textContent=reset?'All observations will be removed from this tab.':'Choose a trusted, unedited backup. Records are self-reported and unsigned.';
        $('replace').showModal();
    }
    $('restore').onclick=()=>replace(false);$('reset').onclick=()=>replace(true);
    $('upload').onchange=async()=>{
        const id=++sequence,file=$('upload').files[0];
        $('preview').textContent='';$('importError').textContent='';$('agree').checked=false;
        pending=null;$('apply').disabled=true;
        if(!file)return;
        try{
            if(file.size>api.maxBytes)throw Error('Backup exceeds 500 KB.');
            const text=await file.text();
            if(sequence!==id)return;
            const candidate=api.restore(text),c=candidate.candidate;
            if(!c)throw Error('This backup has no candidate.');
            const result=api.report(candidate);
            $('preview').textContent=name(c)+(result.demo?' · '+demoName(result.demo):'')+' · '+platforms(c)+' · '+observations(candidate.entries.length)+' · '+result.pending.length+' outstanding checks';
            pending=candidate;$('apply').disabled=false;
        }catch(e){if(sequence===id)$('importError').textContent=e.message;}
    };
    $('confirmReplace').onsubmit=event=>{
        event.preventDefault();if(!pending||!$('agree').checked)return;
        sequence++;data=pending;pending=null;filter='all';dirty=false;$('replace').close();
        $('saved').textContent=data.candidate?'Restored. Check the evidence against the original records.':'';
        draw();window.scrollTo(0,0);
    };
    window.addEventListener('beforeunload',event=>{if(dirty){event.preventDefault();event.returnValue=true;}});
    draw();
})();
