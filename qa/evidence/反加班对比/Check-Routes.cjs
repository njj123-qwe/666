'use strict';
const fs=require('node:fs'), P=require('node:path'), assert=require('node:assert/strict');
const dir=P.resolve(process.argv[2]);
const read = f=>fs.readFileSync(P.join(dir,f),'utf8').trim().replace(/\r/g,'').split('\n').slice(1);
const csv = fs.readFileSync(P.join(dir,'runs.csv'),'utf8').trim().replace(/\r/g,'').split('\n'), keys=csv.shift().split(',');
const rows=csv.map(line=>Object.fromEntries(line.split(',').map((v,i)=>[keys[i],isNaN(Number(v))?v:+v])));
const base=rows.filter(x=>x.mode==='direct'),lock=rows.filter(x=>x.mode==='locker'),rem=rows.filter(x=>x.mode==='remote');
const web=fs.readFileSync('output/四层公司-自动走位复查.html','utf8');
const prior=JSON.parse(web.split('id="source">')[1].split('</script>')[0]).cases;
const fields=['order','index','route','layout','stations','actors','event','cart','firstWear','firstGun','firstTool','spare','xLocker','yLocker'];
const bonus=rows.filter(x=>x.mode==='bonus');
assert.equal(rows.length,870);
assert.equal(bonus.length,54);
assert.equal(base.length,360);
assert.equal(lock.length,360);
assert.equal(rem.length,96);
assert.equal(new Set(base.map(r=>r.route)).size,360);
const prev=[];
base.forEach((v,i)=>{
 const p=prior[i], id=p.id[3];
 assert.deepEqual([p.f.join('.'),p.l.join('.'),p.a.map(e=>e[1]).join('.'),p.id.join('.'),p.h,p.g],
    [v.route,v.layout,v.stations,v.actors,v.event,v.cart]);
 prev.push(p.v[id]);
});
rows.forEach(x=>{
 const b=base[x.order-1];
 fields.forEach(k=>assert.equal(x[k],b[k]));
 assert.equal(x.points,300);
 assert.ok(x.first<x.arrival&&x.arrival<x.take&&x.take<x.second&&x.second<x.third&&x.third<x.finish);
 if(x.mode==='remote')assert.ok(x.firstTool==='Remote'&&x.call>x.arrival&&x.call<x.take);
 if(x.mode==='bonus')assert.ok(x.spare==='Remote'&&x.wear<x.call&&x.call>x.arrival&&x.call<x.take);
 if(x.mode==='locker'||x.mode==='bonus')assert.ok(x.open>0&&x.wear>x.open&&x.wear<x.first);
});
const med=a=>{a=[...a].sort((a,b)=>a-b);return (a[Math.floor((a.length-1)/2)]+a[Math.floor(a.length/2)])/2};
const count=(a,k)=>a.filter(k).length, minus=(a,k)=>a.map(v=>v[k]-base[v.order-1][k]);
const sec=t=>Number((t/50).toFixed(3)), m=a=>Number(med(a).toFixed(3));
console.log('PASS matching floor order, layout, stations, actors, hazard and cart in all 360 baseline pairs');
console.log('runs',rows.length,'all scored 300, 50 ticks/s');
console.log('old distance median',m(prev.map(x=>x.m)),'current',m(base.map(x=>x.metres)));
console.log('old time median',sec(med(prev.map(x=>x.t))),'current',sec(med(base.map(x=>x.finish))),'paired difference',sec(med(base.map((x,i)=>x.finish-prev[i].t))));
console.log('first deliveries on tick 255',count(base,x=>x.first===255));
for (const k of ['features','arms','tools','openedRooms','lockers','slow','wing'])console.log('direct runs with '+k,count(base,x=>x[k]>0));
for(const [name,b] of Object.entries({locker:lock,Shoes:lock.filter(x=>x.firstWear==='Shoes'),Badge:lock.filter(x=>x.firstWear==='Badge'),Gloves:lock.filter(x=>x.firstWear==='Gloves'),remote:rem,bonus})){
 const delta=minus(b,'finish');
 console.log(name,b.length,'faster',count(delta,d=>d<0),'time delta s',sec(med(delta)),'distance delta m',m(minus(b,'metres')),'slow delta s',sec(med(minus(b,'slow'))),'more slowed',count(minus(b,'slow'),v=>v>0));
}
for (const gear of ['any','Badge','Shoes','Gloves']) {
 const pool=bonus.filter(x=>gear==='any'||x.firstWear===gear);
 const times=minus(pool,'finish'), equip=pool.map(x=>x.finish-lock[x.order-1].finish);
 console.log('bonus',gear,pool.length,'vs direct: faster',count(times,x=>x<0),'median delta',sec(med(times)),'vs locker: faster',count(equip,x=>x<0),'median delta',sec(med(equip)));
}
for(const dept of [3,8,12,16,23,38]){
 const seen=base.filter(x=>x.route.split('.').slice(0,3).includes(String(dept)));
 console.log('floor',dept,'features',count(seen,x=>x.actions.split('.').includes(String(dept))),'out of',seen.length);
}
assert.equal(count(base,r=>r.features===0),199);
assert.equal(count(base,r=>r.openedRooms>0),0);
assert.equal(med(minus(lock,'finish')),529);
assert.equal(med(minus(rem,'finish')),-383.5);
assert.ok(minus(rem,'finish').every(x=>x<0));
const geo={};
for(const line of read('geometry.csv')){
 const [id,kind,...v]=line.split(',');
 (geo[id]??=[]).push([kind,...v.map(Number)]);
}
assert.equal(Object.keys(geo).length,12);
// Compress sampled positions only, keeping endpoints and changes of direction.
// Error is bounded at each sample, including the independent chair trajectory.
function simplify(a) {
 if (a.length<3) return a;
 const f=a[0],l=a.at(-1);let index=-1,highest=11;
 for(let i=1;i<a.length-1;i++){
   const k=(a[i][0]-f[0])/(l[0]-f[0]);
   for(let j=1;j<f.length;j+=2){
    let err=Math.hypot(a[i][j]-f[j]-k*(l[j]-f[j]),a[i][j+1]-f[j+1]-k*(l[j+1]-f[j+1]));
    if(err>highest){index=i;highest=err;}
   }
 }
 if(index<0)return [f,l];
 return simplify(a.slice(0,index+1)).slice(0,-1).concat(simplify(a.slice(index)));
}
const cases=base.map((r,i)=>({n:r.order,dept:r.route.split('.').map(Number),layout:r.layout.split('.').map(Number),wear:r.firstWear,
    locker:[r.xLocker,r.yLocker],prev:prev[i].t}));
