"""Produce an offline frame-time timeline from checked benchmark CSV files.

python3 -B AgentScripts/reach_performance.py Logs/ReachFull2 Logs/ReachAgain
python3 -B AgentScripts/reach_performance.py --tide docs/Tide
Extra directories are independent repeats, never replacements for runs.
For the Tide release the first directory can also contain the Low,
Redirect and City CSV groups. The shared first redirect sample is displayed once.
"""
import argparse
import csv
import json
from pathlib import Path
import math

CASES = dict(tide='海陆开局', reach='四队开局', march='满编行军', redirect='连续改道',
             mass='持续交火', industry='多矿扩张', chart='战术地图')


def read(folder, name):
    with (folder / (name + '.csv')).open(encoding='utf8', newline='') as f:
        return list(csv.DictReader(f))


def collect(folder, trial, prefix='', tide=False):
    seconds = read(folder, prefix+'Windows')
    orders = read(folder, prefix+'Orders') if tide and (folder/(prefix+'Orders.csv')).exists() else []
    stages = read(folder, prefix+'Intervals') if tide else []
    for row in read(folder, prefix+'Benchmarks'):
        key = row['run']
        bins = [r for r in seconds if r['run'] == key]
        for src, dst in [('n','n'),('background','unfocused'),('missed','missed')]:
            if not bins or sum(int(b[src]) for b in bins) != int(row[dst]):
                raise ValueError(f'{folder}/{key} inconsistent {src}')
        if ([int(b['second']) for b in bins] != list(range(1,len(bins)+1))
                or abs(max(float(b['maxMs']) for b in bins)-float(row['maxms']))>.003
                or abs(sum(float(b['elapsedMs']) for b in bins)/1000-float(row['seconds']))>.02):
            raise ValueError(f'{folder}/{key} inconsistent time windows')
        data = {k:row[k] for k in ('system','quality','pixels','seconds','n','fps','low1','worst1s',
                                    'p99ms','maxms','missed','units','unfocused','streak')}
        data['name'] = CASES[row['result']]
        data['trial'] = trial
        data['bins'] = [[float(b[k]) for k in 'fps n missed maxMs background scale gapMeanMs simMeanMs sceneMeanMs'.split()]
                        for b in bins]
        if tide:
            if row['sector'] != 'Tide' or row['cap'] != '120':
                raise ValueError(f'{folder}/{key} requires a Tide 120 fps trial')
            samples = [r for r in orders if r['run'] == key]
            gaps = [r for r in stages if r['run'] == key]
            if (len(samples) != int(row['orders']) or not gaps
                    or max(float(g['ms']) for g in gaps) != float(row['maxms'])):
                raise ValueError(f'{folder}/{key} inconsistent orders/intervals')
            data['run'] = key
            data['orders'] = []
            data['stages'] = []
            for o in samples:
                slot = math.floor(float(o['seconds']))
                if (slot < 0 or slot >= len(bins) or int(o['side']) not in (0,1)
                        or float(o['frameMs']) > float(bins[slot]['maxMs']) + .002):
                    raise ValueError(f'{key} inconsistent dispatch second {slot+1}')
                data['orders'].append([slot, int(o['side']), int(o['commanded']),
                    float(o['costMs']), float(o['frameMs']), int(o['ticks']), float(o['simMs'])])
            for g in gaps:
                # Intervals report the *end* time. The per-second buckets use
                # the start, so reconcile rounding around exact second marks.
                ms = float(g['ms'])
                if ms <= 16.667:
                    continue
                start = float(g['at']) - ms / 1000
                candidates = [i for i,b in enumerate(bins) if i-.0006 <= start <= i+1.0006
                              and int(b['missed']) and float(b['maxMs']) >= ms-.002]
                if not candidates:
                    raise ValueError(f'{key} lost interval at {start}')
                slot = min(candidates, key=lambda i: abs(i+.5-start))
                data['stages'].append([slot, ms, float(g['input'])-float(g['end']),
                                       float(g['orderMs']), float(g['simMs'])])
            if prefix == 'Redirect' and key.startswith('turn'):
                data['trial'] = int(key[4:])
                data['name'] = '改道'
            elif prefix == 'City' and key.startswith('city'):
                data['trial'] = int(key[4:])
                data['name'] = '扩张短测'
            elif prefix == 'Low':
                data['trial'] = 1
        yield data


