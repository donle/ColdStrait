// Exercise the offline handbook's event handlers against small in-memory
// doubles. No browser, local preferences, system clipboard or playback.
"use strict";
const fs = require("node:fs");
const assert = require("node:assert/strict");
const path = require("node:path");
const vm = require("node:vm");
const root = path.resolve(process.argv[2] || "docs/Tide");
const source = f => fs.readFileSync(path.join(root,f),"utf8");
const html = source("index.html");
const noop = ()=>{};
const marks = {};
let shapes=0, copied=null;
const draw={};
for(const op of ["arc","moveTo","lineTo","translate","rotate","clearRect","fillRect","strokeRect","bezierCurveTo"]){
    draw[op]=(...args)=>{
        assert.ok(args.every(Number.isFinite),op);
        if(op==="fillRect"&&draw.fillStyle.startsWith("#ff802b"))marks.exposure+=args[2]/4;
        shapes++;
    };
}
for(const op of ["save","restore","setLineDash","beginPath","stroke","fill","strokeText","fillText","closePath"])draw[op]=noop;
class Control {
    children=[];options=[];selectedIndex=0;attrs={};events={};style={};dataset={};classes=new Set();
    classList={toggle:(key,on)=>on?this.classes.add(key):this.classes.delete(key)};
    constructor(tag){this.tag=tag}
    setAttribute(k,v){this.attrs[k]=String(v)}
    removeAttribute(k){delete this.attrs[k]}
    getAttribute(k){return this.attrs[k]??null}
    append(...children){this.children.push(...children)}
    replaceChildren(...children){this.children=children}
    querySelector(tag){return this.children.find(a=>a.tag===tag)}
    addEventListener(name,fn){this.events[name]=fn}
    add(option){this.options.push(option)}
    get value(){return this.val||""}
    set value(n){
        this.val=String(n);
        if(this.tag==="select")assert.ok(this.options.some(o=>o.value===this.val),"missing option "+this.val);
    }
    select(){this.selected=this.value}
    scrollIntoView(){}
    focus(){}
}
class Option {constructor(text,value){this.text=text;this.value=String(value)}}
const ids={};
for(const [,tag,id] of html.matchAll(/<(\w+)[^>]*?\sid="(\w+)"/g))ids[id]=new Control(tag);
for(const [,id,body] of html.matchAll(/<select id="(\w+)"[^>]*>(.*?)<\/select>/g)){
    for(const [,value,text] of body.matchAll(/<option(?: value="(\d+)")?>([^<]+)<\/option>/g))ids[id].add(new Option(text,value??text));
}
const lists={};
for(const name of ["course","time","side"]){
    lists["[data-"+name+"]"]=Array.from(html.matchAll(new RegExp('data-'+name+'="([0-9.]+)"','g')),m=>{
        const b=new Control("button");b.dataset[name]=m[1];b.append(new Control("b"));return b;
    });
}
const video=Object.assign(new Control("video"),{currentTime:0,play:async()=>{}});
const index=ids.atlas;
const rect={left:67,top:130,width:700,height:560};
Object.assign(index,{getContext:()=>draw,getBoundingClientRect:()=>rect,setPointerCapture:noop});
ids.hover.offsetWidth=180;
ids.lightbox.append(new Control("img"),new Control("p"));
ids.lightbox.showModal=()=>{ids.lightbox.open=true};
ids.lightbox.close=()=>{ids.lightbox.open=false};
const doc={
    getElementById:k=>ids[k], createElement:t=>new Control(t),execCommand:()=>false,
    querySelector:key=>key==="video"?video:null,
    querySelectorAll:key=>key==="button.zoom"?ids.gallery.children.map(f=>f.children[0]):lists[key]
};
const context=vm.createContext({
    document:doc,location:{},Option,navigator:{clipboard:{writeText:async text=>{copied=text}}}
});
for(const file of ["survey.js","plot.js","handbook.js"]){
    vm.runInContext((file==="survey.js"?"globalThis.window=globalThis;\n":"")+source(file),context,{filename:file,timeout:3000});
}
const {sites,oil}=context.TideAtlas;
const {read,presets,harbours,hint,valid,matches}=context.TidePlot;
const current=()=>read(ids.code.value);
const change=(id,n)=>{
    const t=ids[id];assert.ok(!t.disabled);t.value=n;t.onchange({target:t});assert.ok(current());
};
function pointer(name,[x,z],button=0,type="mouse"){
    index.events["pointer"+name]({isPrimary:true,button,pointerId:3,pointerType:type,preventDefault:noop,
        clientX:rect.left+(175+x)*rect.width/350,clientY:rect.top+(140-z)*rect.height/280});
}
const key=(n,shiftKey=false)=>index.onkeydown({code:"Digit"+n,shiftKey,preventDefault:noop});
assert.equal(ids.code.value,presets[0][1]);
assert.equal(ids.presets.children.length,6);
for(const [j,[name,ticket,target]] of presets.entries()){
    const b=ids.presets.children[j];assert.equal(b.textContent,name);b.onclick();
    assert.equal(ids.code.value,ticket);assert.equal(ids.field.value,String(target));
    assert.equal(b.getAttribute("aria-pressed"),"true");
    const [p,q]=harbours(current());
    for(let i=0;i<10;i++){
        change("field",i);
        assert.equal(ids.lenA.textContent,"我方 "+p[4][i][0]+" m");
        assert.equal(ids.lenB.textContent,"对手 "+q[4][i][0]+" m");
    }
    for(const b of lists["[data-course]"]){
        b.onclick();assert.equal(ids.field.value,String(b.dataset.field));assert.equal(ids.code.value,ticket);
    }
}
ids.presets.children[3].onclick();
marks.exposure=0;pointer("move",[-31,85]);assert.match(ids.hover.textContent,/5\.2 米 · 橙区可炮击/);assert.equal(marks.exposure,481);
pointer("leave",[0,0]);assert.ok(ids.hover.hidden);
ids.presets.children[1].onclick();
marks.exposure=0;pointer("move",[20,89]);assert.match(ids.hover.textContent,/32\.9 米 · 舰炮射程外/);assert.equal(marks.exposure,0);
pointer("move",oil[3]);assert.equal(ids.field.value,"3");
pointer("leave",[0,0]);assert.equal(ids.field.value,"1");
pointer("down",oil[8],0,"touch");assert.equal(ids.field.value,"8");
assert.equal(ids.code.value,presets[1][1]);
pointer("down",sites[hint[2]]);pointer("move",sites[hint[3]]);pointer("up",sites[hint[3]]);
assert.equal(current().a,hint[3]);
pointer("down",sites[hint[3]],2);pointer("cancel",sites[hint[3]],2);
assert.equal(current().b,hint[3]);assert.ok(valid(current().a,current().b));
for(let i=0;i<8;i++){
    key(i+1);assert.equal(current().a,hint[i]);
    key(i+1,true);assert.equal(current().b,hint[i]);assert.ok(valid(current().a,current().b));
}
const prior=current();key(0);assert.equal(current().b,prior.a);assert.equal(current().a,prior.b);
for(const id of ["coasts","lots","resource"]){
    ids[id].onclick();assert.equal(ids[id].getAttribute("aria-pressed"),"true");ids[id].onclick();
}
for(let i=0;i<4;i++){
    ids.example.onclick();ids.style.selectedIndex=i;ids.style.onchange();key(9);
    const m=current();
    if(sites.some((s,k)=>k!==read(presets[0][1]).b&&matches(m.a,k,i)))assert.ok(matches(m.a,m.b,i));
    else assert.ok(ids.status.classes.has("bad"));
}
ids.example.onclick();change("level",3);change("force",4);change("wings",8);change("rival",2);
assert.match(ids.wings.options[7].text,/78 对 80/);
change("rule",4);assert.equal(current().wings,1);assert.ok(ids.wings.disabled);
change("rule",3);assert.equal(current().force,1);assert.equal(current().rival,0);
assert.ok(ids.rival.disabled&&ids.wings.disabled&&ids.force.disabled);
change("rule",2);assert.ok(!ids.wings.disabled&&!ids.force.disabled&&!ids.rival.disabled);
for(const b of ids.roster.children){b.onclick();assert.equal(ids.model.alt,ids.spec.children[0].textContent)}
assert.equal(ids.roster.children.length,7);
assert.equal(ids.gallery.children.length,12);
for(const frame of ids.gallery.children){
    frame.children[0].onclick();assert.ok(ids.lightbox.open);
    assert.equal(ids.lightbox.querySelector("p").textContent,frame.children[1].textContent);
    ids.lightbox.events.click({target:ids.lightbox});assert.equal(ids.lightbox.open,false);
}
for(const b of lists["[data-time]"]){
    b.onclick();video.events.timeupdate();
    assert.equal(video.currentTime,+b.dataset.time);assert.ok(b.classes.has("current"));
    assert.equal(lists["[data-time]"].filter(x=>x.getAttribute("aria-current")==="true").length,1);
}
(async()=>{
    ids.example.onclick();
    ids.code.value="T51/bad";await ids.copy.onclick();
    assert.equal(copied,null);assert.ok(ids.status.classes.has("bad"));
    ids.code.onkeydown({key:"Escape"});assert.equal(ids.code.value,presets[0][1]);
    ids.code.value=presets[4][1];await ids.copy.onclick();
    assert.equal(copied,presets[4][1]);assert.match(ids.distance.textContent,/同岸/);
    context.navigator.clipboard=null;await ids.copy.onclick();
    assert.equal(ids.code.selected,presets[4][1]);assert.match(ids.status.textContent,/已选中开局码/);
    assert.ok(shapes>1000);
    console.log("Handbook handlers OK: 60 distances, 18 recommendations, 2 firing areas, drag/touch/keys, 4 styles, rules, simulated copy/fallback, 7 models, 12 photos, 7 time marks.");
})().catch(e=>{console.error(e);process.exitCode=1});
