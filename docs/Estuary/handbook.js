'use strict';
(() => {
  const by = id => document.getElementById(id);
  const all = selector => [...document.querySelectorAll(selector)];
  const press = (b, on) => b.setAttribute('aria-pressed', String(on));
  const pad = n => String(n).padStart(2, '0');
  const reel = by('reel');
  const chapters = all('[data-seek]');
  chapters.forEach(b => b.onclick = () => {
    reel.currentTime = Number(b.dataset.seek);
    reel.play().catch(() => {});
  });
  reel.ontimeupdate = () => chapters.forEach((b, i) =>
    b.setAttribute('aria-current', String(reel.currentTime >= +b.dataset.seek &&
      (i === chapters.length - 1 || reel.currentTime < +chapters[i + 1].dataset.seek))));

  const bindings = [
    ['选择和保存编队', [
      ['左击 / 拖框', '选择单位。按住 Shift 增减选择，拖框可追加。'],
      ['Ctrl + 左击', '选择画面内同类单位，也可双击友军。'],
      ['Ctrl + 数字', '保存或替换编队，未选中时清空该队。'],
      ['数字 / 连按两次', '选队 / 聚焦这支部队。支持 1–9 和 0。'],
      ['Shift + 数字', '把选中单位加入此队，保留原有编队。'],
      ['Ctrl + Shift + 数字', '只把选中单位从此队移出。'],
      ['Alt + 数字', '移出其他编队，自成一队。加 Shift 则转入已有编队。'],
      ['F 或 F2 / I', '选全军 / 选空闲作战单位，矿车继续工作。', 'F / I']
    ]],
    ['移动和进攻', [
      ['右击', '在战场移动或集火敌军。在地图上进攻移动。'],
      ['A / M', '进攻移动 / 直接移动。按键后左击目标位置。', 'G / M'],
      ['S / H', '停止并清空路线 / 原地坚守射击。', 'X / N'],
      ['P', '往返巡逻。按住 Shift 增加巡逻点。', 'L'],
      ['C / 右键拖动', '切换楔形、横队、纵队 / 排列并指定朝向。'],
      ['Shift + 右击', '将下一条命令追加到队尾，最多追加八个节点。'],
      ['R', '选中部队后，在目标位置打开指令盘。'],
      ['V / Z', '侦察区域 10 秒 / 为区域内友军恢复 35% 耐久。']
    ]],
    ['矿区、生产和增援', [
      ['O / F5', '派兵开矿或取消待建矿站 / 轮巡矿区。'],
      ['B / U', '建造 / 训练。先选中生产建筑可指定出厂点。'],
      ['Shift + 训练', '一次下单最多五个。点击队列项目会撤单退款。'],
      ['Y / Shift + Y', '设置全军集结点，覆盖已有分路 / 清空所有旗点。'],
      ['生产建筑 + 右击', '兵营设置步兵分路，车厂设置战车分路，同类建筑共用。'],
      ['R / Shift + R', '选中生产建筑后设置 / 重置该类分路。'],
      ['J / Ctrl + J', '选中部队 / 全军按旗集合。缺旗时点地补设。'],
      ['Tab / Ctrl + 右击', '打开战术地图 / 保持地图打开，方便连续切队下令。']
    ]],
    ['视野与界面', [
      ['方向键 / 中键拖动', '平移镜头。滚轮以指针为中心缩放。', 'W A S D / 中键拖动'],
      ['Q / E', '向两侧转动镜头。'],
      ['空格 / Home', '返回己方基地 / 俯瞰全图。'],
      ['Alt', '按住查看单位射程、视野与地形效果。在战术地图中显示地形。'],
      ['K', '跳转到最近的遇袭地点。', 'K 或 H'],
      ['F1 / F6', '指令、演练与设置 / 主菜单接管会战。'],
      ['F3 / F4', '显示帧率 / 调整面板大小。可配合 Mac 的 Fn 键。'],
      ['Esc / T', '取消或暂停 / 改变单人对战速度。', 'Esc 或 P / T']
    ]]
  ];
  function switchKeys(layout) {
    by('bindings').innerHTML = bindings.map(([name, commands]) =>
      `<div class="keys"><h3>${name}</h3><dl>${commands.map(([key, info, alt]) =>
        `<div><dt>${layout && alt ? alt : key}</dt><dd>${info}</dd></div>`).join('')}</dl></div>`).join('');
    all('[data-layout]').forEach(b => press(b, Number(b.dataset.layout) === layout));
  }
  all('[data-layout]').forEach(b => b.onclick = () => switchKeys(Number(b.dataset.layout)));
  switchKeys(0);

  const photos = [
    ['Home', '主菜单与演练入口'], ['Takeover', '接手两分钟时的西岸阵线'], ['ReserveMap', '六座矿站与两翼部队'], ['Crossfire', '派出三队压向桥头'],
    ['Rules', '自定义对战与开局规模'], ['Lesson', '护送开矿演练'], ['Frontier', '基地扩张开局'],
    ['Start', '快速开战的四队部署'], ['Heading', '拖动指定朝向'], ['Radial', '战场指令盘'], ['Column', '装甲与步兵行军'],
    ['Company', '八队与编队条'], ['Lines', '分兵夺塔的路线'], ['Bridge', '装甲部队进入中桥'], ['Three', '三线同时交战'],
    ['Chart', '两条河上的六座钢桥'], ['Relief', '地形与通行条件'], ['Routes', '矿区与护送路线'], ['Claims', '三处矿站与双车工位'], ['Cargo', '07 号矿与前沿兵营'],
    ['Foundations', '分矿可建范围'], ['Training', '并行生产'], ['Highland', '北路夺塔'], ['Southern', '南岸战斗'],
    ['Span', '中央钢桥'], ['Bank', '浅滩水标'], ['North', '北桥与富矿'], ['Skirmish', '近距交火']
  ];
  const dialog = by('viewer');
  let current = 0;
  function view(i) {
    current = (i + photos.length) % photos.length;
    const [name, caption] = photos[current];
    by('still').src = name + '.jpg';
    by('still').alt = caption;
    by('description').textContent = `${pad(current + 1)} / ${photos.length}　 ${caption}`;
    if (!dialog.open) dialog.showModal();
  }
  by('gallery').innerHTML = photos.map(([name, caption]) =>
    `<button class="photo" data-photo="${name}"><img loading="lazy" src="${name}.jpg" alt=""><span>${caption}</span></button>`).join('');
  all('[data-photo]').forEach(b => b.onclick = () => view(photos.findIndex(([name]) => name === b.dataset.photo)));
  by('close').onclick = () => dialog.close();
  by('prev').onclick = () => view(current - 1);
  by('next').onclick = () => view(current + 1);
  dialog.onclick = e => { if (e.target === dialog) dialog.close(); };
  dialog.onkeydown = e => {
    if (e.key === 'ArrowRight') view(current + 1);
    if (e.key === 'ArrowLeft') view(current - 1);
  };

  // Replay a fixed set of positions captured in Edit Mode. No simulation runs
  // in this page. Commands and collision checks belong to the Unity player.
  const trial = window.riverTrials;
  if (!trial) return;
  const { runs, fps, deposits, relays } = trial;
  const scenarios = [
    ['分兵夺塔', '八队分攻三个桥头', '按队号轮流进攻 A、B、C 塔。第一、四、七队走中央桥，第二、五、八队走北桥，第三、六队走南桥。', 14],
    ['全军过河', '一道命令，三路行军', '西岸全选 80 个单位，以楔形向东岸同一位置移动。中路 40 个单位，南北两翼各 20 个。在东岸重新展开。', 23],
    ['临时封桥', '前路阻断后改道', '八队分别向同一目标移动。约第 14 秒在东河中桥放置障碍，模拟桥面封闭。正常对局不能在桥上建造。', 31],
    ['指定浅滩', '纵队沿指定的渡口通行', '先点西河的南侧浅滩，再用 Shift 追加东南岸的目的地。前排先过，后排让出并道空间，渡河后重新展开。', 28]
  ];
  const advice = [
    '西岸主矿。先看熔炼厂有没有两辆车，再决定是否增派。',
    '东岸主矿。东侧玩家的主基地就在附近。',
    '西北矿。靠近北路公路，适合给北桥持续补兵。',
    '东南矿。防守南桥时，给这里的矿车预留通道。',
    '西南矿。可以与 07 号矿同时开工，分散风险。',
    '东北矿。守住北岸公路，防止装甲部队绕后。',
    '西岸桥头矿。可向南建兵营支援中桥，注意北侧浅滩。',
    '东岸桥头矿。可从这里向北增援中桥。',
    '河心岛西南富矿。经西河下游浅滩接近，先排查岩脊后方。',
    '河心岛东北富矿。两翼浅滩的敌军都可能进入矿区。',
    '河心岛北端富矿。先控制 B 塔和北侧高地。',
    '河心岛南端富矿。先控制 C 塔，向南守住矿车作业区。'
  ];
  const plot = by('plot'), pen = plot.getContext('2d');
  const scale = plot.width / 224;
  const inks = ['#76f4f7', '#ffd078', '#ff9779', '#b8e994', '#9cbcff', '#f9a3d5', '#d1bcff', '#fafbda'];
  const scrub = by('scrub'), play = by('play');
  const ground = by('ground'), mines = by('mines'), info = by('mineStatus');
  const sideNote = info.textContent;
  let run, data, time = 0, duration, mode = 0, team = 0, mineral = -1, trails = true;
  let playing = false, stamp = 0, raf = 0;
  const xMap = x => (x + 112) * scale;
  const yMap = z => (77 - z) * scale;
  const passes = ['北桥', '北浅滩', '中央桥', '南浅滩', '南桥'];
  const traffic = by('traffic');
  traffic.innerHTML = '<div class="stat"><span>通道</span><span>西河</span><span>东河</span></div>' +
    passes.map(gate => `<div class="stat"><span>${gate}</span><span>0</span><span>0</span></div>`).join('');
  const cells = all('.stat:not(:first-child) span:not(:first-child)');
  by('teams').innerHTML = '<button data-team="0">全军</button>' + inks.map((color, i) =>
    `<button data-team="${i + 1}" aria-label="跟踪第 ${i + 1} 队"><i style="--colour:${color}"></i>${i + 1}</button>`).join('');
  const teams = all('[data-team]');
  function pickTeam(id) {
    team = id;
    teams.forEach(b => press(b, +b.dataset.team === id));
    paint();
  }
  teams.forEach(b => b.onclick = () => pickTeam(team === +b.dataset.team ? 0 : +b.dataset.team));
  for (let i = 0; i < deposits.length / 2; i++) {
    const b = document.createElement('button');
    b.textContent = (i >= 8 ? '◆' : '◇') + pad(i+1);
    b.style.top = 100 * yMap(deposits[i*2+1]) / plot.height + '%';
    b.style.left = 100 * xMap(deposits[i*2]) / plot.width + '%';
    b.setAttribute('aria-label', pad(i+1) + ' 号' + (i>=8 ? '富矿' : '普通矿'));
    b.title = advice[i];
    b.onclick = () => chooseMine(i);
    mines.appendChild(b);
  }
  function chooseMine(i) {
    mineral = i;
    [...mines.children].forEach((b, n) => press(b, n === i));
    info.textContent = i < 0 ? sideNote : `${pad(i+1)} 号矿　/　每车 ${i>=8 ? 510 : 340}。 ${advice[i]}`;
  }
  by('veins').onclick = () => {
    mines.hidden = !mines.hidden;
    press(by('veins'), !mines.hidden);
    chooseMine(mines.hidden ? -1 : mineral < 0 ? 6 : mineral);
    paint();
  };
  by('relief').onclick = () => {
    ground.hidden = by('terrain').hidden = !ground.hidden;
    press(by('relief'), !ground.hidden);
    paint();
  };
  by('trails').onclick = () => {
    trails = !trails;
    press(by('trails'), trails);
    paint();
  };

  function marker(x, z, title, colour) {
    pen.save();
    pen.translate(xMap(x), yMap(z));
    pen.fillStyle = '#07151ed8'; pen.strokeStyle = colour; pen.lineWidth = 3;
    pen.beginPath(); pen.arc(0, 0, 23, 0, Math.PI * 2); pen.fill(); pen.stroke();
    pen.fillStyle = colour;
    pen.textAlign = 'center'; pen.textBaseline = 'middle';
    pen.font = 'bold 29px system-ui';
    pen.fillText(title, 0, -1);
    pen.restore();
  }

  const coord = (frame, i, pos) => data.getInt16((frame * 80 + i) * 5 + pos, true) * .01;
  const angle = (frame, i) => data.getUint8((frame * 80 + i) * 5 + 4);
  function drawUnit(i, a, b, f, ctx=pen, detail=false) {
    const ink = inks[Math.floor(i/10)];
    const lerp = offset => coord(a, i, offset)*(1-f) + coord(b, i, offset)*f;
    const x = xMap(lerp(0)), y = yMap(lerp(2));
    if (trails && !detail) {
      ctx.strokeStyle = ink;
      ctx.lineWidth = team ? 4.5 : 3.5;
      ctx.globalAlpha = team ? .7 : .44;
      ctx.beginPath();
      for (let t = Math.max(0, a - fps * (team ? 14 : 6)); t <= a; t+=2)
        ctx.lineTo(xMap(coord(t,i,0)), yMap(coord(t,i,2)));
      ctx.lineTo(x,y); ctx.stroke();
      ctx.globalAlpha = 1;
    }
    ctx.save();
    ctx.translate(x, y);
    const d = (angle(b,i) - angle(a,i) + 384) % 256 - 128;
    ctx.rotate((angle(a,i) + f*d) * Math.PI / 128);
    ctx.fillStyle = ink; ctx.strokeStyle = '#00141d'; ctx.lineWidth = detail ? 1.6 : 3;
    if (run.kinds[i] >= 11) {
      ctx.beginPath(); ctx.arc(0, 0, detail ? 4 : 6.6, 0, Math.PI*2); ctx.fill(); ctx.stroke();
    } else {
      // Only the detail uses hull sizes. Full-map symbols remain readable when zoomed out.
      const [w,h] = detail ? (run.kinds[i]===6 ? [8.5,15.3] : run.kinds[i]===7 ? [12.2,18.1] : [10.6,20.1]) : [9,13.5];
      ctx.fillRect(-w,-h,2*w,2*h);
      ctx.strokeRect(-w,-h,2*w,2*h);
      ctx.fillStyle = '#0c3440';
      ctx.fillRect(-5,-4,10,10); ctx.fillRect(-2,-16,4,13);
    }
    ctx.restore();
  }

  // Follow one ten-unit contingent. Use the same interpolated samples
  // as the full map, so dragging the playhead works in both directions.
  const lens = by('lens'), closeup = by('squadView').getContext('2d');
  const satellite = by('satellite'), terrain = by('terrain');
  function follow(a, b, f, closed) {
    lens.hidden = !team || !mines.hidden;
    if (lens.hidden) return;
    const first = (team-1)*10, xs = [], ys = [];
    let cx=0, cy=0;
    for(let i=first;i<first+10;i++){
      const at = p=>coord(a,i,p)*(1-f)+coord(b,i,p)*f;
      const x=xMap(at(0)), y=yMap(at(2));
      xs.push(x);ys.push(y);cx+=x;cy+=y;
    }
    cx/=10;cy/=10;
    const radius=xs.map((x,i)=>Math.hypot(x-cx,ys[i]-cy)).sort((m,n)=>m-n)[6];
    const left=Math.min(cx-radius,...xs), right=Math.max(cx+radius,...xs);
    const top=Math.min(cy-radius,...ys), bottom=Math.max(cy+radius,...ys);
    const w=closeup.canvas.width, h=closeup.canvas.height;
    const zoom=Math.min(4.5,w/(right-left+9*scale),h/(bottom-top+9*scale));
    const side=cx<plot.width/2?'right':'left';
    const edge=cy>plot.height*.62?'top':'bottom';
    if(lens.dataset.side!==side) lens.dataset.side=side;
    if(lens.dataset.edge!==edge) lens.dataset.edge=edge;
    const caption='第 '+team+' 队　半径 '+(radius/scale).toFixed(1)+' 米';
    if(by('radius').textContent!==caption)by('radius').textContent=caption;
    closeup.save();
    closeup.fillStyle='#091c26';
    closeup.fillRect(0,0,w,h);
    closeup.translate(w*.5,h*.5);
    closeup.scale(zoom,zoom);
    closeup.translate(-.5*(left+right),-.5*(top+bottom));
    closeup.globalAlpha=.59;
    if(satellite.naturalWidth)closeup.drawImage(satellite,0,0,plot.width,plot.height);
    if(!terrain.hidden&&terrain.naturalWidth)closeup.drawImage(terrain,0,0,plot.width,plot.height);
    closeup.globalAlpha=1;
    if(closed)barrier(closeup);
    closeup.save();
    closeup.beginPath();
    closeup.arc(cx,cy,radius,0,2*Math.PI);
    closeup.strokeStyle=inks[team-1];
    closeup.fillStyle=inks[team-1]+'19';
    closeup.lineWidth=2.4/zoom;
    closeup.setLineDash([10/zoom,6/zoom]);
    closeup.fill();closeup.stroke();
    closeup.restore();
    for(let i=first;i<first+10;i++)drawUnit(i,a,b,f,closeup,true);
    closeup.restore();
  }

  function barrier(ctx) {
    ctx.save();
    ctx.translate(xMap(32), yMap(0));
    ctx.fillStyle = '#8b3439db';
    ctx.fillRect(-22,-114,44,228);
    ctx.lineWidth = 6; ctx.strokeStyle = '#ffb7a1';
    for (let y=-100; y<110; y+=28) {
      ctx.beginPath(); ctx.moveTo(-18,y-8); ctx.lineTo(18,y+8); ctx.stroke();
    }
    ctx.restore();
  }

  const fmt = s => pad(Math.floor(s/60)) + ':' + pad(Math.floor(s%60)) + '.' + Math.floor(s*10 + 1e-6)%10;
  function paint() {
    const a = Math.min(run.frames-1, Math.floor(time*fps));
    const b = Math.min(run.frames-1, a+1), f = time*fps-a;
    const tick = Math.floor(time*30 + .001);
    pen.clearRect(0,0,plot.width,plot.height);
    const closed = run.barrierTick > 0 && tick >= run.barrierTick;
    if (closed) barrier(pen);
    const visits = Array(10).fill(0);
    let done = 0;
    for (let i=0; i<run.kinds.length; i++) {
      if (team && team !== Math.floor(i/10)+1) continue;
      for (let river=0; river<2; river++) {
        const p = run.passes[2*i+river];
        if (p && Math.floor(p/10) <= tick) visits[(5-p%10)*2 + river]++;
      }
      if (run.settled[i] && run.settled[i] <= tick) done++;
      drawUnit(i,a,b,f);
    }
    marker(-90,-6,'西','#86ecf2');
    for(let i=0;i<relays.length;i+=2)
      marker(relays[i],relays[i+1],String.fromCharCode(65+i/2),mode===0?'#fbd191':'#c5d1d4');
    if (mode) marker(run.goals[0], run.goals[1], '◎', '#a5f8f1');
    if (mode===3) marker(-35.5,-25,'▽','#ffd790');
    const status = (team ? `第 ${team} 队` : '全军') + `　落位 ${done} / ${team?10:80}` +
      (mode===2 ? (closed?'　中桥封闭':'　中桥畅通') : '');
    if (by('brief').textContent!==status) by('brief').textContent=status;
    cells.forEach((cell,i)=>{
      const value = mode===0 && i%2===1 ? '—' : String(visits[i]);
      if(cell.textContent!==value) cell.textContent=value;
    });
    follow(a,b,f,closed);
    scrub.value = time;
    by('clock').textContent = fmt(time);
  }
  function pause() {
    playing = false;
    cancelAnimationFrame(raf);
    play.textContent = time >= duration ? '↺' : '▶';
    play.setAttribute('aria-label',time >= duration ? '重播行军回放' : '播放行军回放');
  }
  function step(now) {
    if (!playing) return;
    time = Math.min(duration, time + Math.min(.12,(now-stamp)/1000)*Number(by('rate').value));
    stamp = now;
    paint();
    if (time < duration) raf=requestAnimationFrame(step);
    else pause();
  }
  function chooseRun(i) {
    mode=i; run=runs[i];
    data=new DataView(Uint8Array.from(atob(run.tracks),c=>c.charCodeAt(0)).buffer);
    const [title, name, desc, at] = scenarios[i];
    duration=(run.frames-1)/fps;
    time=at; pause();
    scrub.max=duration;
    by('orderCode').textContent=`${title}　/　${duration.toFixed(1)} 秒`;
    by('runName').textContent=name;
    by('runInfo').textContent=desc;
    all('[data-run]').forEach(b=>press(b,+b.dataset.run===i));
    pickTeam(0);
  }
  all('[data-run]').forEach(b=>b.onclick=()=>chooseRun(+b.dataset.run));
  by('back').onclick=()=>{time=0;pause();paint();};
  play.onclick=()=>{
    if (playing) return pause();
    reel.pause();
    if (time >= duration) time=0;
    playing=true; stamp=performance.now();
    play.textContent='Ⅱ';
    play.setAttribute('aria-label','暂停行军回放');
    raf=requestAnimationFrame(step);
  };
  scrub.oninput=()=>{time=+scrub.value;pause();paint();};
  document.addEventListener('visibilitychange',()=>{if(document.hidden)pause();});
  reel.addEventListener('play',pause);
  satellite.addEventListener('load',paint);
  terrain.addEventListener('load',paint);
  chooseRun(0);
})();