read('traces.csv').forEach((line,i)=>{
 const [n,mode,p,q]=line.split(','),row=rows[i];
 assert.equal(+n,row.order);assert.equal(mode,row.mode);
 const parse=v=>v.split(' ').map(pt=>pt.split(':').map(Number));
 let home=null, next=null;
 if(mode!=='remote')home=simplify([[0,1200,1400],...parse(p).filter(v=>v[0]<=row.first)]);
 if((mode==='bonus'||mode==='remote'||mode==='direct'&&(row.firstTool==='Remote'||row.spare==='Remote'))){
   next=parse(q);assert.equal(next[0][0],row.arrival);assert.ok(row.second-next.at(-1)[0]<=6);
   next=simplify(next.map(v=>[v[0]-row.arrival,...v.slice(1)]));
 }
 cases[n-1][mode[0]]={home,next,t:row.finish,m:row.metres,s:row.slow,open:row.open,wear:row.wear,
   a:row.first,b:row.second-row.arrival,g:row.call-row.arrival,take:row.take-row.arrival};
});
assert.equal(cases.filter(x=>x.d.next&&x.r&&x.r.next).length,96);
assert.equal(cases.filter(x=>x.d.home&&x.l.home).length,360);
assert.equal(cases.filter(x=>x.d.next&&x.b&&x.b.next&&x.b.home).length,54);
fs.writeFileSync(P.join(dir,'map.json'),JSON.stringify({geo,cases}));
console.log('PASS checked all 870 records, 12 plans, 360 first floors, 96 remote and 54 combined runs');
