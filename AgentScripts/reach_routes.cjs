// Compare the guide to the routes exported by the Unity ReachGuide script.
// Run from the project root. The test uses no network or external libraries.
'use strict';
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');
const source=path.resolve(process.argv[2]||'docs/Reach');
const reference=process.argv[3]||'Logs/ReachBook/Journeys.tsv';
global.window={};
require(path.join(source,'survey.js'));
require(path.join(source,'navigation.js'));
const map=window.tidalReach;
const W=map.X*2+1,N=W*(map.Z*2+1);
const pos=i=>[i%W-map.X,Math.floor(i/W)-map.Z];
function inflate(raw){
  const out=new Uint8Array(N),r=Buffer.from(raw,'base64');
  let k=0;
  for(let i=0;i<r.length;i+=2){out.fill(r[i+1],k,k+r[i]);k+=r[i];}
  assert.equal(k,N);return out;
}
const land=inflate(map.cells),crossing=inflate(map.passes);
const guide=window.makeReachRoutes(map,land,crossing);
const slots=new Map(),offsets=Buffer.from(map.lots,'base64');
for(let i=0;i<N;i++)if(land[i]&64)slots.set(i,slots.size*10);
const id=([x,z])=>x+map.X+(z+map.Z)*W;
function seam([x,z]){
  const off=slots.get(id([x,z]));
  return [x+offsets.readInt8(off+2),z+offsets.readInt8(off+3)];
}
let mismatches=0,distance=0,total=0,turns=0,base=0,gates=new Set(),maxDelta=0;
for(const line of fs.readFileSync(reference,'utf8').trim().split(/\r?\n/)){
  const [code,side,key,route,metres]=line.split('\t');
  const [,a,b,setup]=code.split('/');
  const pads=[a,b].map(v=>v.split(',').map(Number)),target=+key;
  const capture=setup[0]==='2';
  const goal=target===0?pads[1]:target<=2?seam(pads[target-1]):target<=20?map.veins[target-3]:map.towers[target-21];
  const points=guide.path(pads[+side],goal,capture);
  const actual=guide.length(points);
  if(points.join(',')!==route){
    if(mismatches++<2)console.log(code,side,target,goal,metres,actual,route,points.join(','));
  }
  if(actual!==+metres)distance++;
  maxDelta=Math.max(maxDelta,Math.abs(actual-metres));
  for(const g of guide.gates(points))gates.add(g);
  base+=target===0?1:0;turns+=Math.max(0,points.length-2);total++;
}
console.log({base,total,turns,passes:gates.size,mismatches,distance,maxDelta});
assert(base>=108&&total>=base*43&&gates.size===10);
assert.equal(mismatches,0);
assert.equal(distance,0);
let areas=0,cells=0,usable=0;
const zones=path.join(path.dirname(reference),'Links.tsv');
const expectedCentres=new Set(fs.readFileSync(reference,'utf8').trim().split(/\r?\n/)
  .filter(v=>v.split('\t')[2]==='0').flatMap(v=>v.split('/').slice(1,3)));
for(const row of fs.readFileSync(zones,'utf8').trim().split(/\r?\n/)){
  const [x,z,r,raw]=row.split('\t');
  const {mask}=guide.zone([+x,+z],+r);
  const expected=Buffer.from(raw,'base64');
  const mismatch=mask.findIndex((v,i)=>v!==expected[i]);
  assert.equal(mask.length,expected.length);
  assert.equal(mismatch,-1,'Unexpected coverage near '+[x,z,r,mismatch]);
  for(const v of mask)usable+=v;
  areas++;cells+=mask.length;
}
console.log({areas,cells,usable});
assert(areas>=2*expectedCentres.size&&cells>=areas*69*69&&usable>0);
