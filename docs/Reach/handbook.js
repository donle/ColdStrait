'use strict';
// Offline planning on the public one-metre survey. Nothing is transmitted.
// Lots and the legality bit come from the actual Unity data. March distances
// here are indicative and never dictate the squad's runtime route.
(() => {
const $ = id => document.getElementById(id);
const all = sel => Array.from(document.querySelectorAll(sel));
function el(tag, text, parent) {
  const child = document.createElement(tag);
  child.textContent = text;
  if (parent) parent.appendChild(child);
  return child;
}
const {X,Z,hints,veins,towers,gates,separation,passes,cells,lots} = window.tidalReach;
const W=2*X+1,H=2*Z+1,N=W*H;
const id = ([x,z]) => x+X+W*(z+Z), pos = i => [i%W-X,Math.floor(i/W)-Z];
const ds = (a,b) => (a[0]-b[0])**2 + (a[1]-b[1])**2;
const dist = (a,b) => Math.sqrt(ds(a,b));
const metres = v => Math.round(v)+' 米';
const region = ['河口','西岬','北岭','南湾'];
const bytes = text => Uint8Array.from(atob(text),c=>c.charCodeAt(0));
function inflate(text) {
  const src=bytes(text), out=new Uint8Array(N);
  let cursor=0;
  for(let i=0;i<src.length;i+=2) {
    out.fill(src[i+1],cursor,cursor+src[i]);
    cursor+=src[i];
  }
  if(cursor!==N) throw Error('Incomplete map');
  return out;
}
const terrain=inflate(cells), crossing=inflate(passes), offsets=new Int8Array(bytes(lots).buffer);
const sites=[],index=new Int32Array(N).fill(-1);
for(let i=0;i<N;i++) if(terrain[i]&64){index[i]=sites.length*10;sites.push(pos(i));}
if(sites.length*10!==offsets.length) throw Error('Invalid landing slots');
function lot(p,n) {
  const offset=index[id(p)]+2*n;
  return [p[0]+offsets[offset],p[1]+offsets[offset+1]];
}
function legal([x,z]){return Number.isInteger(x)&&Number.isInteger(z)&&Math.abs(x)<=X&&Math.abs(z)<=Z&&index[id([x,z])]>=0;}
const bank = p => (terrain[id(p)]>>3)&3;
const addressing = p => region[bank(p)]+'  '+(p[0]<0?'西':'东')+String(Math.abs(p[0])).padStart(3,'0')+'  '+(p[1]<0?'南':'北')+String(Math.abs(p[1])).padStart(3,'0');
const width = n => '0'.concat(n).slice(-2);
const passName = n => (gates[n-1][2]?'钢桥 ':'浅滩 ')+width(n);
const nearest = (p,list,other) => {
  let found=null, best=Infinity;
  for(const s of list) {
    const cost=ds(s,p);
    if(cost>=best||other&&ds(s,other)<separation**2)continue;
    best=cost;found=s;
  }
  return found;
};
let pads=[hints[2],hints[7]], side=0,posts=[],outlying=[],overlay,preview,reticle;
let drag=null, baseRoute=[], via=0, dirty=false;
const chart=$('surface'),draw=chart.getContext('2d');
const controls=['rule','level','size','force','enemy'].map($);
const [rule,level,size,force,enemy]=controls;
const names=['合成部队','装甲突击','机动侦察','资源先行'];
const modes=['摧毁敌军指挥部','三塔先到 360 分，或摧毁敌军指挥部','由指挥部和一辆矿车起步，摧毁敌军指挥部','守住指挥部 5 分钟'];
for(let i=1;i<=8;i++)el('option',i+' 队',size);
el('option','跟随我方',enemy);
for(const name of names){el('option',name,force);el('option',name,enemy);}
el('option','自动择路',$('via'));
gates.forEach((g,i)=>el('option',passName(i+1),$('via')));
const presets=[
 'R41/-22,84/-45,-94/2244',
 'R41/-122,76/-109,-5/12832',
 'R41/113,78/10,-52/3211',
 'R41/-122,76/84,-64/1281',
 'R41/124,-23/-22,84/4112',
 'R41/0,-115/0,125/2243',
 'R41/-122,-67/-122,90/3211',
 'R41/72,-5/72,71/12132'
];
function read(text) {
  if(text.length>48)return false;
  const match=/^R41\/([+-]?\d+),([+-]?\d+)\/([+-]?\d+),([+-]?\d+)\/([1-4])([1-3])([1-8])([1-4])([1-4]?)$/.exec(text.trim());
  if(!match)return false;
  const [x,y,u,v,m,l,n,f,r]=match.slice(1).map(Number);
  const a=[x,y],b=[u,v];
  if(!legal(a)||!legal(b)||ds(a,b)<separation**2||m>2&&n!==1||m===3&&(f!==1||r))return false;
  pads=[a,b];
  [m-1,l-1,n-1,f-1,r].forEach((k,i)=>controls[i].selectedIndex=k);
  $('via').selectedIndex=via=0;
  reset();
  return true;
}
function encode() {
  const [m,l,n,f,r]=controls.map(s=>s.selectedIndex);
  return 'R41/'+pads[0].join(',')+'/'+pads[1].join(',')+'/'+[m+1,l+1,m>1?1:n+1,m===2?1:f+1,m===2||!r?'':r].join('');
}
function status(t){$('status').textContent=t;}
function reset(){
  posts=[];outlying=[];preview=null;reticle=null;
  compare.selectedIndex=0;
  refresh();
}
function choose(p,n) {
  let shifted=false;
  if(n===2){
    if(posts.length===4){status('已有四处规划，可先撤销。');return;}
    const q=nearest(p,outlying);
    if(!q||ds(p,q)>16**2){status('附近没有合适的空地。');return;}
    posts.push(q);outlying=[];status('已标注前哨 '+posts.length+'，进游戏后派部队前往。');
  }else{
    const base=nearest(p,sites);
    if(!base||ds(base,pads[n])===0)return;
    pads[n]=base;
    if(ds(pads[0],pads[1])<separation**2) {
      pads[1-n]=nearest(pads[1-n],sites,base);shifted=true;
    }
    posts=[];outlying=[];status(shifted?(n?'我方':'对手')+'已自动移开，保持至少 76 米。':'');
  }
  preview=null;refresh();
}
function suitable(a,b,filter) {
  const d=ds(a,b);
  if(d<separation**2)return false;
  if(filter===1)return bank(a)===bank(b)&&d<=137**2;
  if(filter===2)return bank(a)!==bank(b)&&d<=165**2;
  return filter!==3||d>=238**2;
}
function rivals() {
  const bucket=$('draw').selectedIndex;
  return sites.filter(p=>suitable(pads[0],p,bucket));
}
function countNote(n) {
  return n?'共 '+n.toLocaleString('en-US')+' 个对手落点。':'当前位置没有符合条件的对手落点，可切换条件或重选双方。';
}
function roll(fixed) {
  const bucket=$('draw').selectedIndex;
  const pick=list=>list[Math.floor(Math.random()*list.length)];
  if(fixed) {
    const all=rivals(),other=all.filter(p=>ds(p,pads[1])>0);
    if(!other.length){
      status(all.length?'当前对手已经在唯一符合条件的落点。':countNote(0));return;
    }
    pads=[pads[0],pick(other)];
    reset();status('已保留我方基地。'+countNote(all.length));return;
  }
  for(let k=0;k<4000;k++){
    const a=pick(sites),b=pick(sites);
    if(!suitable(a,b,bucket)||!ds(a,pads[0])&&!ds(b,pads[1]))continue;
    pads=[a,b];reset();status('已按「'+$('draw').selectedOptions[0].text+'」重选。');return;
  }
  status('未找到符合距离的组合。试试重选双方。');
}

// Candidate relay footprints use the terrain capacity and public clearances.
// Live obstruction, enemies and production lanes are checked in-game.
function campSites(){
  if(outlying.length)return outlying;
  const blocked=veins.map(p=>[p,6**2]);
  for(const t of towers.slice(0,rule.selectedIndex===1?3:1))blocked.push([t,8.59**2]);
  for(const b of pads){
    blocked.push([b,7.06**2],[lot(b,1),6**2]);
    if(rule.selectedIndex!==2)for(const [k,r] of [[0,3.43],[2,3.61],[3,2.62],[4,2.5]])
      blocked.push([lot(b,k),(r+3.28)**2]);
  }
  for(const c of posts)blocked.push([c,6**2]);
  scan:for(let i=0;i<N;i++){
    if(!(terrain[i]&32))continue;
    const p=pos(i);
    for(const [q,gap] of blocked)if(ds(p,q)<gap)continue scan;
    outlying.push(p);
  }
  return outlying;
}
// Same metre-grid path and simplification as the F7 deployment chart.
const marching=window.makeReachRoutes(window.tidalReach,terrain,crossing);
function path(a,b){return marching.path(a,b,rule.selectedIndex===1);}
const compare=$('compare');
let targets=[],focus=null,outline=null;
const spread=$('spread');
let rankBy='near',listTimer=0;
function estimate(item) {
  if(item.approaches)return item.approaches;
  const routes=pads.map(base=>path(base,item.point));
  if(routes.some(r=>!r.length))return null;
  const [a,b]=routes.map(marching.length);
  const delta=b-a;
  const lead=Math.abs(delta)<=3?'路程接近':(delta>0?'我方':'对手')+'近 '+metres(Math.abs(delta));
  return item.approaches={routes,a,b,delta,lead,text:item.name+'　我方 '+metres(a)+'　对手 '+metres(b)+'　'+lead};
}
function rankTargets() {
  clearTimeout(listTimer);
  if(!spread.open)return;
  const important=$('strategic').checked;
  const rows=[];
  for(let i=2;i<targets.length;i++){
    if(important&&i<14)continue;
    const item=targets[i],travel=estimate(item);
    if(!travel)continue;
    const {a,b,delta,lead}=travel;
    const score=rankBy==='near'?a:rankBy==='lead'?-delta:Math.abs(delta);
    rows.push({item,index:i+1,a,b,delta,lead,score});
  }
  rows.sort((x,y)=>x.score-y.score||x.a-y.a||x.index-y.index);
  const longest=Math.max(1,...rows.flatMap(r=>[r.a,r.b]));
  const container=$('distances');
  container.replaceChildren();
  for(const {item,index,a,b,delta,lead} of rows){
    const row=el('button','',container);
    row.setAttribute('aria-label',item.approaches.text);
    row.setAttribute('aria-pressed',String(compare.selectedIndex===index));
    row.dataset.target=index;
    const label=el('span',item.name,row);
    if(item.post)label.className='mint';
    else if(!item.tower&&index>=15)label.className='amber';
    const bars=el('span','',row),numbers=el('span','',row);
    bars.className='bars';numbers.className='numbers';
    for(const v of [a,b]){
      const bar=el('span','',bars);bar.className='bar';
      el('i','',bar).style.width=(100*v/longest)+'%';
      el('span',metres(v),numbers).className=bar===bars.firstChild?'blue':'red';
    }
    el('span',lead,row).className='leadText '+(Math.abs(delta)<=3?'muted':delta>0?'blue':'red');
    row.onclick=()=>{
      compare.selectedIndex=index;reticle=preview=null;
      comparePaths(null,true);markChoice();
      chart.focus({preventScroll:true});
      chart.scrollIntoView({block:'center',behavior:'instant'});
    };
  }
}
function markChoice(){
  for(const row of all('#distances button'))row.setAttribute('aria-pressed',String(+row.dataset.target===compare.selectedIndex));
}
function requestRanking(){
  clearTimeout(listTimer);
  if(spread.open){
    $('distances').replaceChildren();
    listTimer=setTimeout(rankTargets,100);
  }
}
spread.ontoggle=rankTargets;
$('strategic').onchange=rankTargets;
for(const key of all('[data-rank]'))key.onclick=()=>{
  rankBy=key.dataset.rank;
  for(const k of all('[data-rank]'))k.setAttribute('aria-pressed',String(k===key));
  rankTargets();
};
const idleHint='悬停矿点或中继塔，看双方沿地形行军的路程。';
function updateTargets(){
  const total=rule.selectedIndex===1?3:1;
  const selected=compare.selectedIndex;
  targets=pads.map((point,i)=>({point,name:i?'对手主矿':'我方主矿'}));
  targets.forEach((item,i)=>item.point=lot(pads[i],1));
  veins.forEach((point,i)=>targets.push({point,name:width(i+3)+(i>=12?' 号富矿':' 号矿脉')}));
  towers.slice(0,total).forEach((point,i)=>targets.push({point,tower:true,name:total===1?'中继塔':'中继塔 '+('ABC'[i])}));
  posts.forEach((point,i)=>targets.push({point,post:true,name:'规划前哨 '+(i+1)}));
  if(compare.options.length!==targets.length+1){
    compare.replaceChildren(el('option','两座基地'));
    targets.forEach(item=>el('option',item.name,compare));
    compare.selectedIndex=selected>0&&selected<=targets.length?selected:0;
  }
  comparePaths(null,true);requestRanking();
}
function comparePaths(item,force=false){
  item=item||targets[compare.selectedIndex-1]||null;
  if(!force&&item===focus)return;
  focus=item;
  $('via').disabled=!!focus;$('pathNote').hidden=!!focus;
  outline=focus?estimate(item):null;
  $('race').textContent=outline?outline.text:focus?'此处无法估计行军路线。':idleHint;
  if(outline)$('inspector').textContent=outline.text;
  else if(!reticle)$('inspector').textContent=side===2?'点击平地标记候选前哨，右击放置对手。':'左键或拖动选址，右键部署对手。悬停矿点或塔看行军路程。';
  schedule();
}
function refresh(){
  const m=rule.selectedIndex, l=level.selectedIndex;
  const own=m===2?0:force.selectedIndex, rival=m===2?0:enemy.selectedIndex;
  const base=m===2?0:m===3?20:10*(size.selectedIndex+1);
  size.disabled=m>=2;force.disabled=enemy.disabled=m===2;
  if(m===2){force.selectedIndex=enemy.selectedIndex=0;}
  if(m>1)size.selectedIndex=m===3?1:0;
  size.options[0].text=m===2?'仅基地与矿车':'1 队';
  $('homePos').textContent='我方　'+addressing(pads[0]);
  $('awayPos').textContent='对手　'+addressing(pads[1]);
  const cash=[5150,5350,4100,7050][m]+(l===0?1800:0)+(own===3?600:0);
  const number=(f)=>base-(f===3?2:0);
  const summary=m===2?'每方 1 辆矿车':'兵力 '+number(own)+' 对 '+number(rival?rival-1:own)+'　我方 '+(own===3?2:1)+' 辆矿车';
  $('brief').replaceChildren(el('strong',summary+'　资金 '+cash.toLocaleString('en-US')));
  $('brief').append(modes[m]+'。'+(m===2?'先造熔炼厂，再建电站和兵营。':[
    '步兵随装甲部队推进，分队掩护矿区。','每队四辆坦克，沿宽桥展开。','优先抢占前沿渡口，再袭扰敌方矿区。','全军减少两辆战车，换一辆矿车和 600 资金。'
  ][own]));
  const text=encode();$('code').value=text;
  for(const btn of all('[data-case]'))btn.setAttribute('aria-pressed',String(presets[+btn.dataset.case]===text));
  const seam=veins.map((p,i)=>({i:i+3,p,d:dist(pads[0],p)})).sort((a,b)=>a.d-b.d);
  const rich=seam.find(s=>s.i>=15), best=seam[0];
  const say=s=>width(s.i)+' 号'+(bank(s.p)===bank(pads[0])?'同岸':'隔河')+'，直线 '+metres(s.d);
  $('supply').textContent=(rich===best?'最近的矿也是富矿，'+say(best)+'。':'最近矿区为 '+say(best)+'。最近的富矿为 '+say(rich)+'。')+'开矿预付 920，附一辆矿车。';
  $('posts').textContent=posts.length?posts.map((p,i)=>(i+1)+' · '+addressing(p)).join('　')+'。共需 '+(920*posts.length)+' 资金，建成耗电 '+(40*posts.length)+'。':'切换「规划前哨」，点选远处平地，比较不依赖矿脉的扩张位置。';
  $('clean').disabled=$('undo').disabled=!posts.length;
  if(side===2)campSites();
  updateTargets();
  const direct=path(pads[0],pads[1]);
  baseRoute=direct;
  if(via) {
    const middle=gates[via-1].slice(0,2).map(Math.round);
    const a=path(pads[0],middle),b=path(middle,pads[1]);
    baseRoute=a.length&&b.length?a.concat(b.slice(1)):[];
  }
  const len=marching.length(baseRoute);
  $('range').textContent=(bank(pads[0])===bank(pads[1])?'同岸':'隔河')+'　直线 '+metres(dist(...pads))+'　参考行军 '+(len?metres(len):'未通');
  const passed=marching.gates(baseRoute).map(passName);
  const gain=len-marching.length(direct);
  $('pathNote').textContent=(passed.length?'经过 '+passed.join(' → ')+'。':'沿本岸推进。')+(via?
    '相对自动路线'+(gain>=0?'多走 ':'少走 ')+Math.abs(gain)+' 米。':'选择一座桥或一处浅滩，比较绕行距离。')+'白色虚线只反映公开地形。';
  schedule();
}
const teamColours=['#6debf3','#ff927e','#b6ee92'], gold='#ffca69', ink='#05121c';
const zones=new WeakMap();
function tintZone(p,r,colour,scale,x,y){
  let area=zones.get(p);
  if(!area||area.scale!==scale||area.radius!==r){
    const {size,mask}=marching.zone(p,r);
    const fill=new Path2D(),edge=new Path2D();
    const add=(ax,ay,bx,by)=>{edge.moveTo(ax,ay);edge.lineTo(bx,by);};
    for(let j=1;j<size-1;j++)for(let i=1;i<size-1;i++){
      const k=j*size+i;
      if(!mask[k])continue;
      const a=x+(i-r-.5)*scale,b=y+(j-r-.5)*scale;
      if(!mask[k-1]){
        let width=1;
        while(mask[k+width])width++;
        fill.rect(a,b,width*scale,scale);
        add(a,b,a,b+scale);
      }
      if(!mask[k+1])add(a+scale,b,a+scale,b+scale);
      if(!mask[k-size])add(a,b,a+scale,b);
      if(!mask[k+size])add(a,b+scale,a+scale,b+scale);
    }
    area={radius:r,scale,fill,edge};zones.set(p,area);
  }
  draw.fillStyle=colour+'25';draw.fill(area.fill);
  draw.lineWidth=2;draw.strokeStyle=colour+'b8';draw.stroke(area.edge);
}
function paint(){
  dirty=false;
  const w=chart.width,h=chart.height,scale=w/(2*X), px=x=>(x+X)*scale,py=z=>(Z-z)*scale;
  draw.clearRect(0,0,w,h);
  function circle([x,z],r,fill,stroke,line=3) {
    draw.beginPath();draw.arc(px(x),py(z),r,0,Math.PI*2);
    if(fill){draw.fillStyle=fill;draw.fill();}
    if(stroke){draw.strokeStyle=stroke;draw.lineWidth=line;draw.stroke();}
  }
  function symbol(p,text,c,dx=0,dy=0,sz=23){
    draw.font='bold '+sz+'px Menlo,monospace';draw.textAlign='center';draw.textBaseline='middle';
    draw.lineJoin='round';draw.lineWidth=7;draw.strokeStyle=ink;draw.fillStyle=c;
    draw.strokeText(text,px(p[0])+dx,py(p[1])+dy);
    draw.fillText(text,px(p[0])+dx,py(p[1])+dy);
  }
  function square(p,r,c,turn=true) {
    draw.save();draw.translate(px(p[0]),py(p[1]));if(turn)draw.rotate(Math.PI/4);
    draw.fillStyle=c;draw.strokeStyle=ink;draw.lineWidth=4;
    draw.fillRect(-r,-r,2*r,2*r);draw.strokeRect(-r,-r,2*r,2*r);draw.restore();
  }
  function stroke(points,c,weight,dash=[]) {
    draw.beginPath();draw.setLineDash(dash);draw.strokeStyle=c;draw.lineWidth=weight;
    points.forEach(([x,z],i)=>draw[i?'lineTo':'moveTo'](px(x),py(z)));
    draw.stroke();draw.setLineDash([]);
  }
  for(let x=-150;x<175;x+=25)stroke([[x,-Z],[x,Z]],'#ccfaff25',1.5);
  for(let z=-125;z<=125;z+=25)stroke([[-X,z],[X,z]],'#ccfaff25',1.5);
  if($('eligible').checked){
    if(!overlay)overlay=document.createElement('canvas');
    overlay.width=W;overlay.height=H;
    const g=overlay.getContext('2d');
    g.fillStyle=teamColours[side]+'70';
    const available=side===2?campSites():side===1?rivals():sites;
    for(const [x,z] of available)g.fillRect(x+X,Z-z,1,1);
    draw.imageSmoothingEnabled=false;draw.drawImage(overlay,-.5*scale,-.5*scale,W*scale,H*scale);
    if(side===1&&available.length<=8)for(const q of available)circle(q,13,'#ed322c36',teamColours[1]);
  }
  pads.forEach((p,i)=>tintZone(p,34,teamColours[i],scale,px(p[0]),py(p[1])));
  posts.forEach(p=>tintZone(p,36,teamColours[2],scale,px(p[0]),py(p[1])));
  const active=new Set();
  if(outline){
    const lines=outline.routes.map(row=>row.map(pos));
    for(const row of outline.routes)for(const gate of marching.gates(row))active.add(gate);
    for(const row of lines)stroke(row,ink,10);
    stroke(lines[0],teamColours[0],5);stroke(lines[1],teamColours[1],5,[14,10]);
  }else{
    const route=baseRoute.map(pos);
    stroke(route,'#04121bd9',9);stroke(route,'#f6f5e8',4.75,[12,9]);
    for(const gate of marching.gates(baseRoute))active.add(gate);
  }
  gates.forEach((p,i)=>{
    if(!active.has(i+1)&&(outline||i+1!==via))return;
    circle(p,22,ink+'bf',i+1===via&&!outline?gold:'#e4f8fe');
    symbol(p,width(i+1),i+1===via&&!outline?gold:'#e4f8fe');
  });
  hints.forEach((p,i)=>{
    if(pads.some(b=>ds(b,p)<81))return;
    square(p,18,'#0b2027d9',false);symbol(p,''+(i+1),'#d7e5ec',0,0,26);
  });
  // Labels may have to move when a player drags a base alongside a public
  // seam. Reserve symbols before placing any text, including on narrow screens.
  const occupied=[];
  function reserve(p,r){
    occupied.push([px(p[0]),py(p[1]),r,r]);
  }
  function label(p,text,c,sz,gap,up){
    const x=px(p[0]),y=py(p[1]),bw=sz*(up?1.15:.74),bh=sz*.66;
    const sign=up?-1:1;
    let least=Infinity,best;
    for(let extra=0;extra<=100;extra+=16){
      for(const [a,b] of [[0,sign],[1,0],[-1,0],[0,-sign],[.85,sign*.84],[-.85,sign*.84],[.85,-sign*.84],[-.85,-sign*.84]]){
        const dx=a*(gap+extra+(up?14:0)),dy=b*(gap+extra);
        const q=x+dx,r=y+dy;
        if(q<bw||q>w-bw||r<bh||r>h-bh)continue;
        let hit=0;
        for(const [u,v,i,j] of occupied)if(Math.abs(q-u)<i+bw&&Math.abs(r-v)<j+bh)hit++;
        if(hit<least){least=hit;best=[dx,dy];}
        if(!hit)break;
      }
      if(!least)break;
    }
    const [dx,dy]=best||[0,-gap];
    if(Math.hypot(dx,dy)>gap*1.4){
      const angle=Math.atan2(dy,dx);
      const a=[p[0]+Math.cos(angle)*gap*.55/scale,p[1]-Math.sin(angle)*gap*.55/scale];
      stroke([a,[p[0]+dx/scale,p[1]-dy/scale]],c+'cc',2.5);
    }
    occupied.push([x+dx,y+dy,bw,bh]);
    symbol(p,text,c,dx,dy,sz);
  }
  for(const p of pads){
    reserve(p,27);reserve(lot(p,1),14);
    if(rule.selectedIndex!==2)for(const n of [0,2,3,4])reserve(lot(p,n),12);
  }
  for(const p of posts)reserve(p,20);
  for(const p of hints)if(!pads.some(b=>ds(b,p)<81))reserve(p,18);
  gates.forEach((p,i)=>{if(active.has(i+1)||via===i+1)reserve(p,22);});
  for(const p of towers.slice(0,rule.selectedIndex===1?3:1))reserve(p,17);
  for(const p of veins)reserve(p,15);
  towers.slice(0,rule.selectedIndex===1?3:1).forEach((p,i)=>{
    circle(p,17,'#093042','#c0fcff');
    symbol(p,'ABC'[i],'#f0fffe');
  });
  posts.forEach((p,i)=>{
    circle(p,20,ink,teamColours[2],4);symbol(p,String(i+1),teamColours[2]);
  });
  pads.forEach((p,i)=>{
    const c=teamColours[i];
    stroke([p,lot(p,1)],c,4,[6,4]);square(lot(p,1),10,gold);
    if(rule.selectedIndex!==2)for(const n of [0,2,3,4])square(lot(p,n),n===2?11:9,c,false);
    circle(p,27,ink,c,5);square(p,14,c);square(p,7,ink);
  });
  veins.forEach((p,i)=>{
    square(p,i>=12?12:9,gold);
    if(i>=12)circle(p,5,ink);
  });
  veins.forEach((p,i)=>label(p,width(i+3),gold,22,31,false));
  pads.forEach((p,i)=>label(p,i?'对手':'我方',teamColours[i],26,48,true));
  if(outline)circle(focus.point,24,null,'#fffcda',4);
  if(preview)circle(preview,29,'#e2ffee44','#fff',4);
  if(reticle){circle(reticle,12,null,'white',2);circle(reticle,3,'white');}
}
function schedule(){if(!dirty){dirty=true;requestAnimationFrame(paint);}}
function inspect(p,n=side) {
  reticle=p;
  const item=n!==2&&!drag&&targets.find(t=>ds(p,t.point)<36);
  comparePaths(item);
  if(item&&outline){
    preview=null;$('inspector').textContent=outline.text;schedule();return;
  }
  const candidate=nearest(p,n===2?campSites():sites);
  const gap=candidate?dist(candidate,p):Infinity;
  preview=n===2&&gap>16?null:candidate;
  $('inspector').textContent=preview?['我方','对手','前哨'][n]+'　'+addressing(preview)+'　'+(gap>1?'就近吸附 '+metres(gap):'可用')+
    (n!==2&&ds(preview,pads[1-n])<separation**2?'　另一方将移开':''):'附近没有可设哨的平地';
  schedule();
}
function aim(e){
  const rect=chart.getBoundingClientRect();
  return [Math.max(-X,Math.min(X,((e.clientX-rect.left)/rect.width-.5)*2*X)),
          Math.max(-Z,Math.min(Z,(.5-(e.clientY-rect.top)/rect.height)*2*Z))];
}
chart.oncontextmenu=e=>e.preventDefault();
chart.onpointerdown=e=>{
  if(drag||!e.isPrimary||![0,2].includes(e.button))return;
  e.preventDefault();chart.focus({preventScroll:true});chart.setPointerCapture(e.pointerId);
  drag={n:e.button===2?1:side,key:e.pointerId};inspect(aim(e),drag.n);
};
chart.onpointermove=e=>{if(e.isPrimary)inspect(aim(e),drag?drag.n:side);};
chart.onpointerup=e=>{
  if(!drag||e.pointerId!==drag.key)return;
  const n=drag.n;drag=null;
  choose(aim(e),n);inspect(aim(e),n);
};
function leave(){
  drag=preview=reticle=null;
  comparePaths(null);
  $('inspector').textContent=outline?outline.text:side===2?'点击平地标记候选前哨，右击放置对手。':'左键或拖动选址，右键部署对手。触屏可切换阵营。';schedule();
}
chart.onpointercancel=leave;
chart.onpointerleave=()=>{if(!drag)leave();};
chart.onkeydown=e=>{
  if(e.ctrlKey||e.metaKey||e.altKey)return;
  const d={ArrowUp:[0,1],ArrowDown:[0,-1],ArrowLeft:[-1,0],ArrowRight:[1,0]}[e.key];
  if(d){e.preventDefault();const p=reticle||pads[side===1?1:0];
    inspect([Math.min(X,Math.max(-X,Math.round(p[0])+d[0])),Math.min(Z,Math.max(-Z,Math.round(p[1])+d[1]))]);}
  if(e.code==='Enter'&&reticle){e.preventDefault();choose(reticle,side);}
  if(/^Digit[1-8]$/.test(e.code)){e.preventDefault();choose(hints[Number(e.code.slice(-1))-1],e.shiftKey?1:side);}
  if(e.code==='Digit0')$('swap').click();
  if(e.code==='Digit9')roll(true);
};
for(const btn of all('[data-case]'))btn.onclick=()=>{read(presets[+btn.dataset.case]);status('已应用「'+btn.textContent+'」。');};
for(const btn of all('[data-side]'))btn.onclick=()=>{
  side=+btn.dataset.side;
  for(const b of all('[data-side]'))b.setAttribute('aria-pressed',String(btn===b));
  if(side===2)campSites();
  leave();
};
$('swap').onclick=()=>{pads.reverse();reset();status('已互换两座基地。');};
$('draw').onchange=()=>{status('已保留当前部署。'+countNote(rivals().length));schedule();};
$('both').onclick=()=>roll(false);
$('opponent').onclick=()=>roll(true);
$('clean').onclick=()=>{posts=[];outlying=[];refresh();status('已清空前哨规划。');};
$('undo').onclick=()=>{posts.pop();outlying=[];refresh();status('已撤销上一处规划。');};
$('eligible').onchange=schedule;
compare.onchange=()=>{reticle=preview=null;comparePaths(null,true);markChoice();};
$('via').onchange=()=>{via=$('via').selectedIndex;refresh();};
controls.forEach(input=>input.onchange=()=>{
  if(input===rule)reset();else refresh();
  status('');
});
$('load').onclick=()=>{
  if(read($('code').value))status('已载入开局。');
  else status('开局码无效，请检查坐标、间距和玩法。');
};
$('code').onkeydown=e=>{if(e.key==='Enter')$('load').click();};
$('code').ondblclick=()=>$('code').select();
$('copy').onclick=async()=>{
  if($('code').value.trim()!==encode()&&!read($('code').value)){
    status('输入的开局码无法使用。请先读入正确的开局码。');return;
  }
  const code=encode();$('code').value=code;
  function copied(){status('已复制，在游戏中按 F7 → ⌘ V。');}
  try{await navigator.clipboard.writeText(code);copied();}
  catch{
    $('code').select();
    try{if(document.execCommand('copy')){copied();return;}}catch{}
    status('已选中开局码，请按 ⌘ C 或 Ctrl C。');
  }
};
read(presets[0]);
status('可将本页配置粘贴到游戏的自由部署页。');
const chapters=[
  [0,'F7 自由部署'],[10,'先布令，再出发'],[22,'跨河设哨'],[32,'供电与双分矿'],
  [40,'建立前线车厂'],[48,'车厂独立集结'],[57,'80 对 80 推进'],[69,'接敌与战场支援']
];
const reel=$('reel');
const keys=chapters.map(([t,label])=>{
  const button=el('button',label,document.querySelector('.chapters'));
  button.prepend(el('span',width(Math.floor(t/60))+':'+width(t%60)));
  button.onclick=()=>{reel.currentTime=t;reel.play().catch(()=>{});};
  return button;
});
function mark(){
  chapters.forEach(([t],i)=>keys[i].setAttribute('aria-current',String(t<=reel.currentTime&&(!chapters[i+1]||reel.currentTime<chapters[i+1][0]))));
}
reel.ontimeupdate=reel.onseeked=mark;mark();

const orders=[
  ['选择与编队',['左键拖框','选择部队，按住 Shift 增减成员'],['⌘ + 数字','保存 1 到 0 共十组，数字召回，双击数字聚焦'],['Shift + 数字','把选中单位加入已有编队'],['Alt + 数字','另编独立小队，从原编队中移出'],['F','选择全军作战单位，I 选择空闲部队']],
  ['移动与交战',['右击','去空地，或集火指定敌军'],['A','进攻移动，再左击地面'],['C','在楔形、横队和纵队之间切换'],['Shift + 右击','追加路点，可指定某座桥'],['S / H / P','停止、坚守、巡逻']],
  ['观察与战术图',['Tab','展开可下令的战术地图'],['Ctrl','在大地图上按住可连续发令，按数字切队'],['Home / 空格','俯瞰全图或返回指挥部'],['中键 / 滚轮','拖动或缩放，Q 和 E 旋转'],['F3 / F4','帧率显示和界面缩放']],
  ['矿区与供电',['O','选作战部队后点矿，预付 920 派兵开矿'],['F5','循环查看矿区'],['B','建造建筑，预留厂门和矿车通道'],['U','训练步兵或车辆，按住 Shift 批量下单'],['V / Z','侦察目标区或派遣抢修队']],
  ['跨岸扩张',['Shift + O','选部队后点平地，预付 920 设前哨'],['Shift + 空格','查看在途哨站和已建雷达'],['36 米','雷达同岸施工距离，无法隔水接续'],['40 电力','每座雷达的耗电量，电站提供 120'],['再点原处','施工前可用同样指令撤销设哨']],
  ['增援与集结',['Y','全军集结旗，统一各类增援'],['R','选兵营或车厂后设兵种旗'],['Alt + R','为选中的单座工厂设独立旗'],['Alt + Shift + R','清除单厂独立旗，恢复兵种路线'],['J / ⌘ J','让所选部队或全军按旗集结']]
];
for(const [heading,...items] of orders){
  const card=el('article','',document.querySelector('.orders'));el('h3',heading,card);
  for(const [key,note] of items){const p=el('p','',card);p.append(el('kbd',key),' '+note);}
}
const photos = [
  ['Home','起航','F7 进入自由部署'],
  ['Landing','起航','北岭对南湾，路线跨过两座桥'],
  ['Pads','起航','按 Alt 查看可用地块'],
  ['Mirror','起航','同岸对战，机动侦察迎战装甲突击'],
  ['Close','起航','两座基地保持最小间距'],
  ['Frontier','起航','基地扩张，从一辆矿车开始'],
  ['Siege','起航','坚守防线，保护指挥部五分钟'],
  ['Towers','起航','三塔争夺，选择资源先行'],
  ['Rivals','起航','保留我方基地，查看符合筛选的对手落点'],
  ['Race','起航','悬停 15 号富矿，对比两军行军距离'],
  ['Contest','起航','查看双方到 B 塔的参考路线'],
  ['Plan','指挥','Shift + Enter 停在第 0 秒，第一队已选中'],
  ['Ready','指挥','四条路线与队号，按 Enter 同时出发'],
  ['Hold','指挥','Tab 收图，安排基地生产'],
  ['Start','指挥','双矿车与四队兵力'],
  ['Selected','指挥','一眼查看编队与兵种'],
  ['Overview','指挥','Home 俯瞰三片海岸'],
  ['Chart','指挥','Tab 展开战术图'],
  ['Relief','指挥','观察高地和渡口'],
  ['Radial','指挥','快速切换战术指令'],
  ['Outpost','扩张','浅绿色为西岬前哨建成后的连接范围'],
  ['Routes','扩张','四支小队分头行动'],
  ['Vanguard','扩张','护送队沿公路推进'],
  ['Forward','扩张','西岬雷达建成'],
  ['Build','扩张','在前线铺设电力'],
  ['Siting','扩张','配置前线产能'],
  ['Mine','扩张','富矿、装卸区和守军'],
  ['Local','扩张','车厂专属集结旗'],
  ['LocalWheel','扩张','单独控制增援'],
  ['Pioneer','扩张','从主矿起步'],
  ['Fabrication','扩张','为第一座厂房选址'],
  ['Army','会战','八个编队集结'],
  ['March','会战','装甲部队行军'],
  ['Battle','会战','东南岸交火'],
  ['Contact','会战','近距离观察装甲战'],
  ['Rules','其他','自定义对战'],
  ['Link','其他','双人对战'],
  ['Host','其他','房主选择双方基地'],
  ['Story','其他','三章战役'],
  ['Manual','其他','局内操作指南']
];
const viewer=$('viewer'),still=$('still'),caption=$('caption');
let group=[],current=0;
function openFrame(k){
  current=(k+group.length)%group.length;
  const [file,section,note]=group[current];
  still.src=file+'.jpg';still.alt=note;
  caption.textContent=section+'　'+(current+1)+' / '+group.length+'　'+note;
  if(!viewer.open)viewer.showModal();
}
function gallery(tag){
  for(const b of all('.filters button'))b.setAttribute('aria-pressed',String(b.textContent===tag));
  group=photos.filter(v=>tag==='全部'||v[1]===tag);
  const strip=document.querySelector('.photos');strip.replaceChildren();
  group.forEach(([file,,note],i)=>{
    const button=el('button','',strip);
    const pic=el('img','',button);
    pic.loading='lazy';pic.alt='';pic.src=file+'.jpg';
    el('span',note,button);button.onclick=()=>openFrame(i);
  });
}
for(const key of new Set(['全部',...photos.map(p=>p[1])])){
  el('button',key,document.querySelector('.filters')).onclick=()=>gallery(key);
}
gallery('全部');
$('prev').onclick=()=>openFrame(current-1);
$('next').onclick=()=>openFrame(current+1);
$('dismiss').onclick=()=>viewer.close();
still.onclick=()=>window.open(still.src,'_blank','noopener');
viewer.onkeydown=e=>{
  if(e.key==='ArrowLeft')openFrame(current-1);
  if(e.key==='ArrowRight')openFrame(current+1);
};
viewer.onclick=e=>{if(e.target===viewer)viewer.close();};
})();
