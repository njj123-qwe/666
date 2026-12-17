'use strict';
const fs=require('node:fs'), P=require('node:path'), assert=require('node:assert/strict');
const rows=(dir,file)=>{const [key,...lines]=fs.readFileSync(P.join(dir,file),'utf8').trim().replace(/\r/g,'').split('\n');
 const names=key.split(',');
 return lines.map(line=>Object.fromEntries(line.split(',').map((v,i)=>[names[i],isNaN(Number(v))?v:+v])));
};
const base=rows(process.argv[2],'runs.csv').filter(r=>r.mode==='direct');
const hall=rows(process.argv[3],'runs.csv');
assert.equal(hall.length,60);
assert.equal(new Set(hall.map(r=>r.order)).size,60);
const median=values=>{const x=values.sort((a,b)=>a-b);return (x[29]+x[30])/2};
for(const x of hall){
 let ref=base[x.order-1];
 for(const k of ['order','actors','route','layout','event','cart','stations','arrival','points'])assert.equal(ref[k],x[k]);
 assert.equal(x.actions.split('.')[1],'16');
 assert.equal(x.mode,'podium');
}
let saves=hall.map(x=>base[x.order-1].finish-x.finish);
console.log('PASS hall, 60 direct controls compared with 60 podium trips. Faster',saves.filter(v=>v>0).length,'median saved s',median(saves)/50);
assert.equal(saves.filter(v=>v>0).length,52);assert.equal(median(saves),246);
// Design sketch only. One NEW 3.3 m gate through the proposed cabinet wall.
// Compare a centre line against a static floor plan; not a speed or physics test.
const objects=rows(process.argv[2],'geometry.csv').filter(x=>x.map===230);
const staticBlocks=[];
for(const b of objects){
 if(b.kind==='Archive'&&b.x1===24.15&&b.x2===24.65&&b.y1===28.5&&b.y2===36){
   staticBlocks.push({...b,y2:31.95},{...b,y1:35.25});
 } else staticBlocks.push(b);
}
assert.equal(staticBlocks.length,objects.length+1);
const path=[[18,32.65],[22,33.6],[27.9,33.6],[30,32.7],[30,25.75],[17.3,25.75],[17.3,17.5],[12,17.5],[12,5.25]];
let dist=0,space=100;
for(let i=1;i<path.length;i++){
 const a=path[i-1],b=path[i],len=Math.hypot(a[0]-b[0],a[1]-b[1]),steps=Math.ceil(len*200);
 dist+=len;
 for(let j=0;j<=steps;j++){
   const k=j/steps,x=a[0]+k*(b[0]-a[0]),y=a[1]+k*(b[1]-a[1]);
   for(const v of staticBlocks)space=Math.min(space,Math.hypot(Math.max(v.x1-x,0,x-v.x2),Math.max(v.y1-y,0,y-v.y2)));
 }
}
assert(space>1.5);
console.log('PASS concept only, 23F layout 0 station 6, route m',dist.toFixed(2),'sampled min wall clearance m',space.toFixed(2));
console.log('No gameplay was added. Static clearance excludes motion, turning, rivals, other players and moving props.');
const test=rows(process.argv[4],'studio.csv');
assert.equal(test.length,24);
const keys=new Set();
for(const x of test){
 const r=base[x.order-1];
 assert.equal(r.route.split('.')[1],'23');assert.equal(r.layout.split('.')[1],'0');assert.equal(r.stations.split('.')[1],'6');
 assert(['rear','aisle'].includes(x.site));assert([10,20].includes(x.delay));
 assert.equal(x.landed,'True');assert.equal(x.hitOnImpact,'False');
 assert.equal(x.impact-x.locked,72);assert.equal(x.impact-x.arrival,x.waitTicks);
 assert(x.distance>2.45);assert.equal(x.waitTicks,x.site==='rear'?387:110);
 keys.add([x.order,x.site,x.delay].join(':'));
}
assert.equal(keys.size,24);
console.log('PASS 6 matching 23F floor layouts x 2 positions x 2 response delays, 24 actual seals, 0 hits on operator. Aisle 2.20 s, rear 7.74 s, including 1.44 s telegraph.');
