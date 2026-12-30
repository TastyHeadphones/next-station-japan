'use strict';
const test=require('node:test'),assert=require('node:assert/strict');
const study=require('./DemoStudy.js');
const answers=(yes,stop)=>Array.from({length:12},(_,i)=>[i<yes?'yes':'no',i<stop?'yes':'no']);
test('Hides the verdict until all observations are recorded',()=>{
    const rows=answers(10,2);
    rows[0][0]='';
    assert.deepEqual(study(rows),{recorded:11,size:12,status:'open'});
});
test('One feature and satisfaction may come from the same person',()=>{
    const data=study(answers(7,5));
    assert.equal(data.both,5);
    assert.equal(data.grid[0][1],2);
    assert.equal(data.grid.flat().reduce((a,b)=>a+b),12);
});
test('Checks both cutoffs independently, including exact ties',()=>{
    for(let a=0;a<=12;a++)for(let b=0;b<=12;b++)
        assert.equal(study(answers(a,b)).status,a<7||b>=6?'compare':'retain');
});
test('Unknowns can make either decision inconclusive',()=>{
    const rows=answers(6,5);
    rows[6][0]='unclear';
    rows[10][1]='missing';
    assert.equal(study(rows).status,'uncertain');
    rows[6][0]='yes';
    assert.equal(study(rows).status,'uncertain');
    rows[10][1]='no';
    assert.equal(study(rows).status,'retain');
    rows[11]=['missing','unclear'];
    assert.equal(study(rows).missing,1);
});
test('Checks unknown answers against all ways the missing data might resolve',()=>{
    for(let a=0;a<=12;a++)for(let b=0;b<=12;b++)for(let missing=0;missing<=12;missing++){
        const rows=answers(a,b),verdicts=new Set();
        for(let i=0;i<missing;i++)rows[i]=['unclear','missing'];
        for(let i=0;i<=missing;i++)for(let j=0;j<=missing;j++)
            verdicts.add((Math.max(0,a-missing)+i<7 || Math.max(0,b-missing)+j>=6)?'compare':'retain');
        assert.equal(study(rows).status,verdicts.size===2?'uncertain':[...verdicts][0]);
    }
});
test('Rejects wrong group sizes and unrecognised entries',()=>{
    assert.throws(()=>study(answers(5,0).slice(1)));
    assert.throws(()=>study([...answers(10,2),['yes','yes']]));
    const rows=answers(6,8);
    rows[1][0]='1';
    assert.throws(()=>study(rows));
});
