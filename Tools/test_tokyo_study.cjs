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
