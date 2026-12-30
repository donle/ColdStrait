"""Regenerate one landscape A4 command card. Select --tide, --reach or --estuary for the large maps."""
import argparse
from pathlib import Path
from reportlab.lib.colors import HexColor
from reportlab.lib.pagesizes import A4, landscape
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.pdfgen.canvas import Canvas

for weight in ["Light","Medium"]:
    pdfmetrics.registerFont(TTFont(weight,"/System/Library/Fonts/STHeiti "+weight+".ttc",subfontIndex=1))
pdfmetrics.registerFont(TTFont("DIN","/System/Library/Fonts/Supplemental/Arial Bold.ttf"))

parser = argparse.ArgumentParser(description=__doc__)
release=parser.add_mutually_exclusive_group()
release.add_argument("--estuary",action="store_true",help="Create the 0.3.0 Estuary card")
release.add_argument("--reach",action="store_true",help="Create the 0.4.0 Reach card")
release.add_argument("--tide",action="store_true",help="Create the 0.5.0 Tide card")
options=parser.parse_args()
tide=options.tide
estuary,reach=options.estuary,options.reach
edition="Tide" if tide else "Reach" if reach else "Estuary" if estuary else "Whiteout"
page = Path(f"docs/reference/{edition}-Commands.pdf")
page.parent.mkdir(parents=True,exist_ok=True)
W,H=landscape(A4)
c=Canvas(str(page),pagesize=(W,H),pageCompression=1)
title="潮门三角洲海陆指令卡" if tide else "回澜群岬指挥速查卡" if reach else "双汊湾指挥速查卡" if estuary else "编队与集结速查卡"
c.setTitle("寒峡行动 · "+title)
c.setAuthor("寒峡行动")
navy="#102532"
teal="#06676D"
soft="#48616C"
ice="#D9F2F1"
line="#CFDCE0"
gold="#FAC169"
white="#FFFFFF"
fog="#F0F5F6"
def label(x,y,s,size=11,font="Medium",color=navy,limit=None,centre=False):
    width=pdfmetrics.stringWidth(s,font,size)
    if limit and width>limit:
        size*=limit/width
        assert size>=9,(s,size)
        width=pdfmetrics.stringWidth(s,font,size)
    gaps=[ch for ch in s if ord(ch) not in pdfmetrics.getFont(font).face.charWidths]
    assert not gaps,(s,gaps)
    c.setFillColor(HexColor(color))
    c.setFont(font,size)
    c.drawString(x-width/2 if centre else x,H-y,s)
def rect(x,y,w,h,color):
    c.setFillColor(HexColor(color))
    c.rect(x,H-y-h,w,h,fill=1,stroke=0)
def path(pts,shade):
    p=c.beginPath()
    p.moveTo(pts[0][0],H-pts[0][1])
    for x,y in pts[1:]:p.lineTo(x,H-y)
    p.close()
    c.setFillColor(HexColor(shade))
    c.drawPath(p,fill=1,stroke=0)
def bar(x,y,n,title,note):
    path([(x,y),(x+col-7,y),(x+col,y+7),(x+col,y+24),(x,y+24)],navy)
    rect(x,y,33,24,gold)
    label(x+16.5,y+16,n,11,"DIN",navy,centre=True)
    label(x+45,y+16.5,title,12,"Medium",white)
    label(x+col-104,y+15.8,note,9,"Light",ice,97)
def key(x,y,w,s):
    rect(x,y,w,15.3,line)
    rect(x+.6,y+.6,w-1.2,13.3,white)
    label(x+w/2,y+11,s,10.15,"Medium",teal,w-5,True)
def pair(x,y,items,w=113):
    for i,(a,b) in enumerate(items):
        yy=y+20.25*i
        if not i%2:rect(x,yy,col,20.25,fog)
        if a=='':continue
        key(x+7,yy+2.4,w,a)
        label(x+w+19,yy+13.6,b,10.55,"Light",navy,col-w-27)
    rect(x,y+len(items)*20.25,col,.65,line)
left=27
col=(W-74)/2
right=W-left-col
for y,fill in [(20,"#D48719"),(30,teal)]:
    path([(left,y+9),(left+15,y),(left+30,y+9),(left+30,y+15),(left+15,y+6),(left,y+15)],fill)
