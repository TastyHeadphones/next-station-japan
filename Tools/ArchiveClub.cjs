'use strict';
const {replay}=require('./ArchiveModel.js');

function sample() {
    const account='passenger';
    const events=[];
    const rows=[];
    function observe(at,online=true) {
        const state=replay(account,events,at,online);
        rows.push({at,action:online?events.at(-1)?.kind:'offline',status:state.status,
            archive:state.archive,baseGame:state.baseGame,paidThrough:state.paidThrough,
            renewal:state.renewal===null?'unknown':state.renewal?'on':'off',canEnroll:state.canEnroll});
    }
    function add(day,kind,fields={}) {
        const at=day+'T12:00:00Z';
        events.push({app:'nsj-fixture',account,seq:events.length+1,agreement:'A',at,kind,...fields});
        observe(at);
    }
    const month={plan:'monthly',cents:299,currency:'USD'};
    const year={agreement:'B',plan:'annual',cents:2999,currency:'USD'};
    add('2028-01-01','offer',{...month,order:'1'});
    add('2028-01-01','approve',{order:'1'});
    add('2028-01-01','settled',{...month,order:'1',until:'2028-02-01T12:00:00Z'});
    observe('2028-01-12T12:00:00Z',false);
    add('2028-02-01','settled',{...month,order:'2',until:'2028-03-01T12:00:00Z'});
    add('2028-02-12','cancel');
    add('2028-03-01','offer',{...year,order:'3'});
    add('2028-03-01','approve',{agreement:'B',order:'3'});
    add('2028-03-01','settled',{...year,order:'3',until:'2029-03-01T12:00:00Z'});
    add('2028-03-02','refund',{agreement:'B',order:'3'});
    add('2028-03-02','billingActive',{agreement:'B'});
    add('2028-03-02','cancel',{agreement:'B'});
    add('2028-03-03','close');
    return rows;
}
module.exports={replay,sample};
if (require.main===module) {
    if (process.argv[2]) {
        const data=JSON.parse(require('node:fs').readFileSync(process.argv[2],'utf8'));
        console.log(JSON.stringify(replay(data.account,data.events,data.serverAsOf,data.online),null,2));
    } else {
        console.log('Archive Club QA only · simulated service reports · no external calls');
        console.table(sample());
    }
}
