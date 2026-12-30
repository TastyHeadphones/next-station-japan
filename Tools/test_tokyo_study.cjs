'use strict';
const assert=require('node:assert/strict');
const test=require('node:test');
const m=require('./TokyoStudyModel.js');
const completed={status:'done',exposure:'ended',scope:'correct',route:'correct',choice:'13'};
function run(change={}){
    let s=m.blank('ja');
    for(let i=0;i<40;i++){
        s=m.assign(s,()=>0);
        s=m.close(s,{...completed,choice:i<=10?'01':'13',...change[i]});
    }
    return s;
}
test('empty 10-language pilot, no guessed results',()=>{
    assert.equal(new Set(m.languages).size,10);
    m.languages.forEach(code=>assert.deepEqual(m.validate(m.blank(code)).rows,[]));
    const summary=m.summary(m.blank());
    assert.equal(summary.decision,'pending');
    assert.equal(summary.still.total+summary.film.total,0);
    assert.throws(()=>m.blank('other'));
});
test('draws use the remaining pool, preserve the denominator after loss and stop at 40',()=>{
    let s=m.blank();
    s=m.assign(s,()=>.5);
    assert.equal(s.rows[0].arm,'film');
    assert.throws(()=>m.assign(s));
    s=m.assign(m.close(s,{status:'failed'}),()=>.5);
    assert.equal(s.rows[1].arm,'still');
    s=m.close(s,{status:'lost'});
    for(let i=2;i<40;i++)s=m.close(m.assign(s,()=>.9999),completed);
    assert.deepEqual([m.summary(s).film.total,m.summary(s).still.total],[20,20]);
    assert.equal(m.summary(s).film.failed,1);
    assert.equal(m.summary(s).still.lost,1);
    assert.throws(()=>m.assign(s));
    assert.throws(()=>m.assign(m.blank(),()=>1));
});
test('locked arm, strict outcomes, no names or out-of-order assignments',()=>{
    const open=m.assign(m.blank(),()=>0);
    for(const item of [{...completed,arm:'film'},{...completed,name:'x'},{...completed,choice:null},
        {...completed,scope:'13'},{...completed,route:'demoWalk'},{...completed,exposure:'paused'},
        {status:'failed',scope:'correct'},{status:'withdrawn'}])assert.throws(()=>m.close(open,item));
    for(const bad of [{...open,version:3},{...open,notes:''},{...open,rows:[...open.rows,...open.rows]},
        {...open,rows:Array(21).fill({arm:'film',status:'lost'})},{...open,rows:[{arm:'x',status:'lost'}]}]){
        assert.throws(()=>m.restore(JSON.stringify(bad)));
    }
    assert.throws(()=>m.close(m.blank(),completed));
});
test('restore interrupted slots as lost, permanently strip scores on withdrawal',()=>{
    const assigned=m.assign(m.blank(),()=>0);
    const recovered=m.restore(JSON.stringify(assigned));
    assert.equal(recovered.rows[0].status,'lost');
    assert.equal(m.summary(recovered).still.choiceMissing,1);
    const done=m.close(assigned,completed);
    assert.deepEqual(m.restore(JSON.stringify(done)),done);
    assert.equal(assigned.rows[0].status,'assigned');
    for(const s of [assigned,done,recovered]){
        const now=m.withdraw(s,0);
        assert.deepEqual(now.rows,[{arm:'still',status:'withdrawn'}]);
        assert.equal(m.summary(now).still.chosen,0);
        assert.equal(m.summary(now).still.missing,1);
        assert.throws(()=>m.withdraw(s,-1));
    }
});
test('separate nonchoice, unclear, declined, unobserved and early exits',()=>{
    const r=m.summary(run({0:{choice:'none',exposure:'early'},1:{choice:'other'},2:{choice:'unclear'},
        3:{choice:'skip'},4:{choice:'unknown'},5:{route:'skip',scope:'unknown'}})).still;
    assert.deepEqual([r.none,r.other,r.unclear,r.choiceMissing,r.early,r.missing,r.first,r.chosen],[1,1,1,2,1,1,6,9]);
});
test('conditional direction only at 40, choice must improve without lost comprehension',()=>{
    assert.equal(m.summary(run()).decision,'testFilm');
    assert.equal(m.summary(run({25:{scope:'wrong'}})).decision,'inconclusive');
    const tied=run();
    tied.rows.forEach(r=>r.choice='13');
    assert.equal(m.summary(tied).decision,'inconclusive');
    tied.rows[0].choice='unknown';
    assert.equal(m.summary(tied).decision,'inconclusive');
    tied.rows[39]={status:'assigned',arm:'film'};
    assert.equal(m.summary(tied).decision,'pending');
});
test('revise on two distinct key errors in one arm, hold if omissions could hit that limit',()=>{
    const one={scope:'demoWalk',route:'b2'};
    const overlap=m.summary(run({0:one,21:one}));
    assert.equal(overlap.still.critical,1);
    assert.equal(overlap.decision,'testFilm');
    assert.equal(m.summary(run({0:one,1:{route:'b2'}})).decision,'revise');
    assert.equal(m.summary(m.withdraw(run({0:one}),2)).decision,'inconclusive');
    assert.equal(m.summary(run({0:{scope:'unknown'},21:{route:'unclear'}})).decision,'inconclusive');
});