label(70,42,"寒峡行动",23,"Medium")
label(177,42,title,19,"Light",teal)
label(70,57,"COLD STRAIT     /     TIDEMOUTH       0.5.0" if tide else "COLD STRAIT     /     TIDAL REACH       0.4.0" if reach else "COLD STRAIT     /     ESTUARY       0.3.0" if estuary else "COLD STRAIT     /     WHITEOUT      0.2.0",8.8,"DIN",soft)
label(W-290,32,"主菜单　F1 海战演练　/　F8 油田争夺" if tide else "主菜单　F7 自由部署　/　Enter 随机开战" if reach else "主菜单　F6 会战接管　/　F1 练习开矿" if estuary else "在主菜单按 F1，点右上角「编队演练」",12,"Medium",teal,257)
label(W-290,52,"Mac 上可用 ⌘ 代替 Ctrl，Option 代替 Alt",10.2,"Light",soft,253)
if tide:
    bar(left,75,"01","舰队出动","开局舰艇编入 9 队")
    pair(left,102,[
        ("9 / F6","选开局舰队 / 全选舰队，连按两次聚焦"),
        ("F7 / F8","轮巡船坞 / 打开海军面板造船和建平台"),
        ("Alt+F / Alt+B / Alt+U","分别替代对战中的 F6、F7、F8"),
        ("舰艇右击金环","抵达时支付 650 建采油台，注意电力"),
        ("右击己方登陆艇","选步兵或战车。按 Alt 右击可分配给多艘艇"),
        ("载兵艇右击陆地","靠岸卸载。点内陆可继续攻向目标"),
        ("登陆艇 + Alt + O","点海岸远征建港，抵达支付 760，载兵自动登陆"),
        ("舰队 + R","打开指令盘，选择开采、登陆或建港"),
        ("Tab / 按住 Alt","海图右击可下令 / 叠加桥梁、浅滩与地形")])
    bar(left,299,"02","编队与集结","增援优先走独立旗")
    pair(left,326,[
        ("左击 / 拖框","点选 / 框选。双击单位选中屏幕内同类"),
        ("Ctrl + 数字","保存编队。数字召回，Shift + 数字追加成员"),
        ("右键拖动 / C","定队形朝向 / 切换楔形、横队、纵队"),
        ("Shift + 右击","追加路点，最多 8 个。海陆分别寻路"),
        ("选船坞 + R","点击水面设舰队旗，Shift + R 清除"),
        ("Alt + R / 加 Shift","只设这座船坞的独立旗 / 恢复舰队旗"),
        ("J / Ctrl + J","选中部队按旗集结 / 全部陆军回到各自旗点")])
else:
    bar(left,75,"01","选兵与编队","数字键 1 至 9 和 0")
    pair(left,102,[
        ("左击 / 拖框","选中友军，按住 Shift 点选增减，框选追加"),
        ("Ctrl + 左击","选择屏幕内同类单位，也可双击友军"),
        ("Ctrl + 数字","保存或替换该队。未选中时清空该队"),
        ("数字 / 连按两次","召回编队 / 镜头对准全队"),
        ("Shift + 数字","加入该队，同时保留原有编队"),
        ("Ctrl + Shift + 数字","只将选中单位移出指定队伍"),
        ("Alt + 数字","脱离旧队，单独编成新队"),
        ("Alt + Shift + 数字","脱离旧队，转入已有队伍"),
        ("F / I","全选作战部队 / 选空闲部队。矿车继续采矿")])
    if reach:
        bar(left,299,"02","部队与增援","独立旗优先于兵种旗")
        pair(left,326,[
            ("右键拖动 / C","定中心与朝向 / 切换楔形、横队、纵队"),
            ("R / Shift + 右击","选兵开指令盘 / 追加路线，最多 8 个节点"),
            ("Y / Shift + Y","统一全部集结点并覆盖分路 / 清空所有旗"),
            ("兵营或车厂 + R","设置步兵或战车旗。Shift + R 重置兵种旗"),
            ("Alt + R / 加 Shift","只设所选建筑的独立旗 / 还原兵种路线"),
            ("J / Ctrl + J","所选部队 / 全军按旗集合，缺旗时补设"),
            ("Tab / 按住 Ctrl","战术图上右击进攻 / 连续下令不关图")])
    elif estuary:
        bar(left,299,"02","队形与集结","步兵、战车可分路")
        pair(left,326,[
            ("右键拖动 / C","指定落点和朝向 / 切换楔形、横队、纵队"),
            ("R / Shift + 右击","指令盘 / 追加路线，最多 8 个节点"),
            ("Y / Shift + Y","设置统一旗点并覆盖分路 / 清空所有旗点"),
            ("兵营或车厂 + 右击","给同类生产建筑设分路。Shift + R 重置该分路"),
            ("J / Ctrl + J","选中部队 / 全军按旗集合，缺旗时点地补设"),
            ("Tab / 按住 Alt","战术地图 / 叠加地形。地图上右击是进攻移动"),
            ("图上数字 / Ctrl","切队 / 按住 Ctrl 下令不关图。关图后可存队")])
    else:
        bar(left,299,"02","集结与分路","生产建筑可单独编组")
        pair(left,326,[
            ("Y → 左击","统一设置增援集结点，会覆盖分路"),
            ("选生产建筑 → 右击","只设本类增援路线。也可先按 R 再左击"),
            ("J","选中队伍按旗集合。缺旗时点地补设，保留分路"),
            ("Ctrl + J","全军集合。未选中部队时按 J 也可全军集合"),
            ("Shift + R","选中兵营或车厂，重置该分路"),
            ("Shift + Y","清空所有集结点"),
            ("Shift + 右击","在当前指令后排入后续任务，最多追加 8 个节点")])
