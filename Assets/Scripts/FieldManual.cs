using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using static Strait.Palette;
using Label=TMPro.TextMeshProUGUI;

namespace Strait
{
    public sealed partial class CommandPanel
    {
        readonly Button[] qualities=new Button[3];
        Button drillKey,soundSwitch,motionSwitch,meterSwitch,sizeSwitch,schemeSwitch,commandTab,teamsTab,miningTab,navyTab;
        readonly Label[] bindName=new Label[14],bindInfo=new Label[14];
        bool teamPage,minePage,navyPage;
        readonly Image[] volumeBar=new Image[3];
        readonly Label[] volumeLabel=new Label[3];
        Label setupHint,guideNotice;
        void BuildGuide(){
            Shade(guide,Dark.Opacity(.92f),true);
            var frame=Box(guide,"Field manual",-575,-387,1150,774,.5f,.5f);
            Film(frame,Glass.Opacity(1),true,20);
            Text(frame,"指挥手册",45,27,379,58,33,Chalk,TextAlignmentOptions.MidlineLeft,true);
            guideNotice=Text(frame,"",390,36,543,43,17,Gold,Right);
            drillKey=ActionKey(frame,Sign.Group,"编队演练",724,34,221,47,()=>{
                if(navyPage)SeaDrill();else if(minePage)EstuaryDrill();else Drill();
            },false,18);
            ActionKey(frame,Sign.Close,"返回",963,34,141,47,ToggleGuide);
            Plate(frame,44,105,1062,1,Edge);Plate(frame,44,104,86,3,Gold);
            var left=Box(frame,"Command reference",45,128,527,596);
            commandTab=ActionKey(left,Sign.March,"指令",0,0,125,42,()=>Reference(false),false,16);
            teamsTab=ActionKey(left,Sign.Group,"编队",133,0,125,42,()=>Reference(true),false,16);
            miningTab=ActionKey(left,Sign.Cash,"扩张",266,0,125,42,()=>Reference(false,true),false,16);
            navyTab=ActionKey(left,Sign.Anchor,"海战",399,0,125,42,()=>Reference(false,false,true),false,16);
            for(int i=0;i<bindName.Length;i++){
                float y=53+i*36;
                bindName[i]=Text(left,"",0,y,184,34,16,Aqua,TextAlignmentOptions.MidlineLeft,true);
                bindInfo[i]=Text(left,"",188,y,337,34,16,Paper);
                Limit(bindName[i],13);Limit(bindInfo[i],13);
                Plate(left,0,y+34,524,1,Edge.Opacity(.28f));
            }
            Plate(frame,606,136,1,582,Edge);
            Text(left,"键位",0,572,48,44,16,Silver);
            schemeSwitch=Key(left,"",55,572,176,43,()=>{game.SwitchKeys();SyncOptions();},false,16);
            Text(left,"面板    F4",281,572,100,44,16,Silver);
            sizeSwitch=Key(left,"",386,572,138,43,NextSize);
            var right=Box(frame,"System settings",643,128,461,611);
            Glyph(right,Sign.Adjust,0,6,26,Aqua);
            Text(right,"画面与声音",40,0,305,38,21,Aqua,TextAlignmentOptions.MidlineLeft,true);
            string[] names={"自动","流畅","精细"};
            for(int i=0;i<3;i++){
                int n=i;
                qualities[i]=Key(right,names[i],i*155,57,145,46,()=>{game.Video.Set(n);SyncOptions();});
            }
            setupHint=Text(right,"",1,121,453,69,16,Silver,TextAlignmentOptions.TopLeft);Wrap(setupHint);
            Text(right,"显示帧率    F3",1,194,280,44,17,Paper);
            meterSwitch=Key(right,"",311,194,144,43,()=>{game.Video.ToggleMeter();SyncOptions();});
            Text(right,"减少界面动态效果",1,251,280,44,17,Paper);
            motionSwitch=Key(right,"",311,251,144,43,()=>{game.Video.ToggleMotion();SyncOptions();});
            Plate(right,1,323,453,1,Edge);
            Text(right,"主音量",1,348,261,46,17,Paper);
            soundSwitch=Key(right,"",311,348,144,43,()=>{game.Mute();SyncOptions();});
            for(int i=0;i<3;i++){
                int n=i;float y=403+i*66;
                Text(right,i==0?"音效":i==1?"环境声":"配乐",1,y,94,44,17,Paper);
                SymbolKey(right,Sign.Minus,101,y,42,()=>AdjustVolume(n,-.1f),"降低音量");
                var bg=Plate(right,153,y,195,42,Color.clear,true,"Volume");
                Plate(bg.transform,0,18,195,6,Rib);volumeBar[i]=Plate(bg.transform,0,18,195,6,Aqua);
                Hook(bg,EventTriggerType.PointerDown,e=>SetSlider(n,bg.rectTransform,(PointerEventData)e));
                Hook(bg,EventTriggerType.Drag,e=>SetSlider(n,bg.rectTransform,(PointerEventData)e));
                SymbolKey(right,Sign.Plus,360,y,42,()=>AdjustVolume(n,.1f),"提高音量");
                volumeLabel[i]=Text(right,"",402,y,56,43,15,Paper,Right,true);
            }
        }
        void Reference(bool groups,bool mines=false,bool fleet=false){
            teamPage=groups;minePage=mines;navyPage=fleet;
            Caption(drillKey).text=fleet?"海战演练":mines?"开矿演练":"编队演练";
            ActiveKey(navyTab,fleet);ActiveKey(commandTab,!groups&&!mines&&!fleet);ActiveKey(teamsTab,groups);ActiveKey(miningTab,mines);
            bool classic=game.ClassicKeys;
            Caption(schemeSwitch).text=classic?"经典指令    >":"WASD 镜头    >";
            int row=0;
            void Entry(string key,string description){
                bindName[row].text=key;bindInfo[row++].text=description;
            }
            if(fleet){
                Entry("F8 海陆部署","从主菜单进入。五条河道汇入内海");
                Entry("9 / F6 / Alt + F","开局舰队 / 选中全部舰艇，连按定位");
                Entry("F7 / Alt + B","轮巡船坞。没有船坞时规划首座");
                Entry("F8 / Alt + U","海军建造面板。选中船坞时也可按 U");
                Entry("R / Alt + R","选船坞设置舰队集结旗 / 单独集结旗");
                Entry("右击金环 / 开采","派舰驶向油田，抵达时支付 650 建台");
                Entry("供电与海防","每台每 5 秒 +90。缺电停产，浮炮停火");
                Entry("右击登陆艇","每艇 8 格，步兵占 1 格，战车占 3 格");
                Entry("Alt + 右击艇","按舱位分配，附近空闲登陆艇分开接兵");
                Entry("O / 右击陆地","装载后指定登陆点，自动靠岸并向内陆推进");
                Entry("Alt + O 建港","登陆艇自动选港，支付 760 建坞并卸载");
                Entry("巡逻艇 / 鱼雷艇","侦察与反步兵 / 专攻舰艇和海上建筑");
                Entry("炮舰 / 浮式炮台","雷达解锁远程岸轰 / 沿岸反舰");
                Entry("Tab 战术地图","规划海上行动。油田争夺需交付 40 批");
            }else if(mines){
                Entry("Tab + Alt 地形","按住查看高地、湿地、浅滩与岩脊");
                Entry("浅滩 / 湿地","通行减速，湿地步兵所受直射伤害 -20%");
                Entry("公路 / 桥梁","行军加速。高地视野 +4，岩脊挡直射");
                Entry("Tab 战术地图","双菱形是富矿，两格短线显示矿车数");
                Entry("O + 左键矿脉","派选中部队护送，预付 920 资金");
                Entry("Shift + O 设哨","自由地图派兵远建雷达，预付 920");
                Entry("再点待建位置","取消护送，退还分矿或哨站预付款");
                Entry("F5 / 矿区计数","轮巡己方矿区或查看护送进度");
                Entry("选矿车右击矿脉","转往指定矿脉。两辆矿车即可满采");
                Entry("交矿收益","普通矿 340，富矿 510，指挥部 204");
                Entry("B 前沿基地","新矿站周围可建炮台、兵营和车厂");
                Entry("U / Shift + 点击","排产 1 个或最多 5 个，点击队列撤单");
                Entry("Shift + 空格","轮巡前哨，完工后在同岸 36 米内扩建");
                Entry("F7 自由部署","Alt 查空地，Shift+Enter 先布令");
            }else if(!groups){
                Entry("左键 / 拖框 / 右键","选择、框选 / 移动或集火，取消指令");
                Entry("Shift / Ctrl + 左键","增减选择 / 选中屏幕内同类单位");
                Entry(classic?"A / M / S":"G / M / X","进攻移动 / 直接移动 / 停止并清空路线");
                Entry(classic?"H / P":"N / L","坚守射击 / 往返巡逻，Shift 增加巡逻点");
                Entry("R / C","指令盘 / 切换楔形、横队和纵队");
                Entry(classic?"F 或 F2 / I":"F / I","全选陆军，连按定位 / 选空闲陆军");
                Entry("B / U","建造、训练，点击生产队列撤单");
                Entry("V / Z","空中侦察 / 区域抢修");
                Entry(classic?"方向键 / 中键拖动":"WASD / 中键拖动","平移镜头");
                Entry("Q、E / 滚轮","旋转镜头 / 缩放到指针位置");
                Entry("空格 / Home / Tab","回基地 / 俯瞰全岛 / 战术地图");
                Entry("Alt 或 Option / K","按住查看射程或视野 / 定位遇袭点");
                Entry("Esc / T / Shift+T","菜单 / 变速 / 暂停布令，Enter 继续");
                Entry("F1 / F3 / F4","打开手册 / 显示帧率 / 面板大小");
            }else{
                Entry("Ctrl / Alt","Mac 也可用 ⌘ 和 Option，支持 0–9");
                Entry("Ctrl + 数字","保存或替换编队，未选中时清空此队");
                Entry("Shift + 数字","把所选部队加入该队，保留原队员");
                Entry("Ctrl + Shift + 数字","只将所选单位从该队移出");
                Entry("Alt + 数字","另编独立队伍，同时从其他队伍移出");
                Entry("Alt + Shift + 数字","转入已有队伍，同时从其他队伍移出");
                Entry("单按 / 双按数字","召回 / 聚焦编队。建筑可单独编组");
                Entry("按住右键拖动","落点定中心，拖动定朝向，C 换队形");
                Entry("Shift + 右键","排入下一道命令，最多追加 8 个节点");
                Entry("Y / Shift + Y","设置或清空所有新兵与战车的集结点");
                Entry("R / Shift + R","选兵营、车厂或船坞，设置 / 清除集结旗");
                Entry("Alt + R / 加 Shift","只设本处增援路线 / 加 Shift 清除独立旗");
                Entry("J / Ctrl + J","集合所选 / 集合陆军，矿车不参与");
                Entry("小地图 / Tab 地图","数字切队，Ctrl 连续下令，Shift 追加");
            }
        }
        void SetSlider(int n,RectTransform bar,PointerEventData evt){
            if(RectTransformUtility.ScreenPointToLocalPointInRectangle(bar,evt.position,null,out var p))
                game.Sound.Level(n,Mathf.Clamp01(p.x/bar.rect.width),s.phase==Phase.Paused);
            SyncOptions();
        }
        void AdjustVolume(int n,float amount){
            game.Sound.Level(n,Mathf.Clamp01((n==0?game.Sound.effects:n==1?game.Sound.wind:game.Sound.music)+amount),s.phase==Phase.Paused);
            SyncOptions();
        }
        void SyncOptions(){
            Reference(teamPage,minePage,navyPage);
            var v=game.Video;
            for(int i=0;i<3;i++)ActiveKey(qualities[i],i==v.Profile);
            setupHint.text=v.Profile switch{
                0=>"根据实时帧率调整战场分辨率与阴影，目标 60 帧。界面始终使用屏幕分辨率。",
                1=>"降低渲染开销，适合高分辨率屏幕或集成显卡。",
                _=>"保留更远的模型细节和高精度阴影，适合高性能显卡。"
            };
            Caption(sizeSwitch).text=ScaleName;
            Caption(meterSwitch).text=v.Meter?"开启":"关闭";
            Caption(motionSwitch).text=v.Reduced?"开启":"关闭";
            Caption(soundSwitch).text=game.Muted?"静音":"开启";
            for(int i=0;i<3;i++){
                float volume=i==0?game.Sound.effects:i==1?game.Sound.wind:game.Sound.music;
                Resize(volumeBar[i].rectTransform,195*volume,6);
                volumeBar[i].color=game.Muted?Edge:Aqua;
                volumeLabel[i].text=Mathf.RoundToInt(volume*100)+"%";
            }
            Visible(drillKey,s.phase==Phase.Briefing&&page==Page.Home&&!game.Link.Busy);
            guideNotice.text=s.plan.duel?"对局仍在继续":s.phase==Phase.Paused?"战场已暂停":"";
        }
    }
}
