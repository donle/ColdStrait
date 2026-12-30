'use strict'

const films = {
  Orders: {
    title: '32 秒编队演练', still: 'Keys',
    note: '编队演练从半速开始，按 T 恢复常速。短片右下角的按键说明只在演示中出现。',
    cues: [[0,'打开指挥手册'],[2.9,'召回第一队，另存第四队'],[6.52,'Y 设增援旗点'],[8.87,'J 集合现有部队'],[11,'第二队巡逻北路'],[14.25,'第三队原地坚守'],[16.6,'第四队进攻中线'],[21.15,'用指令盘指定巡逻'],[25.7,'全选与全军集合']]
  },
  Review: {
    title: '46 秒战场速览', still: 'Battle',
    note: '取自独立试玩版。镜头和指令由脚本编排，渡轮片段从第二章第 75 秒切入。片中有倍速与慢速切换，视频帧率不代表游戏实测帧率。',
    cues: [[0,'主菜单与自定义对战'],[4.33,'三队开局，八向指令盘'],[8,'分兵与补充兵力'],[13.1,'全屏战术地图'],[15,'白脊隘口近战与俯瞰'],[19.6,'战役简报与白鸥号'],[25.48,'主战坦克与步兵动作'],[32.88,'余烬港争夺战']]
  }
}