bar(right,75,"03","战术与键位","F1 左下角切换键位")
rect(right,102,col,20.25,ice)
for dx,name in [(12,"动作"),(210,"经典指令"),(308,"WASD 镜头")]:
    label(right+dx,115.5,name,10,"Medium",teal,centre=dx>50)
for i,(a,b,d) in enumerate([
    ("进攻移动 / 直接移动","A / M","G / M"),
    ("坚守还击 / 停止清空路线","H / S","N / X"),
    ("巡逻，可按住 Shift 扩展路线","P","L"),
    ("全选陆军，连按聚焦" if tide else "全选作战部队，连按聚焦","F 或 F2","F"),
    ("定位近期遇袭点","K","K 或 H"),
    ("平移镜头，也可按中键拖动","方向键","W A S D"),
    ("取消当前操作或暂停","Esc","Esc 或 P"),
    ("切换面板大小","F4","F4 或 F2")]):
    yy=122.25+20.25*i
    if i%2:rect(right,yy,col,20.25,fog)
    label(right+11,yy+13.6,a,10.5,"Light",navy,149)
    key(right+169,yy+2.4,82,b)
    key(right+267,yy+2.4,82,d)
rect(right,284.25,col,.65,line)
if tide:
    bar(right,299,"04","战场与经济","船坞向同岸延伸 26 米")
    pair(right,326,[
        ("B / U","建造 / 生产。建雷达后可造远程炮舰"),
        ("陆军 + O","点金色菱形开矿，预付 920，完工送矿车"),
        ("陆军 + Shift + O","点空地预付 920 设哨，完工后同岸扩建"),
        ("V / Z / K","侦察 / 抢修 / 定位遇袭点"),
        ("空格 / Home","回基地 / 俯瞰地图。滚轮缩放，Q、E 旋转"),
        ("T / Shift + T","变速 / 单人暂停布令，按 Enter 继续"),
        ("F1 / F3 / F4 / Esc","手册 / 帧率 / 面板大小 / 战局菜单")])
    rect(left,483,W-2*left,1,teal)
    label(left,503,"抢占油田",12,"Medium",teal)
    label(left+74,503,"主菜单按 F8。每座通电采油台每 5 秒交付 1 批原油，收入 90。先到 40 批且领先即可获胜，也可摧毁敌方指挥部。",10,"Light",soft)
    stages=[("1","我方西岬"),("Shift + 5","对手南湾"),("Shift + Enter","先布令"),("9","选开局舰队"),("右击 01 号油田","派艇开采"),("Enter","开始战斗"),("F7","选造鱼雷艇")]
