'use strict';
const path=require('node:path'),fs=require('node:fs'),{pathToFileURL}=require('node:url');
const directory=path.join(__dirname,'../Docs/OchaTrial');
const assets=['A.png','B.png',...['0000','0360','0525','0705','0855','1035','1263','1440'].map(n=>n+'.jpg')];
for(const name of assets)if(!fs.existsSync(path.join(directory,name)))throw Error('Missing fixture '+name);
if(fs.readFileSync(path.join(directory,'A.png')).equals(fs.readFileSync(path.join(directory,'B.png'))))
    throw Error('Both reader images are identical');
async function exercise(root,files){
  const by=id=>document.getElementById(id),ok=(v,msg)=>{if(!v)throw Error(msg);};
  const click=id=>{ok(by(id)&&!by(id).disabled,'Unavailable '+id);by(id).click();};
  const select=(id,value)=>{by(id).value=value;by(id).dispatchEvent(new Event('change'));};
  const fit=()=>ok(by('ocha').scrollWidth<=by('ocha').clientWidth+1&&document.documentElement.scrollWidth<=innerWidth+1,'Width');
  let blob;
  URL.createObjectURL=b=>{blob=b;return 'blob:null/';};
  HTMLAnchorElement.prototype.click=()=>{};
  window.confirm=()=>true;
  async function load(state){
    const dt=new DataTransfer();dt.items.add(new File([JSON.stringify(state)],'backup.json'));
    const file=by('ochaLoad');file.files=dt.files;
    await file.onchange({target:file});
  }
  click('openOcha');fit();
  ok(by('ocha').open&&by('ochaAssign').disabled,'Consent on blank');
  await load({mode:'solo',rows:[]});
  ok(by('ochaNotice').textContent.includes('Invalid'),'Different study refused');
  // The shared harness copies only HTML/JS. Missing frames must block assignment.
  click('ochaConsent');await by('ochaAssign').onclick();
  ok(by('ochaProgress').textContent.startsWith('0 /')&&by('ochaNotice').textContent.includes('Missing'),
    'No assignment if assets cannot decode');
  // Resolve only the ten checked local fixtures to their real source directory.
  const source=Object.getOwnPropertyDescriptor(HTMLImageElement.prototype,'src');
  Object.defineProperty(HTMLImageElement.prototype,'src',{get:source.get,set(value){
    const name=value.split('/').at(-1);
    ok(files.includes(name)&&value==='../Docs/OchaTrial/'+name,'Unexpected asset path');
    source.set.call(this,root+name);
  }});
  const state={version:'nsj-ochanomizu/1',rows:Array.from({length:299},(_,i)=>({
    arm:i<150?'A':'B',state:'done',ticket:'same',roam:(i%150)<(i<150?97:119)?'bridge':'same'
  }))};
  state.rows[0]={arm:'A',state:'open'};
  await load(state);ok(by('ochaLoad'),'Nonfinal open slot refused');
  state.rows[0]={arm:'A',state:'done',ticket:'same',roam:'bridge'};
  state.rows[298]={arm:'B',state:'open'};
  await load(state);ok(!by('ochaAssign')&&by('ochaMiss'),'Recovered slot cannot see the guide twice');
  click('ochaMiss');click('ochaConsent');await by('ochaAssign').onclick();
  const assignment=JSON.parse(await blob.text()).rows.at(-1);
  ok(assignment.arm==='B'&&assignment.state==='open','Concealed last slot and saved before viewing');
  click('ochaBegin');
  for(const name of files.slice(1)){
    const img=by('ochaImage').querySelector('img');
    ok(img&&img.complete&&img.naturalWidth&&img.src.endsWith('/'+name),'Image '+name);
    ok(!by('ocha').innerText.includes(name)&&!by('ochaVerdict'),'No filename or results');
    click('ochaZoom');fit();click('ochaZoom');fit();click('ochaNext');
  }
  ok(by('ochaDone').disabled,'Both responses optional and blank');
  select('ochaTicket','same');ok(by('ochaDone').disabled,'One answer insufficient');
  select('ochaRoam','bridge');fit();click('ochaDone');
  ok(!by('ochaTicket')&&!by('ochaVerdict'),'No answers or score for reader');
  click('ochaHand');fit();
  ok(by('ochaVerdict').innerText.includes('criteria met')&&!by('ochaAssign'),'Endpoint 120 versus 97');
  click('ochaErase');click('ochaSave');
  const erased=JSON.parse(await blob.text());
  ok(Object.keys(erased.rows[299]).length===2&&erased.rows[299].state==='withdrawn','Erase answers, keep slot');
  ok(by('ochaVerdict').innerText.includes('missed'),'Withdrawals change the result');
  click('ochaBack');ok(by('plan').disabled&&by('save').disabled,'Core studies unaffected');
  ok(performance.getEntriesByType('resource').every(r=>r.name.startsWith('file:')),'No online resources');
  document.documentElement.dataset.result='passed';
}
const source={toString:()=>`()=>(${exercise})(${JSON.stringify(pathToFileURL(directory+path.sep).href)},${JSON.stringify(assets)})`};
require('./offline_browser.cjs')(source,'Wayfinding',['PlaytestModel.js','Wayfinding.js'],'ochatrial');
