'use strict';
// The planner uses the same public survey as ShoreGuide in the game. No units,
// pending construction, traffic or private information are present in it.
window.makeReachRoutes = function makeReachRoutes(survey, terrain, crossing) {
  const { X, Z, towers, directions } = survey;
  const W=2*X+1, H=2*Z+1, N=W*H;
  const id=([x,z])=>x+X+(z+Z)*W;
  const costs=[11,9,15,0,10,19,0];
  const price=Uint8Array.from(terrain,t=>costs[t&7]);
  const field=new Uint16Array(16*N);
  const f=Math.fround;

  // Unpack the delta runs produced by bake_guide.py. The full tables are
  // generated offline so Start and dragging a headquarters stay responsive.
  const packed=atob(directions);
  let cursor=0,last=0;
  for(let i=0;i<packed.length;){
    let count=packed.charCodeAt(i++), delta=packed.charCodeAt(i++);
    if(count)delta=(delta<<24)>>24;
    else{
      count=delta;
      delta=packed.charCodeAt(i++)|(packed.charCodeAt(i++)<<8);
    }
    while(count--){last=(last+delta)&65535;field[cursor++]=last;}
  }
  if(cursor!==field.length)throw Error('Incomplete navigation landmarks');

  // Grid.Update computes the Chebyshev distance to solid ground or a tower.
  function clearance(whenCapturing) {
    const room=Uint8Array.from(price,v=>v?1:0);
    for(const t of towers.slice(0,whenCapturing?3:1))
      for(let dz=-2;dz<=2;dz++)room.fill(0,id(t)+W*dz-2,id(t)+W*dz+3);
    for(let i=W;i<N;i++)if(room[i]&&i%W&&i%W!==W-1)
      room[i]=1+Math.min(29,room[i-1],room[i-W],room[i-W-1],room[i-W+1]);
    for(let i=N-1;i>=0;i--)if(room[i]>1)
      room[i]=i>=N-W?1:Math.min(room[i],1+Math.min(room[i+1],room[i+W],room[i+W-1],room[i+W+1]));
    return room;
  }
  const solo=clearance(false), triple=clearance(true);
  let room=solo;

  // Choose a cell on the rim of an impassable target, facing the attacker.
  function approach([x,z],[px,pz]) {
    if(room[id([x,z])])return id([x,z]);
    for(let r=1;r<=W;r++) {
      let best=-1, cost=Infinity;
      for(let y=Math.max(z-r,-Z);y<=Math.min(z+r,Z);y++)
        for(let a=Math.max(x-r,-X);a<=Math.min(x+r,X);a++){
          if(Math.abs(a-x)!==r&&Math.abs(y-z)!==r)continue;
          const i=id([a,y]);
          if(!room[i])continue;
          const d=f((a-x)**2+(y-z)**2+f(f(.012)*((a-px)**2+(y-pz)**2)));
          if(d<cost){cost=d;best=i;}
        }
      if(best>=0)return best;
    }
    throw Error('No accessible rim');
  }

  // Both rendering and path simplification traverse complete line segments.
  // A diagonal passing exactly through a corner still needs both exits open.
  function line(i,end,space,limit,passes=null) {
    if(i===end)return room[i]>=space;
    let x=i%W,z=(i/W)|0;
    const ex=end%W,ez=(end/W)|0,sx=ex<x?-1:1,sz=ez<z?-1:1,sy=sz*W;
    const dx=Math.abs(x-ex),dz=Math.abs(z-ez);
    let tx=dx?dz:Infinity,tz=dz?dx:Infinity;
    while(i!==end){
      if(z===ez||x!==ex&&tx<tz){i+=sx;x+=sx;tx+=2*dz;}
      else if(x===ex||tz<tx){i+=sy;z+=sz;tz+=2*dx;}
      else{
        if(!passes&&(!room[i+sx]||!room[i+sy]))return false;
        i+=sx+sy;x+=sx;z+=sz;tx+=2*dz;tz+=2*dx;
      }
      if(passes){
        if(crossing[i]&&passes[passes.length-1]!==crossing[i])passes.push(crossing[i]);
      }else if(room[i]<space||price[i]>limit)return false;
    }
    return true;
  }

  const prev=new Int32Array(N), scores=new Int32Array(N);
  const heap=new Int32Array(N+1), slots=new Int32Array(N), est=new Int32Array(N);
  // Match RouteSearch's neighbour order, cost rounding and heap tie breaks.
  // Only the three most useful of the sixteen landmark layers enter a search.
  function search(start, goal) {
    const gx=goal%W,gz=(goal/W)|0;
    let count=0;
    const layers=[];
    for(let off=0;off<field.length;off+=N)layers.push(off);
    const gap=k=>Math.abs(field[k+start]-field[k+goal]);
    layers.sort((a,b)=>gap(b)-gap(a));
    const [a,b,c]=layers,qa=field[a+goal],qb=field[b+goal],qc=field[c+goal];
    function estimate(i) {
      const x=Math.abs(i%W-gx),z=Math.abs(((i/W)|0)-gz);
      const base=10*Math.max(x,z)+4*Math.min(x,z);
      const lower=Math.max(base,Math.abs(field[a+i]-qa),Math.abs(field[b+i]-qb),Math.abs(field[c+i]-qc));
      return Math.floor(lower*125/100);
    }
    function put(k,i){heap[k]=i;slots[i]=k;}
    function push(i,cost) {
      let k=slots[i]||++count;
      const value=est[i]=cost+estimate(i);
      scores[i]=cost;
      while(k>1&&value<est[heap[k>>1]]){put(k,heap[k>>1]);k>>=1;}
      put(k,i);
    }
    function pop() {
      const first=heap[1],end=heap[count--];slots[first]=-1;
      let k=1;
      while(k*2<=count){
        let m=k*2;if(m<count&&est[heap[m+1]]<est[heap[m]])m++;
        if(est[end]<=est[heap[m]])break;
        put(k,heap[m]);k=m;
      }
      if(count)put(k,end);
      return first;
    }
    slots.fill(0);
    push(start,0);
    let best=start,closest=est[start];
    while(count){
      const i=pop(),x=i%W,d=est[i]-scores[i];
      if(d<closest){
        best=i;closest=d;
        if(!d)break;
      }
      for(let dy=-W;dy<=W;dy+=W)for(let dx=-1;dx<=1;dx++){
        if(!(dx||dy)||x+dx<0||x+dx>=W)continue;
        const j=i+dx+dy;
        if(!room[j]||slots[j]<0||dx&&dy&&(!room[i+dx]||!room[i+dy]))continue;
        const extra=room[j]<3?(3-room[j])*2+(room[j]===1?5:0):0;
        const step=price[j]+extra;
        const cost=scores[i]+(dx&&dy?Math.floor((step*14+5)/10):step);
        if(slots[j]&&scores[j]<=cost)continue;
        prev[j]=i;push(j,cost);
      }
    }
    return best;
  }

  // Grid.Path pulls corners toward the target without taking a more
  // expensive surface or losing the room available on the original lane.
  function path(origin,destination,capture) {
    room=capture?triple:solo;
    const start=id(origin),end=approach(destination,origin);
    if(start===end)return [start];
    if(line(start,end,3,11))return [start,end];
    let goal=search(start,end);
    if(goal===start)return [];
    const corners=[goal];
    let required=Math.min(3,room[goal]),limit=price[goal];
    for(let i=prev[goal];i!==start;i=prev[i]){
      const next=prev[i];
      required=Math.min(required,room[i]);limit=Math.max(limit,price[i]);
      if(!line(goal,next,Math.max(1,Math.min(required,room[next])),Math.max(11,limit,price[next]))){
        goal=i;corners.push(i);required=Math.min(3,room[i]);limit=price[i];
      }
    }
    corners.push(start);
    return corners.reverse();
  }
  function gates(points) {
    const passes=[];
    for(let i=1;i<points.length;i++)line(points[i-1],points[i],0,255,passes);
    return passes;
  }
  function length(points) {
    let sum=0;
    for(let i=1;i<points.length;i++){
      const a=points[i-1],b=points[i];
      const dx=a%W-b%W,dz=((a/W)|0)-((b/W)|0);
      sum=f(sum+f(Math.sqrt(dx*dx+dz*dz)));
    }
    // Mathf.RoundToInt rounds half-way ties to the nearest even whole metre.
    const n=Math.floor(sum);
    return sum-n===.5?n+(n&1):Math.round(sum);
  }
  // A build connection must stay on one uninterrupted bank. Unlike road
  // traffic, a cable cannot use a bridge or cut diagonally across an inlet.
  function linked(x,z,a,b) {
    if(a< -X||a>X||b< -Z||b>Z)return false;
    let i=x+X+(z+Z)*W;
    const coast=terrain[i]&24, at=j=>(terrain[j]&24)===coast;
    if(!coast||!at(a+X+(b+Z)*W))return false;
    const sx=a>x?1:-1,sz=b>z?W:-W;
    const dx=Math.abs(a-x),dz=Math.abs(b-z);
    let tx=dz,tz=dx;
    for(let left=dx+dz;left>0;left--){
      if(tx===tz){
        if(!at(i+sx)||!at(i+sz))return false;
        i+=sx+sz;tx+=2*dz;tz+=2*dx;left--;
      }else if(tx<tz){i+=sx;tx+=2*dz;}
      else{i+=sz;tz+=2*dx;}
      if(!at(i))return false;
    }
    return true;
  }
  function zone([x,z],radius) {
    const size=radius*2+1,mask=new Uint8Array(size*size);
    for(let j=1;j<size-1;j++)for(let i=1;i<size-1;i++){
      const u=i-radius,v=radius-j;
      if(u*u+v*v<radius*radius&&linked(x,z,x+u,z+v))mask[i+j*size]=1;
    }
    return {mask,size};
  }
  return {path,gates,length,zone};
};
