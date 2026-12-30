// Run with Node from the project root. Validates the exported offline desk
// without booting a browser or importing any game saves.
"use strict";
const assert = require("node:assert/strict");
const path = require("node:path");
const fs = require("node:fs");
const dir = path.resolve(process.argv[2] || "docs/Tide");
const html = fs.readFileSync(path.join(dir,"index.html"),"utf8");
const script = fs.readFileSync(path.join(dir,"handbook.js"),"utf8");
const css = fs.readFileSync(path.join(dir,"handbook.css"),"utf8");
const ids = Array.from(html.matchAll(/\bid="([^"]+)"/g),m=>m[1]);
assert.equal(ids.length,new Set(ids).size);
for(const [_,id] of script.matchAll(/\$\("([^"]+)"\)/g))assert.ok(ids.includes(id),"unknown control "+id);
for(const [_,url] of html.matchAll(/\b(?:href|src|poster)="([^"]+)"/g)){
    if(url.startsWith("#"))assert.ok(ids.includes(url.slice(1)),url);
    else assert.ok(fs.statSync(path.resolve(dir,url)).size>0,url);
}
for(const [_,url] of css.matchAll(/url\("([^"]+)"\)/g))assert.ok(fs.statSync(path.resolve(dir,url)).size>0,url);
for(const [_,image] of script.matchAll(/^    \["([A-Za-z]+)","/mg))assert.ok(fs.statSync(path.join(dir,image+".jpg")).size>0,image);
for(const [_,stamp] of html.matchAll(/data-time="([^"]+)"/g))assert.ok(+stamp>=0&&+stamp<2911/60);
assert.equal(Array.from(html.matchAll(/data-time=/g)).length,7);
const starter=html.match(/href="([^"]*快速开始\.txt)"/)[1];
global.window = globalThis;
require(path.join(dir, "survey.js"));
require(path.join(dir, "plot.js"));
const {sites,oil,ports,reserve,pads,beaches,gates} = TideAtlas;
const {read,code,nearest,hint,locate,opponent,harbours,valid,matches,distance2,presets} = TidePlot;

assert.equal(sites.length,6592);
assert.equal(new Set(sites.map(([x,y])=>x+","+y)).size,sites.length);
assert.equal(new Set(hint).size,8);
assert.ok(hint.every(i=>sites[i]));
assert.equal(ports.length,149);
assert.equal(pads.length,1506);
assert.equal(beaches.length,2883);
assert.equal(gates.filter(p=>p[2]===0).length,3);
assert.equal(gates.length,10);
assert.equal(oil.length,10);
// Rebuild the grid from the exported strips. Check the actual polyline
// segments drawn by the handbook, including both neighbours on a corner.
const depth=new Uint8Array(351*281);
const indexOf=(x,z)=>x+175+351*(z+140);
for(const [x,z,n] of TideAtlas.lanes){
    assert.ok(Number.isInteger(x)&&Number.isInteger(z)&&Number.isInteger(n));
    assert.ok(x>=-175&&x+n<=176&&z>=-140&&z<=140&&n>0);
    const start=indexOf(x,z);
    for(let u=start;u<start+n;u++){assert.equal(depth[u],0);depth[u]=1}
}
const navigable=(x,z)=>Math.abs(x)<=175&&Math.abs(z)<=140&&depth[indexOf(x,z)]===1;
for(const [x,z,width] of gates)assert.equal(navigable(x,z),width>0);
for(const [x,z] of pads)assert.ok(navigable(x,z));
for(const [,,x,z] of beaches)assert.ok(navigable(x,z));
for(const [x,z] of sites)assert.ok(!navigable(x,z));
let segments=0;
function fairway([x,z],[a,b]){
    const dx=Math.abs(a-x),dz=Math.abs(b-z),sx=Math.sign(a-x),sz=Math.sign(b-z);
    assert.ok(Number.isInteger(dx)&&Number.isInteger(dz)&&navigable(x,z)&&navigable(a,b));
    let ix=0,iz=0;
    while(ix<dx||iz<dz){
        const rest=(2*ix+1)*dz-(2*iz+1)*dx;
        if(rest===0)assert.ok(navigable(x+sx,z)&&navigable(x,z+sz),"closed corner");
        if(rest<=0){x+=sx;ix++}
        if(rest>=0){z+=sz;iz++}
        assert.ok(navigable(x,z),"route crosses land");
    }
    segments++;
}
let routes=0,total=0,adjusted=0,accepted=0,chosen=0;
const piers=new Set(pads.map(p=>p.slice(0,2).join(",")));
for(const [x,y,a,b,courses] of ports){
    assert.ok(piers.has(x+","+y));
    fairway([x,y],[a,b]);
    assert.equal(courses.length,oil.length);
    courses.forEach(([metres,waypoints],i)=>{
        let at=[a,b],walk=0;
        for(const p of waypoints){
            fairway(at,p);
            walk+=Math.sqrt(distance2(at,p));at=p;
        }
        assert.deepEqual(at,oil[i]);
        assert.ok(Math.abs(metres-walk)<=.5002);
        routes++;
    });
}
function overlap(u,v){
    const x=u[2]-v[2],y=u[3]-v[3],a=u[2]-v[0],b=u[3]-v[1],c=v[2]-u[0],d=v[3]-u[1];
    return distance2(u,v)<324||x*x+y*y<121||a*a+b*b<81||c*c+d*d<81;
}
const alternatives=new Set();
for(let a=0;a<sites.length;a++){
    const here=sites[a],near=ports[here[3]];
    assert.ok(distance2(here,near)<=2500);
    for(let b=0;b<sites.length;b++){
        if(!valid(a,b))continue;
        total++;
        const there=sites[b],far=ports[there[3]];
        if(overlap(near,far)){
            const key=here[3]+"-"+b;
            assert.ok(Object.hasOwn(reserve,key));
            alternatives.add(key);
            const [first,other]=harbours({a,b});
            assert.ok(!overlap(first,other)&&distance2(there,other)<=2500);
            adjusted++;
        }
    }
}
assert.equal(total,33471240);
assert.equal(adjusted,1882);
assert.equal(alternatives.size,240);
assert.equal(Object.keys(reserve).length,alternatives.size);
const sample=read(presets[0][1]);
const {lanes,monitor,hqRadius}=TideAtlas;
assert.equal(lanes.reduce((s,row)=>s+row[2],0),36810);
assert.equal(monitor,23);
assert.equal(hqRadius,3.78);
const risk=TidePlot.threat(read("T51/-117,72/-31,85/1241"),1);
const deep=TidePlot.threat(read("T51/-117,72/20,89/1241"),1);
assert.ok(risk.canHit&&!deep.canHit);
assert.deepEqual(risk.near,[-40,85]);
assert.deepEqual(deep.near,[-16,96]);
assert.equal(risk.edge.toFixed(2),"5.22");
assert.equal(deep.edge.toFixed(2),"32.89");
assert.equal(risk.area.reduce((s,row)=>s+row[2],0),481);
let inRange=0;
for(const a of hint)for(const b of hint)if(valid(a,b)){
    for(const rule of [3,5])for(const side of [0,1]){
        if(TidePlot.threat({a,b,rule},side).canHit)inRange++;
    }
}
for(const east of ["-31,85","20,89"])for(const side of [0,1]){
    if(TidePlot.threat(read("T51/-117,72/"+east+"/1241"),side).canHit)inRange++;
}
assert.equal(inRange,167);
for(const [name,ticket,well] of presets){
    const m=read(ticket);assert.ok(m,name);assert.equal(code(m),ticket);
    const [a,b]=harbours(m).map(p=>p[4][well][0]);
    if(name==="抢北河口")assert.equal(Math.abs(a-b),5);
    if(name==="西岬出航")assert.deepEqual([a,b],[83,426]);
}
for(const line of fs.readFileSync(path.resolve(dir,starter),"utf8").split(/\r?\n/)){
    if(line.startsWith("T51/"))assert.equal(code(read(line)),line);
}
for(const bad of ["", "R41/-117,72/87,-88/5241","T51/-117,72/-117,72/5241","T51/-117,72/87,-88/5215","T51/0,0/87,-88/5241",
    "T51/-117,72/87,-88/5441","T51/-117,72/87,-88/3241","T51/-117,72/87,-88/32111","T51/-117,72/87,-88/3212","T51/-117,72/87,-88/4241"])
    assert.equal(read(bad),null,bad);
for(let rule=1;rule<=5;rule++)for(let level=1;level<=3;level++)
    for(let force=1;force<=4;force++)for(let wings=1;wings<=8;wings++)for(let rival=0;rival<=4;rival++){
        const m={...sample,rule,level,force,wings,rival};
        const n=read(code(m));
        if((rule===3&&(force!==1||rival!==0||wings!==1))||(rule===4&&wings!==1))assert.equal(n,null);
        else{assert.deepEqual(n,m);accepted++}
    }
for(const a of hint){
    assert.equal(nearest(sites[a]),a);
    for(let side=0;side<=1;side++){
        const m={...sample};
        locate(m,side,sites[side?m.a:m.b]);
        assert.equal(side?m.b:m.a,side?sample.a:sample.b);
        assert.ok(valid(m.a,m.b));
    }
    for(let style=0;style<4;style++){
        const m=locate({...sample},0,sites[a]),prior=m.b;
        const count=opponent(m,style,()=>.5);
        assert.equal(count,sites.filter((_,i)=>i!==prior&&matches(a,i,style)).length);
        if(count){chosen++;assert.ok(m.b!==prior&&matches(a,m.b,style))}
    }
}
console.log({sites:sites.length,total,adjusted,alternatives:alternatives.size,routes,segments,accepted,chosen,inRange,examples:presets.length});