// 组名、经典指令、WASD 指令、名称、说明。留空表示两种方案共用。
const commands = [
  ['编队','1–9 / 0','','召回编队','单按选中成员，连按两次让镜头聚焦。0 号空着时按 0 可俯瞰。'],
  ['编队','Ctrl + 数字','','保存或替换','建筑也可以单独编组。没有选择时使用此操作清空该队。'],
  ['编队','Shift + 数字','','增加队员','把选中单位加入该队，同时保留原来的队籍。'],
  ['编队','Ctrl + Shift + 数字','','移出队员','仅从指定队伍移除选中单位。'],
  ['编队','Alt + 数字','','独立编队','另立独立队伍，并将选中单位从其他队伍移出。'],
  ['编队','Alt + Shift + 数字','','转入已有队伍','加入目标队伍并从其他队伍移出。原有队员保留。'],
  ['编队','F / F2','F','全选作战部队','连按聚焦，采矿车保持工作。'],
  ['编队','I','','选空闲部队','快速找出闲置的作战单位。坚守中的部队不算空闲。'],
  ['编队','Ctrl + 左击','','选同类单位','也可双击。同一屏幕内的同类友军会被选中。'],
  ['编队','Shift + 左击','','增减选择','按住 Shift 框选时追加部队。点兵种头像筛选，Shift 点头像可移除该类。'],
  ['集结','Y','','设置共用集结点','再左击地面。所有后续生产的步兵和战车服从此旗，原分路同时重置。'],
  ['集结','Shift + Y','','清除所有集结点','同时撤去共用旗和分路旗。'],
  ['集结','兵营或车厂 + R','','设置分路旗','选中生产建筑，按 R 后左击目的地，也能直接右击地面。同类建筑共享路线。'],
  ['集结','Shift + R','','恢复默认集结点','需选中兵营或车厂。仅重置当前分路。'],
  ['集结','J','','集合已部署部队','有旗时按各自路线集结，缺旗时点地补设，保留已有分路。未选部队时集合全军，矿车不参与。'],
  ['集结','Ctrl + J','','全军集合','忽略当前选择，步兵和战车各自向对应旗点行军。'],
  ['战术','右击','','移动或集火','右击地面移动，右击可见敌方集火。瞄准时右击取消。'],
  ['战术','Shift + 右击','','排入后续指令','最多追加 8 个节点。按住 Shift 也能连续放置进攻和巡逻点。'],
  ['战术','A','G','进攻移动','左击目的地，行进中遇敌开火。'],
  ['战术','M','','直接移动','左击目的地，优先到达指定位置。'],
  ['战术','P','L','往返巡逻','沿起点和指定点往返，接敌时还击。按住 Shift 逐次点击可扩展路线。'],
  ['战术','H','N','原地坚守','站定射击，友军通行时也保持阵位。'],
  ['战术','S','X','停止','清空路径和后续指令，解除巡逻或坚守。'],
  ['战术','R','','指令盘','选中部队时，在目的地按 R 打开，左击扇区即可下令。选中生产建筑时 R 用于分路。'],
  ['战术','C','','行进队形','在楔形、横队、纵队之间切换。进攻、移动和巡逻可预览落位。'],
  ['战术','V / Z','','侦察与抢修','V 照亮一片区域 10 秒。Z 为范围内的友军恢复 35% 耐久。'],
  ['战术','Alt','','查看射程','按住查看单位或建筑的有效射程或视野。'],
  ['战术','K','K / H','跳到遇袭地点','快速定位最近遭袭的建筑或矿车。'],
  ['战术','B / U','','建造与生产','点生产队列中的项目可以撤回对应订单。'],
  ['镜头','方向键','W A S D','平移镜头','也可以按住鼠标中键拖动。'],
  ['镜头','Q / E','','旋转视角','滚轮缩放到鼠标指向的位置。'],
  ['镜头','空格 / Home','','定位基地或全岛','空格回基地，Home 俯瞰完整战场。'],
  ['镜头','Tab','','战术地图','左击移动镜头，右击进攻。也可以先选择指令，再到大地图指定位置。'],
  ['系统','Esc','Esc / P','取消或暂停','单人局可以打开菜单保存。联机中打开菜单不会暂停。'],
  ['系统','T','','调整速度','单人对局和回放按常速、两倍、半速顺序循环。'],
  ['系统','F1','','指挥手册','切换键位、设置画面与音量。在主菜单打开手册可进入编队演练。'],
  ['系统','F3','','帧率和渲染比例','切换实时监测。自动画质根据负载调整战场分辨率。'],
  ['系统','F4','F4 / F2','面板大小','循环切换紧凑、标准、放大。'],
]
const pictures = [
  ['Tactical20','开局 · 断崖矿区'],['Select20','全选 20 个作战单位'],['Deployment','白脊隘口 · 30 个单位与一辆矿车'],
  ['HoverPatrol','在目的地开启巡逻指令盘'],['PatrolTrip','巡逻路线预览'],['ChainLine','追加行进路线'],
  ['Map','全屏战术地图'],['Supply','生产面板与队列'],['SiteRange','放置炮台与射程预览'],
  ['Host','双人对战 · 房主视角'],['Guest','双人对战 · 加入方视角'],['Battle','余烬港 · 中线交火'],
  ['Garage','枪骑主战坦克'],['Boreal','北极星主战坦克'],['Rifle','海岸步兵 · 实机射击动作'],
  ['Campaign','白鸥号行动 · 第一章'],['StoryHarbour','最后一班 · 撤离任务'],['Overview','全岛俯瞰']
]
const extras = [
  ['HotGroups','选择部队后按住 Ctrl，查看空余编队位。'],['RouteBanner','步兵沿绿色共用旗集结，车辆单独走金色分路。'],
  ['Choice','开战前选择地图、兵力与难度。'],['Vessel','点击上方白鸥号标记跟船。']
]
const by = id => document.getElementById(id)
const $all = selector => [...document.querySelectorAll(selector)]
const make = (type,text='') => {
  const el=document.createElement(type)
  el.textContent=text
  return el
}
const video=by('screen')
let film='Orders'
function markCue() {
  const cues=films[film].cues
  const index=cues.reduce((best,cue,i)=>video.currentTime>=cue[0]?i:best,0)
  Array.from(by('chapters').children).forEach((b,i)=>b.setAttribute('aria-current',String(index===i)))
}
function selectFilm(name) {
  const clip=films[name]
  if(film!==name){
    video.pause()
    film=name
    video.poster=clip.still+'.jpg'
    video.src=name+'-web.mp4'
    video.setAttribute('aria-label',clip.title)
    video.load()
  }
  $all('[data-film]').forEach(b=>b.setAttribute('aria-pressed',String(b.dataset.film===name)))
  by('raw').href=name+'-web.mp4'
  by('note').textContent=clip.note
  by('chapters').replaceChildren()
  for (const [t,what] of clip.cues){
    const cue=make('button',what)
    cue.prepend(make('span','00:'+String(Math.floor(t)).padStart(2,'0')))
    cue.onclick=()=>{
      video.currentTime=t
      video.play().catch(()=>{by('note').textContent='请在播放器上点播放，或使用「单独播放」。'})
      if (video.getBoundingClientRect().top<0) video.scrollIntoView({block:'nearest'})
    }
    by('chapters').append(cue)
  }
  markCue()
}
$all('[data-film]').forEach(b=>b.onclick=()=>selectFilm(b.dataset.film))
video.addEventListener('timeupdate',markCue)
video.addEventListener('seeking',markCue)
selectFilm(film)
by('playOrders').onclick=()=>{
  selectFilm('Orders')
  video.currentTime=0
  video.play().catch(()=>{by('note').textContent='请在播放器上点播放，或使用「单独播放」。'})
}

