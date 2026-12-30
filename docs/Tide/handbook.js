(()=>{
"use strict";
const $=id=>document.getElementById(id);
const field=window.TideAtlas;
const {read,code,hint,locate,harbours,threat,opponent,matches,distance2,presets,zones,voyages}=window.TidePlot;
let guns=null;
let match=read(presets[0][1]),oil=0,side=0,tip=-1,forcePads=false,preview=null;
const canvas=$("atlas"),ctx=canvas.getContext("2d");
const aqua="#86f6ff",red="#ff8d74",gold="#ffbc4f",white="#e3f1e9",night="#061723";
const xy=([x,z])=>[700+4*x,560-4*z];
const fmt=i=>String(i+1).padStart(2,"0");
const dir=([x,z])=> (x<0?"西":"东")+Math.abs(x)+"  "+(z<0?"南":"北")+Math.abs(z);
const active=id=>$(id).getAttribute("aria-pressed")==="true";
function picked(button,on){button.setAttribute("aria-pressed",String(on))}
function say(message,bad=false){
    $("status").textContent=message;
    $("status").classList.toggle("bad",bad);
}
function addOption(node,name,value){node.add(new Option(name,value))}
["合成部队","装甲突击","机动侦察","资源先行"].forEach((s,i)=>{
    addOption($("force"),s,i+1);addOption($("rival"),s,i+1);
});
for(let i=1;i<=8;i++)addOption($("wings"),"",i);
field.oil.forEach((p,i)=>addOption($("field"),fmt(i)+" 号油田",i));
const names=["","摧毁对方指挥部。抢油支撑生产，或把装甲送到对岸。","占领中继塔，率先得到 360 分。舰艇不能单独占塔。","指挥部和矿车起步。先修电站和熔炼厂，再从岸边下水。","守住指挥部五分钟。两队陆军配合舰艇拦截八波攻势。","先交付 40 批原油且领先，或摧毁对方指挥部。缺电停产。"];
function outline(path,color,width,dashes=[]){
    ctx.save();ctx.lineJoin="round";ctx.lineCap="round";ctx.beginPath();
    path.forEach((p,i)=>i===0?ctx.moveTo(...xy(p)):ctx.lineTo(...xy(p)));
    ctx.strokeStyle=color;ctx.lineWidth=width;ctx.setLineDash(dashes);ctx.stroke();ctx.restore();
}
function disc(x,y,r,fill,line=null,w=1){
    ctx.beginPath();ctx.arc(x,y,r,0,Math.PI*2);ctx.fillStyle=fill;ctx.fill();
    if(line){ctx.lineWidth=w;ctx.strokeStyle=line;ctx.stroke();}
}
function label(x,y,text,fill=white,size=22){
    ctx.font="bold "+size+"px Menlo,monospace";
    ctx.textAlign="center";ctx.textBaseline="middle";
    ctx.lineJoin="round";ctx.strokeStyle=night;ctx.lineWidth=6;
    ctx.strokeText(text,x,y);ctx.fillStyle=fill;ctx.fillText(text,x,y);
}
function diamond(pt,size,fill,inside=night){
    ctx.save();ctx.translate(...xy(pt));ctx.rotate(Math.PI/4);
    const square=(r,tint)=>{ctx.fillStyle=tint;ctx.fillRect(-r,-r,r*2,r*2)};
    square(size+3,night);square(size,fill);square(size*.65,inside);square(size*.31,fill);ctx.restore();
}
function drop(pt,index,focus){
    const [x,y]=xy(pt);
    if(focus){disc(x,y,27,"#efad3739",gold,2);disc(x,y,34,"transparent","#fbd284aa",1.5);}
    disc(x,y,focus?19:15,night,gold,4);
    ctx.save();ctx.translate(x,y);ctx.fillStyle=gold;
    ctx.beginPath();ctx.moveTo(0,-10);ctx.bezierCurveTo(2,-6,7,0,7,3);ctx.arc(0,3,7,0,Math.PI);ctx.lineTo(0,-10);ctx.fill();
    ctx.restore();
    label(x,y+32,fmt(index),focus?"#ffe69d":gold,21);
}
function route(origin,goal,tint,dashed){
    const course=[origin.slice(2,4),...origin[4][goal][1]];
    outline(course,"#03141fb0",10);
    outline(course,tint,5,dashed?[14,11]:[]);
}
function seaSurface(){
    for(let x=-150;x<=150;x+=25)outline([[x,140],[x,-140]],"#9ac2cf24",1.2);
    for(let z=-125;z<=125;z+=25)outline([[-175,z],[175,z]],"#9ac2cf24",1.2);
    for(let x=-150;x<=150;x+=50)for(let z=-100;z<=100;z+=50){
        const [u,v]=xy([x,z]);
        ctx.fillStyle="#bddee54a";ctx.fillRect(u-5,v,11,1);ctx.fillRect(u,v-5,1,11);
    }
    ctx.fillStyle="#bbd6dc";ctx.beginPath();ctx.moveTo(49,31);ctx.lineTo(61,71);
    ctx.lineTo(49,63);ctx.lineTo(37,71);ctx.closePath();ctx.fill();label(49,96,"N",white,22);
    const x=64,y=1069;ctx.fillStyle="#ddf1ee";ctx.fillRect(x,y,100,4);
    [0,50,100].forEach(a=>ctx.fillRect(x+a,y-6,3,11));
    label(x+48,y-20,"25 m",white,21);
}
function extras(){
    if(forcePads||active("lots")){
        const style=$("style").selectedIndex;
        field.sites.forEach((p,i)=>{
            if(side&&!matches(match.a,i,style))return;
            const [x,y]=xy(p);ctx.fillStyle=side?"#ff806999":"#7effd995";ctx.fillRect(x-2,y-2,4,4);
        });
    }
    if(active("coasts")){
        for(const [x,z] of field.beaches){ctx.fillStyle="#fff1b0c7";ctx.fillRect(698+4*x,558-4*z,4,4);}
        for(const [x,z] of field.pads){ctx.fillStyle="#4de9e6cc";ctx.fillRect(698+4*x,558-4*z,5,5);}
    }
    if(active("resource")){
        field.mines.forEach((p,i)=>{diamond(p,i>=12?13:10,gold);label(...xy([p[0],p[1]-7]),fmt(i+2),gold,18)});
        [match.a,match.b].forEach((id,i)=>diamond(field.sites[id].slice(4),10,i?red:aqua));
    }
    field.relays.forEach((p,i)=>{
        if(match.rule!==2&&i>0)return;
        const [x,y]=xy(p);
        ctx.save();ctx.translate(x,y);ctx.fillStyle=night;ctx.strokeStyle=white;ctx.lineWidth=3;
        ctx.beginPath();ctx.moveTo(0,-15);ctx.lineTo(-14,12);ctx.lineTo(14,12);ctx.closePath();ctx.fill();ctx.stroke();
        if(match.rule===2)label(0,28,"ABC"[i],white,23);
        ctx.restore();
    });
    field.gates.forEach(([x,z,w])=>{
        if(w!==0)return;
        const [a,b]=xy([x,z]);ctx.save();ctx.translate(a,b);ctx.rotate(-.54);
        for(let y=-8;y<=8;y+=8){
            ctx.fillStyle="#071e27";ctx.fillRect(-17,y-2,34,7);
            ctx.fillStyle="#b2f1ed";ctx.fillRect(-16,y,32,3);
        }
        ctx.restore();
    });
}
function markRange(range){
    for(const [x,z,n] of range.area){
        ctx.fillStyle=(z&3)?"#ff802b96":"#ff802be0";
        ctx.fillRect(698+4*x,558-4*z,n*4,4);
    }
    const tint=range.canHit?gold:"#96db91",home=field.sites[range.side?match.b:match.a];
    outline([home,range.near],night,8);
    outline([home,range.near],tint,4);
    disc(...xy(range.near),10,night,tint,3);
    disc(...xy(range.near),4,tint);
}
function paint(){
    const index=tip<0?oil:tip;
    const docks=harbours(match);
    ctx.clearRect(0,0,1400,1120);
    seaSurface();extras();
    if(guns)markRange(guns);
    else {route(docks[1],index,red,true);route(docks[0],index,aqua,false);}
    hint.forEach((j,i)=>{
        if(distance2(field.sites[j],field.sites[match.a])<12**2||distance2(field.sites[j],field.sites[match.b])<12**2)return;
        const [x,y]=xy(field.sites[j]);disc(x,y,16,"#102128ba","#a8c4c5aa",1);label(x,y,i+1,"#c7dbdb",20);
    });
    docks.forEach((p,i)=>{
        const shade=i?red:aqua;
        const home=field.sites[i?match.b:match.a];
        outline([home,p,p.slice(2,4)],shade,2.7,[4,7]);
        const [x,y]=xy(p);
        ctx.fillStyle=night;ctx.fillRect(x-16,y-16,32,32);ctx.strokeStyle=shade;ctx.lineWidth=4;
        ctx.strokeRect(x-12,y-12,24,24);
        ctx.fillStyle=shade;ctx.fillRect(x-4,y-4,8,8);
        const [hx,hy]=xy(home);
        disc(hx,hy,36,i?"#ed775a33":"#4cdde730",shade,2);diamond(home,17,shade);
        label(hx,hy+52,i?"对手":"我方",shade,24);
    });
    field.oil.forEach((p,i)=>drop(p,i,!guns&&index===i));
    if(preview)disc(...xy(preview),22,"#e2f5fa20","#e8f4f6a0",2);
    const a=docks[0][4][index][0],b=docks[1][4][index][0],delta=Math.abs(a-b);
    $("lenA").textContent="我方 "+a+" m";$("lenB").textContent="对手 "+b+" m";
    $("edge").textContent=delta<=3?"势均力敌":(a<b?"我方":"对手")+"近 "+delta+" 米";
    $("field").value=index;
    for(const b of courseButtons)picked(b,Number(b.dataset.field)===index);
    const preset=presets.find(p=>p[1]===code(match)&&p[2]===index);
    $("tactic").textContent=guns?(guns.canHit?"橙区内的镇海炮舰有视野即可炮击这座指挥部。可用鱼雷艇绕后、在河口设置浮式炮台。":"这座指挥部在 23 米舰炮射程外。可用登陆艇绕开桥头，在后方卸下部队。"):active("coasts")?"青色沿岸线为可建船坞的水域，淡金色标出登陆滩头。实际位置须留出船只通道。":preset?preset[3]:voyages[index];
}
const courseButtons=Array.from(document.querySelectorAll("[data-course]"));
function recommend(){
    const [first,second]=harbours(match);
    const pairs=field.oil.map((_,i)=>[first[4][i][0],second[4][i][0],i]);
    const scores=[(a,b)=>a,(a,b)=>Math.abs(a-b),(a,b)=>a-b];
    for(const b of courseButtons){
        const cost=scores[+b.dataset.course];
        const [a,d,i]=pairs.slice().sort((p,q)=>cost(...p)-cost(...q)||p[0]-q[0])[0];
        b.dataset.field=i;
        b.querySelector("b").textContent=fmt(i);
        b.title=fmt(i)+" 号油田 · 我方 "+a+" 米，对手 "+d+" 米";
        b.onclick=()=>{tip=-1;oil=i;paint()};
    }
}
const planButtons=presets.map(([name,_,__,story],i)=>{
    const b=document.createElement("button");b.textContent=name;b.title=story;
    b.onclick=()=>deploy(i);$("presets").append(b);return b;
});
const instruction="在游戏主菜单按 F8，进入海陆部署页后用 Ctrl + V 或 ⌘ + V 载入。";
function choose(i){
    side=i;
    document.querySelectorAll("[data-side]").forEach(b=>picked(b,Number(b.dataset.side)===side));
    paint();
}
function deploy(i){
    match=read(presets[i][1]);oil=presets[i][2];tip=-1;
    choose(0);refresh();
}
function groundCount(n,kit){return n*10-(kit===4?2:0)}
function displayForces(){
    const frontier=match.rule===3,siege=match.rule===4;
    $("wings").disabled=frontier||siege;
    $("force").disabled=$("rival").disabled=frontier;
    for(const key of ["level","force","rule","rival","wings"])$(key).value=match[key];
    $("force").options[0].text=frontier?"拓荒":"合成部队";
    for(let i=1;i<=8;i++){
        const n=siege?2:i,first=groundCount(n,match.force),second=groundCount(n,match.rival||match.force);
        $("wings").options[i-1].text=frontier?"指挥部 + 矿车":n+" 队 · "+(first===second?first+" 陆军":first+" 对 "+second);
    }
    $("goal").textContent=names[match.rule];
}
function refresh(note=instruction){
    guns=null;
    const current=code(match),sites=field.sites,pa=sites[match.a],pb=sites[match.b];
    $("a").textContent=zones[pa[2]]+" · "+pa[0]+", "+pa[1];
    $("b").textContent=zones[pb[2]]+" · "+pb[0]+", "+pb[1];
    $("distance").textContent=(pa[2]===pb[2]?"同岸":"异岸")+"  /  直线 "+Math.round(Math.sqrt(distance2(pa,pb)))+" 米";
    $("code").value=current;
    planButtons.forEach((b,i)=>picked(b,current===presets[i][1]));
    displayForces();recommend();paint();say(note);
}
function swap(){
    [match.a,match.b]=[match.b,match.a];
    refresh("已交换两座基地，编成保持不变。"+instruction);
}
function reroll(){
    const count=opponent(match,$("style").selectedIndex);
    if(count)refresh("可替换的对手位置有 "+count.toLocaleString("zh-CN")+" 处。"+instruction);
    else say("这块陆地没有满足条件的位置，请换一个相对位置或移动我方基地。",true);
}
function applyCode(){
    const loaded=read($("code").value);
    if(!loaded){
        say("无法载入。请检查 T51 开局码、可部署坐标、76 米间距和规则设定。",true);
        return false;
    }
    match=loaded;const preset=presets.find(p=>p[1]===code(match));if(preset)oil=preset[2];
    tip=-1;refresh("已还原双方位置和规则。"+instruction);return true;
}
async function copyCode(){
    if($("code").value!==code(match)&&!applyCode())return;
    const text=code(match);
    let ok=false;
    try{
        await navigator.clipboard.writeText(text);ok=true;
    }catch{
        $("code").select();
        try{ok=document.execCommand("copy")}catch{}
    }
    if(text===code(match))say(ok?"已复制。"+instruction:"已选中开局码。按 Ctrl + C 或 ⌘ + C 复制，回到游戏粘贴。");
}
$("style").onchange=()=>{
    choose(1);picked($("lots"),true);paint();
    const count=field.sites.filter((_,i)=>matches(match.a,i,$("style").selectedIndex)).length;
    say(count?"红区标出 "+count.toLocaleString("zh-CN")+" 个候选位置。点换对手重新选择，手动选址不限。":"当前没有合适的对手位置，请切换条件。",!count);
};
$("swap").onclick=swap;$("reroll").onclick=reroll;
$("apply").onclick=applyCode;$("copy").onclick=copyCode;
$("code").onkeydown=e=>{if(e.key==="Enter")applyCode();if(e.key==="Escape")refresh()};
$("code").oninput=()=>say("按回车或点载入，即可将开局码应用到海图。");
$("example").onclick=()=>{deploy(0);location.hash="chart";$("chart").scrollIntoView()};
document.querySelectorAll("[data-side]").forEach(b=>b.onclick=()=>choose(+b.dataset.side));
for(const key of ["lots","coasts","resource"])$(key).onclick=()=>{
    picked($(key),!active(key));paint();
};
for(const key of ["level","force","rival","wings","rule"])$(key).onchange=e=>{
    match[key]=+e.target.value;
    if(match.rule===3){match.force=1;match.rival=0;}
    if(match.rule===3||match.rule===4)match.wings=1;
    refresh();
};
$("field").onchange=e=>{oil=+e.target.value;tip=-1;paint()};
const hover=$("hover");
let drag=null;
const toMap=(e,r)=>[(e.clientX-r.left)*350/r.width-175,140-(e.clientY-r.top)*280/r.height];
function wellAt(p,r,touch=false){
    const radius=Math.min(12,Math.max(5.8,(touch?14:9)*350/r.width));
    return field.oil.findIndex(pt=>distance2(pt,p)<=radius**2);
}
function site(s,p){
    const other=s?"a":"b",last=match[other];locate(match,s,p);
    refresh(last!==match[other]?"已将"+(s?"我方":"对手")+"移至最近的可用地点，保留 76 米间距。":instruction);
}
function hide(){
    tip=-1;guns=null;preview=null;forcePads=false;hover.hidden=true;paint();
}
canvas.addEventListener("contextmenu",e=>e.preventDefault());
canvas.addEventListener("pointerdown",e=>{
    if(!e.isPrimary||![0,2].includes(e.button))return;
    e.preventDefault();canvas.focus({preventScroll:true});
    const rect=canvas.getBoundingClientRect(),p=toMap(e,rect),i=wellAt(p,rect,e.pointerType==="touch");
    hide();
    if(i>=0&&!e.button){oil=i;paint();return}
    drag={pointer:e.pointerId,side:e.button===2?1:side};
    canvas.setPointerCapture(e.pointerId);
    site(drag.side,p);
});
canvas.addEventListener("pointermove",e=>{
    if(!e.isPrimary)return;
    const r=canvas.getBoundingClientRect(),p=toMap(e,r);
    if(drag&&drag.pointer===e.pointerId){site(drag.side,p);return}
    if(e.pointerType==="touch")return;
    tip=wellAt(p,r);
    const hq=tip<0?[match.a,match.b].findIndex(id=>distance2(field.sites[id],p)<=49):-1;
    if(hq>=0){
        if(!guns||guns.side!==hq)guns={...threat(match,hq),side:hq};
        preview=null;
        hover.textContent=(hq?"对手":"我方")+"外缘距航道 "+guns.edge.toFixed(1)+" 米 · "+(guns.canHit?"橙区可炮击":"舰炮射程外");
    }else{
        guns=null;
        const point=tip<0?field.sites[window.TidePlot.nearest(p)]:field.oil[tip];
        preview=tip<0?point:null;
        hover.textContent=tip<0?(side?"对手":"我方")+" · "+zones[point[2]]+"  "+dir(point):fmt(tip)+" 号油田 · 点击锁定";
    }
    hover.hidden=false;
    const gap=hover.offsetWidth/2+3;
    hover.style.left=Math.min(Math.max(gap,e.clientX-r.left),r.width-gap)+"px";
    hover.style.top=(e.clientY-r.top<50?e.clientY-r.top+50:e.clientY-r.top-14)+"px";
    paint();
});
for(const name of ["pointerup","pointercancel","lostpointercapture"])canvas.addEventListener(name,e=>{
    if(drag&&drag.pointer===e.pointerId){drag=null;hide()}
});
canvas.addEventListener("pointerleave",()=>{if(!drag)hide()});
canvas.onblur=hide;
canvas.onkeydown=e=>{
    if(e.ctrlKey||e.metaKey)return;
    if(e.key==="Alt"){forcePads=true;paint();return}
    const m=/^(?:Digit|Numpad)(\d)$/.exec(e.code);
    if(!m)return;
    e.preventDefault();hide();
    const n=+m[1];
    if(n===0)swap();
    else if(n===9)reroll();
    else site(e.shiftKey?1:side,field.sites[hint[n-1]]);
};
canvas.onkeyup=e=>{if(e.key==="Alt"){forcePads=false;paint()}};
refresh();
const fleet=[
    ["Monitor","炮舰","镇海炮舰","940 资金 · 575 耐久 · 射程 23 米","先建脉冲雷达。让巡逻艇探明岸防，把炮舰停在浮炮射程外轰击。敌人出动鱼雷艇时立即后撤。"],
    ["Cutter","巡逻艇","燕鸥巡逻艇","330 资金 · 254 耐久 · 航速 9.1 米/秒","用最快的艇先抢油田，再沿岸侦察。机炮对步兵和鱼雷艇威胁大，可贴近护送登陆艇。"],
    ["Torpedo","鱼雷艇","箭鲨鱼雷艇","470 资金 · 208 耐久 · 射程 15.4 米","专攻舰艇与海上设施。从支流突袭炮舰或登陆艇，避开巡逻艇。鱼雷无法攻击岸上目标。"],
    ["Ferry","登陆艇","海象登陆艇","420 资金 · 460 耐久 · 8 格舱位","没有舰炮。开局载有一辆坦克、三名步兵和两名反装甲兵。右击陆地抢滩，或按 Alt + O 派艇去远岸建坞。"],
    ["Shipyard","船坞","潮门船坞","760 资金 · 1,200 耐久 · 用电 20","在主基地、分矿、哨站同岸或登陆艇附近建造。完工后可在同岸 26 米内向陆地扩建。选中船坞按 Alt + R，给它设置独立集结点。"],
    ["Derrick","采油台","海上采油台","650 资金 · 730 耐久 · 用电 10","右击派舰，抵达油田 13 米内自动开工。手动放置需要舰艇在 14 米内。每 5 秒交付 1 批原油，获得 90 资金。缺电会暂停交付，失去采油台仍保留已得分数。"],
    ["Battery","浮式炮台","浮式炮台","520 资金 · 710 耐久 · 用电 20","射程 19 米，守护船坞和近岸油田。选能覆盖河口的岸段布防，同时给舰艇留出下水通道。只打水面目标，缺电停火。"]
];
function viewUnit(i){
    const [stem,_,name,data,use]=fleet[i];
    $("model").src=stem+".jpg";$("model").alt=name;
    const heading=document.createElement("h3"),details=document.createElement("small"),p=document.createElement("p");
    heading.textContent=name;details.textContent=data;p.textContent=use;
    $("spec").replaceChildren(heading,details,p);
    Array.from($("roster").children).forEach((b,j)=>picked(b,i===j));
}
fleet.forEach((item,i)=>{
    const b=document.createElement("button");b.textContent=item[1];b.onclick=()=>viewUnit(i);$("roster").append(b);
});
viewUnit(0);
const gallery=[
    ["Petroleum","部署双方基地，选择油田争夺"],
    ["Exposure","近岸夹击。橙色水域在舰炮射程内，侦察后才能开火"],
    ["Inland","北岭内陆。最近的航道也超出舰炮射程，适合派兵登陆"],
    ["OilCourse","悬停 02 号油田，比较北河口两支舰队的航程"],
    ["OilOpening","西岬的合成部队和开局舰队"],
    ["FirstOil","海战演练，左击金色菱形派舰采油"],
    ["Launching","在船坞为第二个油田增造巡逻艇"],
    ["Expedition","预览远征泊位、下水方向和同岸扩建范围"],
    ["OilPlatform","西北海湾的 01 号采油台"],
    ["Crossing","桥面行军，桥下通航"],
    ["Beachhead","在北岭建港并卸下坦克和步兵"],
    ["OilResult","标准难度下以 40 比 37 拿下油田争夺"]
];
for(const [stem,caption] of gallery){
    const figure=document.createElement("figure"),img=document.createElement("img"),
          button=document.createElement("button"),label=document.createElement("figcaption");
    button.className="zoom";button.setAttribute("aria-label","放大图片，"+caption);
    img.loading="lazy";img.alt=caption;img.src=stem+".jpg";label.textContent=caption;
    button.append(img);figure.append(button,label);$("gallery").append(figure);
}
const dialog=$("lightbox");
document.querySelectorAll("button.zoom").forEach(button=>{
    button.onclick=()=>{
        const src=button.querySelector("img"),dst=dialog.querySelector("img");
        dst.src=src.src;dst.alt=src.alt;dialog.querySelector("p").textContent=src.alt;
        dialog.showModal();
    };
});
dialog.addEventListener("click",e=>{if(e.target===dialog||e.target.closest("button"))dialog.close()});
const video=document.querySelector("video"),chapters=Array.from(document.querySelectorAll("[data-time]"));
function highlight(){
    const t=video.currentTime;
    chapters.forEach((button,i)=>{
        const mark=t>=Number(button.dataset.time)&&(i===chapters.length-1||t<Number(chapters[i+1].dataset.time));
        button.classList.toggle("current",mark);
        if(mark)button.setAttribute("aria-current","true");else button.removeAttribute("aria-current");
    });
}
for(const button of chapters)button.onclick=()=>{
    video.currentTime=Number(button.dataset.time);
    video.play().catch(()=>video.focus());
};
video.addEventListener("timeupdate",highlight);highlight();
})();