elif reach:
    bar(right,299,"04","前哨与分矿","两种行动各预付 920")
    pair(right,326,[
        ("选兵 → O → 左击","派队开矿，点金色矿脉。完工送矿车"),
        ("选兵 → Shift + O","派队设哨，点空地。完工后同岸扩建 36 米"),
        ("B / U","建造 / 生产。选定兵营或车厂可指定出厂点"),
        ("F5 / Shift + 空格","轮巡矿区 / 轮巡前哨与雷达，空格回主基地"),
        ("V / Z / K","侦察 / 抢修 / 定位遇袭点"),
        ("Home / 滚轮","俯瞰全图 / 缩放到指针位置。Q、E 旋转镜头"),
        ("T / F3 / F4","切换单人速度 / 显示帧率 / 调整面板大小")],109)
    rect(left,483,W-2*left,1,teal)
    label(left,503,"北岭出发",12,"Medium",teal)
    label(left+74,503,"主菜单按 F7。单人可按 Shift + Enter 先布令。战斗中按 Shift + T 暂停战局并下令，再按 Enter 继续。",10,"Light",soft)
    stages=[("3","我方北岭"),("Shift + 8","对手南湾"),("Shift + Enter","先布令"),("1 → Shift + O","点西岬空地"),("2 → O","点 15 号富矿"),("Enter","同时出发"),("Shift + 空格","查看前哨")]
elif estuary:
    bar(right,299,"04","分矿与前沿生产","两套键位通用")
    pair(right,326,[
        ("O → 左击矿脉","选兵护送，预付 920。开工前重复操作可退款"),
        ("F5 / 矿车右击矿脉","轮巡矿站 / 改派矿车。普通矿每车 340，富矿 510"),
        ("B / U","建造 / 生产。选定建筑再训练，可指定出厂位置"),
        ("Shift + 点击兵种","批量训练，最多 5 个单位。点队列可撤单退款"),
        ("V / Z / K","空中侦察 / 区域抢修 / 跳到最近遇袭点"),
        ("空格 / Home / 滚轮","回基地 / 俯瞰全图 / 指针处缩放。Q、E 转向"),
        ("T / F3 / F4","切换单人速度 / 显示帧率 / 调整面板大小")],109)
    rect(left,483,W-2*left,1,teal)
    label(left,503,"抢占桥头",12,"Medium",teal)
    label(left+74,503,"快速开战 · 经典键位   /   第一队开设分矿，第二队掩护。每座熔炼厂完工送一辆矿车，再补一辆即可满采。",10,"Light",soft)
    stages=[("1 → O → Tab","选定第一队"),("左击 07 号矿","派兵护送"),("F5","查看矿区"),("熔炼厂 → U","追加矿车"),("B → 兵营","前沿建造"),("兵营 → 右击","设置步兵旗"),("2 → A → 左击","第二队进攻")]
else:
    bar(right,299,"04","战场操作","两套键位通用")
    pair(right,326,[
        ("右击","地面移动，敌人集火，瞄准时取消"),
        ("R / C","选中部队，在目的地开指令盘 / 切换行进队形"),
        ("B / U","建造 / 生产。点队列内的项目可以撤单"),
        ("V / Z / 按住 Alt","空中侦察 / 区域抢修 / 查看射程或视野"),
        ("滚轮 / Q、E","以指针为中心缩放 / 旋转镜头"),
        ("空格 / Home / Tab","回基地 / 俯瞰全岛 / 开关战术地图"),
        ("T / F3","切换单人局速度 / 显示帧率和渲染比例")],109)
    rect(left,483,W-2*left,1,teal)
    label(left,503,"演练路线",12,"Medium",teal)
    label(left+74,503,"经典指令   /   白脊隘口",10,"Light",soft)
    stages=[("1 → Ctrl + 4","另存一队"),("Y → 左击","设增援旗"),("4 → J","队伍集合"),("2 → P → 左击","北路巡逻"),("3 → H","原地坚守"),("4 → A → 左击","突击中线"),("T","恢复常速")]
step=(W-2*left)/len(stages)
for i,(a,b) in enumerate(stages):
    x=left+step*i
    rect(x,515,step-3,34,ice if i%2==0 else fog)
    if not i:rect(x,515,2,34,gold)
    label(x+step*.5-1,528,a,10.5,"Medium",navy,step-10,True)
    label(x+step*.5-1,542,b,9.5,"Light",teal,step-10,True)
label(left,569,"登陆艇有 8 格舱位，步兵占 1 格，战车占 3 格，矿车不能登船。七座桥下可以通船，三处浅滩只通陆军。注意保护登陆艇，沉没会损失搭载部队。" if tide else "部署页按 Alt 查看可用区，Ctrl + C / V 复制或载入开局码。局内开矿或设哨，开工前在原处重复命令可退款。" if reach else "单人局按 Esc 打开菜单保存，主菜单可继续游戏或观看回放。双人对战打开菜单时战局继续。",9.5,"Light",soft)
label(W-82,569,"01   /   01",9,"DIN",soft)
c.showPage()
c.save()
print(page)
