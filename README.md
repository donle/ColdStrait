<p align="center">
  <img src="docs/design/Tidewatch.png" width="100%" alt="潮门三角洲作战插画。坦克越过钢桥，巡逻艇穿行桥下，炮舰掩护远处的油田">
</p>

<h1 align="center">桥上走装甲，桥下过舰队</h1>

<p align="center">
  <b>五条河流　 ·　 七座钢桥　 ·　 三处浅滩　 ·　 十片油田</b>
</p>
<p align="center">
  <a href="#opening">西岬开局</a>　 /　 <a href="#barracks">招募步兵</a>　 /　 <a href="#fleet">舰队搭配</a>　 /　 <a href="#orders">分兵与集结</a>　 /　 <a href="#objectives">胜利条件</a>
</p>

<a id="opening"></a>
## 01　西岬开局 · 一支舰队，两条航线

北桥上已经出现了敌军坦克。西北海湾的油田无人看守，北岭岸边又正好有一块能建港的空地。给先头部队留出 **1,410** 资金，第一道命令就能把战线推到对岸。

<table>
<tr>
<td width="50%"><img src="docs/Tide/OilOrders.jpg" alt="暂停布令，巡逻艇前往油田，登陆艇转向北岭"></td>
<td width="50%"><img src="docs/Tide/Beachhead.jpg" alt="登陆艇向新船坞卸下坦克和步兵"></td>
</tr>
<tr>
<td valign="top"><b>西线　/　650 抢油</b><br>选巡逻艇，右击 01 号油田的金环。采油台通电后每 5 秒交付 1 批原油，收入 90。留意岸上电站，一次断电就会打乱交付节奏。</td>
<td valign="top"><b>北线　/　760 建港</b><br>选登陆艇，按 <kbd>Alt</kbd> + <kbd>O</kbd> 指向北岭海岸。等坦克和步兵站稳脚跟，再在新船坞同岸 26 米内建兵营和电站。</td>
</tr>
</table>

<details>
<summary><b>试试这局，或把敌方基地挪到内陆</b></summary>

主菜单按 <kbd>F8</kbd> 进入部署页。复制一行，用 <kbd>Ctrl</kbd> + <kbd>V</kbd> 或 <kbd>⌘</kbd> + <kbd>V</kbd> 载入。按 <kbd>Shift</kbd> + <kbd>Enter</kbd> 在第 0 秒布令，按 <kbd>Enter</kbd> 开动。

| 开局码 | 第一项决策 |
| --- | --- |
| `T51/-117,72/87,-88/5241` | **油田争夺**　分兵抢油建港，还是先造鱼雷艇封锁河口？ |
| `T51/-117,72/-31,85/1241` | **近岸交锋**　找出能轰击指挥部的水面位置，给炮舰安排护航。 |
| `T51/-117,72/20,89/1241` | **内陆交锋**　对手退到了炮舰射程之外。把舰队调往渡口，掩护步兵上岸。 |

也可以左击部署己方、右击部署敌方。按住 <kbd>Alt</kbd> 查看可用区域，按 <kbd>0</kbd> 交换两座基地。两军可以在同一片海岸上开战。

</details>

<a id="barracks"></a>
## 02　兵从哪里来

**按 <kbd>B</kbd> 建前沿兵营，完工后点「陆军」或按 <kbd>U</kbd>。** 第一排左边是海岸步兵，中间是反装甲兵。选中船坞时，<kbd>U</kbd> 会打开海军面板，点「陆军」就能切回。

<table>
<tr>
<td align="center" width="33%"><img src="Assets/Resources/Forces/Icons/Barracks.png" width="128" alt="前沿兵营"><br><b>前沿兵营　350</b><br>多座可同时训练</td>
<td align="center" width="34%"><img src="Assets/Resources/Icons/Rifle.png" width="128" alt="海岸步兵"><br><b>海岸步兵　105</b><br>夺塔、侦察、掩护侧翼</td>
<td align="center" width="33%"><img src="Assets/Resources/Icons/Grenadier.png" width="128" alt="反装甲兵"><br><b>反装甲兵　235</b><br>伏击战车、拆除岸防</td>
</tr>
</table>