PAGE = r"""<!doctype html>
<html lang="zh-CN">
<meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>__BATTLE__ · 帧率实测</title>
<style>
:root{color-scheme:dark;--fg:#f0f6f6;--dim:#abc0ca;--aqua:#77eadd;--gold:#ffca73;--line:#284353}
*{box-sizing:border-box}body{margin:auto;max-width:1160px;padding:28px 4vw 44px;background:#09161f;color:var(--fg);
font:15px/1.65 system-ui,"PingFang SC",sans-serif;font-variant-numeric:tabular-nums}
a{color:var(--aqua)}a:hover{color:white}header{font-size:13px;display:flex;justify-content:space-between;gap:16px;
padding-bottom:14px;border-bottom:1px solid var(--line)}header span{color:var(--gold);letter-spacing:.12em}
h1{font-weight:600;font-size:clamp(24px,3.6vw,38px);margin:18px 0 0}p{margin:4px 0 18px;color:var(--dim)}
p#hardware{display:flex;flex-wrap:wrap;column-gap:18px;font-size:14px}p#hardware span,#window span{white-space:nowrap}
nav{display:flex;flex-wrap:wrap;gap:6px;margin:16px 0}button{font:inherit;font-size:14px;cursor:pointer;color:var(--dim);
background:none;border:1px solid var(--line);padding:7px 12px}button:hover{border-color:var(--aqua)}
button[aria-pressed=true]{color:#06141d;background:var(--aqua);border-color:var(--aqua);font-weight:600}
button:focus-visible,.plot:focus-visible{outline:2px solid var(--gold);outline-offset:3px}
nav button[data-repeat="1"]{border-left:3px solid var(--gold)}
#event:not(:empty){margin-top:6px;color:#e5f6ff;font-size:14px}
#event span{white-space:normal}
#next[hidden]{display:none}#next{font-size:13px;padding:2px 7px}
#next:disabled{cursor:default;opacity:.65}
.stats{display:grid;gap:14px 10px;grid-template-columns:repeat(6,1fr);margin:0;padding:14px 0;border-block:1px solid var(--line)}
dt,.note,#window,footer{font-size:13px;color:var(--dim)}dd{margin:3px 0 0;font-size:clamp(18px,2.15vw,26px);line-height:1.25}
strong{color:var(--gold);font-weight:600}figure{margin:19px 0 12px}
figcaption{display:flex;flex-wrap:wrap;gap:5px 20px;color:var(--dim);font-size:13px}
i{display:inline-block;width:12px;height:9px;background:var(--aqua);margin-right:6px}
.plot{height:200px;position:relative;background:#0c1f2a;margin:22px 0 0 33px;cursor:crosshair;touch-action:pan-y}
svg{display:block;width:100%;height:100%}.tick{position:absolute;font-size:12px;color:var(--dim);right:calc(100% + 7px);transform:translateY(-50%)}
.bar{position:absolute;bottom:0;top:0;background:#fff;width:1px;pointer-events:none;box-shadow:0 0 5px #002b3e}
.axis{display:flex;justify-content:space-between;font-size:12px;margin:24px 0 0 33px;color:var(--dim)}
.inspect{padding:12px 14px;border-left:2px solid var(--gold);background:#112532}
.inspect div{display:flex;gap:6px 18px;align-items:baseline;flex-wrap:wrap}
#window{margin-top:6px}#reset{margin-left:auto;padding:2px 7px;font-size:13px}section{margin:15px 0}
footer{border-top:1px solid var(--line);padding-top:14px}footer p{max-width:68em}
@media(max-width:690px){body{padding-top:16px}.stats{grid-template-columns:repeat(3,1fr)}
button{padding:6px 9px}.inspect{font-size:14px}p#hardware{display:grid;grid-template-columns:repeat(2,minmax(0,1fr));font-size:13px;column-gap:9px}.inspect div{gap:6px 12px}.plot{height:165px}nav{gap:5px}
#reset{margin-left:0}header span{letter-spacing:.04em}}
</style>
<header><span>寒峡行动　/　__BATTLE__</span><a href="index.html#chart">部署图 ↗</a></header>
<h1>__SUBJECT__</h1>
<p id="hardware"></p>
<nav aria-label="切换实测场景"></nav>
<dl class="stats" id="stats"></dl>
<figure>
<figcaption><span><i></i>每秒平均帧率</span><span><i style="background:var(--gold)"></i>平均低于 60</span><span><i style="background:#ff8b74"></i>含超过 16.667 毫秒的帧</span><span><i style="background:#60798c"></i>含后台时间</span>__ORDERS__</figcaption>
<div class="plot" role="slider" tabindex="0" aria-label="按秒检查帧率" aria-valuemin="1">
<span class="tick" style="top:0">120</span><span class="tick" style="top:50%">60</span><span class="tick" style="top:100%">0</span>
<svg aria-hidden="true" preserveAspectRatio="none"></svg><div class="bar"></div>
</div>
<div class="axis"></div>
</figure>
<div class="inspect"><div><strong id="stamp"></strong><span id="value"></span><span id="peak"></span><button id="reset">定位最长帧</button><button id="next" hidden>下一处超时</button></div>
<div id="window"></div><div id="event"></div></div>
<section class="note" id="desc"></section>
<footer>
<p>指向或轻触时间轴查看对应秒，左右键逐秒移动。图中以帧开始时刻分段，最后一帧可能跨过秒线。每段平均帧率用该段帧数除以这些帧的实际总耗时。最低一秒采用连续滑动窗口，可能低于图上任何整秒的平均值。1% 低帧由最慢 1% 的帧间隔均值换算。帧间等待从本帧结束量到下一次输入更新，可能含限帧和系统调度时间。</p>
<p>每场在独立程序中预热 5 秒。统计涵盖窗口切到后台的时间。__METHOD__数据仅代表这台机器。<a href="Benchmarks.csv">首轮实测</a>　<a href="Windows.csv">逐秒数据</a>　<a href="Orders.csv">指令耗时</a>　<a href="Intervals.csv">慢帧分段</a></p>
</footer>
<script>
'use strict';
const runs=__DATA__, $=id=>document.getElementById(id);
const nav=document.querySelector('nav'),plot=document.querySelector('.plot');
let index=0,selected=0,longest=0;
function labels(id,values){
  $(id).replaceChildren(...values.map(value=>{const s=document.createElement('span');s.textContent=value;return s;}));
}
function read(i){
  const bins=runs[index].bins;
  selected=Math.max(0,Math.min(i,bins.length-1));
  const [fps,n,missed,ms,bg,scale,gap,sim,scene]=bins[selected];
  $('stamp').textContent='第 '+(selected+1)+' 秒';
  $('value').textContent=fps.toFixed(2)+' 帧/秒　'+missed+' / '+n+' 帧超预算';
  $('peak').textContent='最长 '+ms.toFixed(3)+' 毫秒';
  labels('window',['平均模拟 '+sim.toFixed(3)+' ms','场景 '+scene.toFixed(3)+' ms','帧间等待 '+gap.toFixed(3)+' ms','渲染比例 '+Math.round(scale*100)+'%','后台 '+bg+' 帧']);
  const points=runs[index].orders||[],events=[];
  for(const [at,side,count,order,frame,ticks,cost] of points)if(at===selected){
    events.push((side?'红方':'蓝方')+'调动 '+count+' 个单位　发令 '+order.toFixed(3)+' ms　模拟 '+ticks+' 步 / '+cost.toFixed(3)+' ms　整帧 '+frame.toFixed(3)+' ms');
  }
  for(const [at,duration,gapMs,order,logic] of runs[index].stages||[])if(at===selected&&order===0){
    events.push('超时帧 '+duration.toFixed(3)+' ms　帧间等待 '+gapMs.toFixed(3)+' ms　模拟 '+logic.toFixed(3)+' ms');
  }
  labels('event',events);
  plot.querySelector('.bar').style.left=100*(selected+.5)/bins.length+'%';
  plot.setAttribute('aria-valuenow',selected+1);
  plot.setAttribute('aria-valuetext',$('stamp').textContent+'，'+$('value').textContent+'，'+$('peak').textContent);
}
function draw(i){
  index=i;
  const r=runs[i],n=r.bins.length;
  [...nav.children].forEach((b,j)=>b.setAttribute('aria-pressed',i===j));
  labels('hardware',[r.system,r.pixels.replace('x',' × '),r.quality+'画质','帧率上限 120',r.seconds+' 秒',r.units.replace('-','–')+' 个移动单位']);
  $('next').hidden=!r.stages;
  $('next').disabled=!r.bins.some(b=>b[2]);
  const columns=['平均帧率','1% 低帧','最低一秒','P99 毫秒','最长毫秒','超预算帧数'];
  const stats=[r.fps,r.low1,r.worst1s,r.p99ms,r.maxms,r.missed];
  $('stats').replaceChildren();
  columns.forEach((label,i)=>{
    const box=document.createElement('div'),term=document.createElement('dt'),value=document.createElement('dd');
    term.textContent=label;
    value.textContent=stats[i];
    if(i<3&&+stats[i]<60)value.style.color='var(--gold)';
    box.append(term,value);$('stats').append(box);
  });
  plot.setAttribute('aria-valuemax',n);
  let bg='',bars='',marks='';
  const line=(x,y,height,fill)=>'<rect x="'+x+'" y="'+y+'" width="1.01" height="'+height+'" fill="'+fill+'"/>';
  longest=0;
  r.bins.forEach(([fps,count,missed,ms,back],j)=>{
    if(ms>r.bins[longest][3]) longest=j;
    const h=Math.min(120,fps),y=120-h;
    if(back)bg+=line(j,0,128,'#435669');
    bars+=line(j,y,h,fps>=60?'#428a91':'#ffca73');
    marks+=line(j,y,Math.min(1.7,h),fps>=60?'#77eadd':'#ffca73');
    if(missed)marks+=line(j,123,4,'#ff8b74');
    if(back)marks+=line(j,130,3,'#8fa9ba');
  });
  for(const [at] of r.orders||[])marks+=line(at,117,3,'#ffdc87');
  const svg=plot.querySelector('svg');
  svg.setAttribute('viewBox','0 0 '+n+' 120');
  svg.style.overflow='visible';
  svg.innerHTML=bg+'<g opacity=".44">'+bars+'</g>'+marks+'<path d="M0 60 H'+n+'" stroke="#f5cf95" stroke-width="1.1" stroke-dasharray="5 4" vector-effect="non-scaling-stroke"/>';
  document.querySelector('.axis').innerHTML=[0,.25,.5,.75,1].map(t=>'<span>'+Math.round(t*n)+'s</span>').join('');
  $('desc').textContent=r.name+'　/　共 '+Number(r.n).toLocaleString('zh-CN')+' 帧，'+(100*r.missed/r.n).toFixed(3)+'% 超过单帧预算。最长连续 '+r.streak+' 帧超时。整场有 '+Number(r.unfocused).toLocaleString('zh-CN')+' 帧处在后台。';
  read(longest);
}
runs.forEach((r,i)=>{
  const b=document.createElement('button');
  b.textContent=['改道','扩张短测'].includes(r.name)?r.name+'第 '+r.trial+' 轮':(r.pixels!==runs[0].pixels?r.pixels.split('x')[1]+'p · ':r.trial?'复测 '+r.trial+' · ':'')+r.name;
  b.dataset.repeat=r.trial?'1':'0';
  b.addEventListener('click',()=>draw(i));
  nav.appendChild(b);
});
function show(e){
  const box=plot.getBoundingClientRect();
  read(Math.floor((e.clientX-box.left)/box.width*runs[index].bins.length));
}
plot.addEventListener('pointermove',show);
plot.addEventListener('pointerdown',show);
plot.addEventListener('keydown',e=>{
  const keys={ArrowLeft:selected-1,ArrowRight:selected+1,ArrowDown:selected-1,ArrowUp:selected+1,Home:0,End:runs[index].bins.length-1};
  if(Object.hasOwn(keys,e.key)){e.preventDefault();read(keys[e.key]);}
});
$('reset').addEventListener('click',()=>read(longest));
$('next').addEventListener('click',()=>{
  const bins=runs[index].bins;
  for(let offset=1;offset<=bins.length;offset++){
    const at=(selected+offset)%bins.length;
    if(bins[at][2]){read(at);break;}
  }
});
draw(0);
</script>
</html>"""


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('folder', type=Path, nargs='+')
    parser.add_argument('--output', type=Path)
    parser.add_argument('--tide', action='store_true', help='Show naval trials and dispatch timing')
    args = parser.parse_args()
    if args.output is None:
        args.output = Path('docs/Tide/frames.html' if args.tide else 'docs/Reach/frames.html')
    data = [case for i,folder in enumerate(args.folder) for case in collect(folder,i,tide=args.tide)]
    if args.tide and len(args.folder) == 1:
        for group in ('Low', 'Redirect', 'City'):
            if (args.folder[0]/(group+'Benchmarks.csv')).exists():
                for case in collect(args.folder[0], 0, group, True):
                    if group == 'Redirect' and case['run'] == 'redirect' and case in data:
                        continue
                    data.append(case)
    if not data:
        parser.error('No measured windows')
    payload = json.dumps(data,ensure_ascii=False,allow_nan=False,separators=(',',':')).replace('<', r'\u003c')
    title = '潮门三角洲' if args.tide else '回澜群岬'
    subject = '海陆交战与扩张帧率' if args.tide else '满编行军与交火帧率'
    method = ('时间轴下缘的金色标记表示整军发令。选中该秒可查看发令与整帧各自用时。'
              '点击「下一处超时」跳到下一个超过单帧预算的时间段。流畅档、改道复测与扩张短测单列。'
              if args.tide else '高分辨率补测与首轮分别列出，')
    orders = '<span><i style="background:#ffdc87"></i>整军发令</span>' if args.tide else ''
    page = PAGE.replace('__ORDERS__',orders).replace('__BATTLE__',title).replace('__SUBJECT__',subject).replace('__METHOD__',method)
    args.output.write_text(page.replace('__DATA__',payload)+'\n',encoding='utf8')
    print(args.output,len(data),'cases',sum(len(case['bins']) for case in data),'windows')


if __name__ == '__main__':
    main()