let topic='编队',layout=0
const search=by('query')
const buttons=new Map()
for(const name of ['全部',...new Set(commands.map(row=>row[0]))]){
  const b=make('button',name)
  b.onclick=()=>{topic=name;search.value='';showKeys()}
  by('topics').append(b)
  buttons.set(name,b)
}
const normalize = s => s.toLowerCase().replaceAll('⌘','ctrl').replaceAll('option','alt').replace(/\s/g,'')
function showKeys(){
  const needle=normalize(search.value)
  const box=by('rows')
  box.replaceChildren()
  for(const [name,b] of buttons) b.setAttribute('aria-pressed',String((needle?'全部':topic)===name))
  $all('[data-layout]').forEach(b=>b.setAttribute('aria-pressed',String(+b.dataset.layout===layout)))
  for(const [cat,primary,alternate,title,note] of commands){
    const keys=layout===0||!alternate?primary:alternate
    const tokens=keys.split(/([+/])/g).map(token=>token.trim())
    const match=needle.length===1&&/[a-z]/.test(needle)?
        tokens.some(key=>normalize(key)===needle||key.split(' ').some(ch=>normalize(ch)===needle)):
        [cat,title,note,keys].some(s=>normalize(s).includes(needle))
    if(needle?!match:topic!=='全部'&&topic!==cat) continue
    const row=make('article')
    const chord=make('div')
    chord.className='chord'
    for (const token of tokens) chord.append(token==='+'||token==='/'?token:make('kbd',token))
    row.append(chord,make('strong',title),make('p',note))
    box.append(row)
  }
  if(!box.childElementCount)box.append(make('p','没有找到这项指令。可尝试另一套键位，或输入“集合”。'))
}
$all('[data-layout]').forEach(b=>b.onclick=()=>{layout=Number(b.dataset.layout);showKeys()})
search.addEventListener('input',showKeys)
showKeys()

const allPictures=pictures.concat(extras)
const viewer=by('viewer')
let current=0
function view(i) {
  current=(i+allPictures.length)%allPictures.length
  const [file,label]=allPictures[current]
  by('big').src=file+'.jpg'
  by('big').alt=label
  by('legend').textContent=label
  if(!viewer.open)viewer.showModal()
}
for (const [file,label] of pictures){
  const figure=make('figure')
  const b=make('button')
  b.dataset.pic=file
  const img=make('img')
  img.alt=label
  img.loading='lazy'
  img.src=file+'.jpg'
  b.append(img)
  figure.append(b,make('figcaption',label))
  by('pictures').append(figure)
}
$all('[data-pic]').forEach(b=>b.onclick=()=>view(allPictures.findIndex(([key])=>key===b.dataset.pic)))
by('next').onclick=()=>view(current+1)
by('back').onclick=()=>view(current-1)
viewer.addEventListener('keydown',event=>{
  if(event.key==='ArrowLeft')view(current-1)
  if(event.key==='ArrowRight')view(current+1)
})
viewer.addEventListener('click',e=>{if(e.target===viewer)viewer.close()})