const scored={...completed,mask:'hidden'};
function compare(card,clip,changes={}){
    let s=m.blank('en',2);
    for(let i=0;i<40;i++){
        s=m.assign(s,()=>0);
        const right=i%20<(i<20?card:clip);
        // All choices favor the card. The follow-up is about comprehension.
        s=m.close(s,{...scored,choice:i<20?'13':'01',route:right?'correct':'wrong',...changes[i]});
    }
    return s;
}
test('protocol and arms cannot be mixed, even if answers were erased',()=>{
    const old=m.blank('en'),current=m.blank('en',2);
    for(const s of [old,current]){
        const other=s.version===1?current:old;
        assert.throws(()=>m.restore(JSON.stringify(s),other.version));
        assert.throws(()=>m.validate({...s,study:other.study}));
        for(const draw of [0,.9]){
            const open=m.assign(s,()=>draw);
            assert.equal(m.isMotion(open),draw===.9);
            assert.throws(()=>m.validate({...other,rows:open.rows}));
            const empty=m.withdraw(open,0);
            assert.throws(()=>m.validate({...other,rows:empty.rows}));
            assert.equal(m.restore(JSON.stringify(open),s.version).rows[0].status,'lost');
        }
    }
    assert.throws(()=>m.close(m.assign(old),scored));
    assert.throws(()=>m.close(m.assign(current),completed));
    assert.throws(()=>m.close(m.assign(current),{...scored,mask:'guess'}));
    const full=compare(14,17);
    assert.deepEqual(m.restore(JSON.stringify(full),2),full);
    assert.throws(()=>m.assign(m.withdraw(full,2)));
});
test('Balance requires 16 masked explanations and a lead of three, independent of choices',()=>{
    const exact=m.summary(compare(13,16));
    assert.equal(exact.decision,'testFilm');
    assert.deepEqual([exact.still.total,exact.film.total,exact.still.chosen,exact.film.chosen],[20,20,20,0]);
    assert.equal(m.summary(compare(12,15)).decision,'inconclusive');
    assert.equal(m.summary(compare(14,16)).decision,'inconclusive');
    assert.equal(m.summary(compare(16,20)).decision,'testFilm');
    const open=compare(10,18);
    open.rows[39]={status:'assigned',arm:'clip'};
    assert.equal(m.summary(open).decision,'pending');
});
test('unknowns, withdrawal and broken masking can remove an apparent advantage',()=>{
    const high=m.summary(compare(13,16,{19:{mask:'known'}}));
    assert.deepEqual([high.still.correct,high.still.maxCorrect,high.still.known],[13,14,1]);
    assert.equal(high.decision,'inconclusive');
    const low=m.summary(compare(13,16,{20:{mask:'unsure'}}));
    assert.deepEqual([low.film.maskedCorrect,low.film.correct,low.film.unsure],[15,16,1]);
    assert.equal(low.decision,'inconclusive');
    assert.equal(m.summary(compare(13,16,{19:{route:'skip'}})).decision,'inconclusive');
    const erased=m.withdraw(compare(13,16),20);
    assert.deepEqual(erased.rows[20],{arm:'clip',status:'withdrawn'});
    assert.equal(m.summary(erased).decision,'inconclusive');
    assert.equal(m.summary(m.withdraw(compare(10,18),20)).decision,'testFilm');
});
test('Balance counts overlapping errors once and applies the stop rule to each group',()=>{
    const key={route:'b2',scope:'demoWalk'};
    const single=m.summary(compare(12,18,{17:key,38:key}));
    assert.equal(single.decision,'testFilm');
    assert.equal(single.still.critical,1);
    for(const i of [16,38]){
        assert.equal(m.summary(compare(10,18,{[i]:key,[i+1]:{route:'b2'}})).decision,'revise');
        assert.equal(m.summary(compare(10,18,{[i]:key,[i+1]:{mask:'unsure'}})).decision,'inconclusive');
    }
});
test('Balance uses the published ten-language journeyThrough copy from the game',()=>{
    const {readFileSync}=require('node:fs'),{join}=require('node:path');
    const lines=readFileSync(join(__dirname,'../Assets/Resources/Passenger.txt'),'utf8').split(/\r?\n/);
    const words=lines.find(l=>l.startsWith('journeyThrough|')).split('|').slice(1);
    assert.equal(words.length,m.languages.length);
    const source=readFileSync(join(__dirname,'TokyoStudy.js'),'utf8');
    const entries=JSON.parse(source.match(/const through=(\[[\s\S]*?\]);/)[1]);
    assert.deepEqual(entries,words);
});