按住 <kbd>Shift</kbd> 点击兵种，一次最多训练 5 名。选中前线兵营后按 <kbd>Alt</kbd> + <kbd>R</kbd> 单独设旗，让增援在桥头集结，后方兵营继续守矿。

<a id="fleet"></a>
## 03　舰队搭配 · 谁来保护炮舰

![油田旁的实机交火，巡逻艇绕侧，鱼雷艇切入舰队之间](docs/Tide/Basin.jpg)

<table>
<tr>
<td width="25%" align="center"><img src="Assets/Resources/Icons/Cutter.png" width="126" alt="燕鸥巡逻艇"><br><b>燕鸥 · 巡逻艇</b></td>
<td width="25%" align="center"><img src="Assets/Resources/Icons/Torpedo.png" width="126" alt="箭鲨鱼雷艇"><br><b>箭鲨 · 鱼雷艇</b></td>
<td width="25%" align="center"><img src="Assets/Resources/Icons/Monitor.png" width="126" alt="镇海炮舰"><br><b>镇海 · 炮舰</b></td>
<td width="25%" align="center"><img src="Assets/Resources/Icons/Ferry.png" width="126" alt="海象登陆艇"><br><b>海象 · 登陆艇</b></td>
</tr>
<tr>
<td valign="top">抢先开视野，用双联机炮拦截贴近的鱼雷艇。</td>
<td valign="top">从侧翼突入，专打舰艇与水上设施。鱼雷打不到岸上。</td>
<td valign="top">建脉冲雷达后解锁。在 23 米射程内压制岸防，转向前先看护航艇的位置。</td>
<td valign="top">8 格舱位，装下一辆坦克和五名步兵。右击内陆，乘员上岸后继续推进。</td>
</tr>
</table>

<a id="orders"></a>
## 04　分兵与集结

<img align="right" width="41%" src="docs/Tide/Crossing.jpg" alt="装甲纵队过桥，两艘舰艇从桥侧通过">

**先过桥，再展开。** 右键拖动指定落点和朝向，按 <kbd>C</kbd> 换队形。用纵队通过狭口，出桥后切横队封住公路。让第二队走浅滩，那里只通陆军。

**把援军送到正确的岸。** <kbd>Ctrl</kbd> + 数字保存编队，<kbd>Shift</kbd> + 数字追加，双按数字定位。选生产建筑按 <kbd>R</kbd> 设同类集结旗，选部队按 <kbd>R</kbd> 打开指令盘。

**留下退路。** 主力推进时，派一队陆军按 <kbd>O</kbd> 点矿脉开分矿。让兵线绕开矿车的返程路，按住 <kbd>Shift</kbd> 右击安排下一段路线。

<br clear="right">

<a id="objectives"></a>
## 05　换个胜利条件，再打同一张图

| 战局 | 取胜目标 |
| --- | --- |
| **正面交锋** | 摧毁敌方指挥部。可以同岸快攻，也能越海包抄。 |
| **三塔争夺** | 在潮门三角洲抢占中继塔，先拿到 360 分。 |
| **基地扩张** | 一座指挥部、一辆矿车起步。建分矿和前沿产线，攻破对方基地。 |
| **坚守防线** | 守住指挥部 5 分钟，防着从身后上岸的部队。 |
| **油田争夺** | 先采满 40 批且领先，或摧毁敌方指挥部。平局继续争夺。 |

双人对战可以在同一局域网里比试交锋、夺塔、扩张和抢油。剧情战役则把时间压力放在三个不同的节点上。

<p align="center">
  <b>雪线回声</b>　连续守塔 20 秒　　·　　<b>最后一班</b>　掩护渡轮离港　　·　　<b>破冰时刻</b>　封港前突击
</p>

<p align="center">
  <a href="docs/design/modes.md">开局推演</a>　 ·　 <a href="docs/design/terrain.md">航道与补给</a>　 ·　 <a href="docs/design/command.md">编队指令</a>　 ·　 <a href="docs/reference/Tide-Commands.pdf">单页按键卡</a>
</p>
