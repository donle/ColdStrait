using System;
using UnityEngine;

namespace Strait
{
    public enum Operation : byte { Assault, Control, Frontier, Siege, Signal, Lifeline, Breakout, OilRush }
    public enum Sector : byte { Basin, Glacier, Harbour, Delta, Reach, Tide }
    public enum Challenge : byte { Recruit, Regular, Veteran }
    public enum EndReason : byte { None, Command, Signal, Evacuated, Score, Deadline, Surrender, Petroleum }
    public enum Formation : byte { Wedge, Line, Column }
    public enum Support : byte { None, Sweep, Restore }

    [Serializable]
    public struct BattlePlan
    {
        public Operation mode;
        public Sector sector;
        public Challenge difficulty;
        public bool duel;
        public int extraGroups;
        public int landingA,landingB;
        public Opening opening;
        // Zero follows the player's choice. Solo planners may instead
        // request one of the four specific enemy compositions (1–4).
        public byte rival;
        public Opening Force(int side)=>side==1&&rival!=0?(Opening)(rival-1):opening;
        public BattlePlan Against(byte force){
            var next=this;
            next.rival=FreeStart&&!Build&&!duel?force:(byte)0;
            return next;
        }
        public bool Sea=>sector==Sector.Tide;
        public bool FreeStart=>sector==Sector.Reach||Sea;
        public ReachTerrain Chart=>Sea?ReachTerrain.Tide:ReachTerrain.Shared;
        public bool Oil=>Sea&&mode==Operation.OilRush;
        public bool DuelRule=>mode<=Operation.Frontier||Oil;
        public bool ValidStart=>mode==Operation.OilRush&&!Sea?false:FreeStart?opening<=Opening.Industry&&(!Build||opening==Opening.Combined)&&
            rival<=4&&(rival==0||!duel&&!Build)&&Chart.Valid(this):
            landingA==0&&landingB==0&&opening==Opening.Combined&&rival==0;
        public BattlePlan WithLanding(int first,int second,Opening force=Opening.Combined){
            var next=this;
            if(FreeStart){
                next.landingA=first;next.landingB=second;
                next.opening=Build?Opening.Combined:force;
            }
            return next;
        }
        public string ForceName=>Build?"拓荒":ForceLabel(opening);
        public static string ForceLabel(Opening force)=>force switch{
            Opening.Armour=>"装甲突击",Opening.Recon=>"机动侦察",Opening.Industry=>"资源先行",_=>"合成部队"
        };
        public string Forces=>Build?"一座指挥部与一辆矿车，自由规划厂区。":opening switch{
            Opening.Armour=>"每翼增配主战坦克，适合集中兵力攻坚。",
            Opening.Recon=>"以风隼车为主，抢占渡口，袭扰矿区。",
            Opening.Industry=>"少带两辆战车，增派一辆矿车并追加 600 资金。",
            _=>"侦察车和主战坦克护送步兵，兼顾防守与扩张。"
        };
        public bool Sized=>mode==Operation.Assault||mode==Operation.Control||Oil;

        // Save the three original campaign numbers. Setup and short codes
        // show the new sea objective next to the existing skirmish rules.
        public static int RuleCount(Sector map,bool online=false)=>(online?3:4)+(map==Sector.Tide?1:0);
        public static Operation Rule(int index,bool online=false)=>index==(online?3:4)?Operation.OilRush:(Operation)index;
        public static Operation NextRule(Operation current,int step,Sector map,bool online=false){
            int count=RuleCount(map,online);
            int i=current==Operation.OilRush?count-1:(int)current;
            return Rule((i+step+count)%count,online);
        }

        public BattlePlan(Operation mode, Sector sector, Challenge difficulty, bool duel=false,int extraGroups=0) {
            landingA=landingB=0;opening=Opening.Combined;rival=0;
            this.mode=mode;
            this.difficulty=duel?Challenge.Regular:difficulty;
            this.duel=duel;
            this.extraGroups=mode==Operation.Assault||mode==Operation.Control||mode==Operation.OilRush?Mathf.Clamp(extraGroups,0,sector>=Sector.Delta?7:2):0;
            this.sector=mode switch {
                Operation.Signal=>Sector.Glacier, Operation.Lifeline=>Sector.Harbour,
                Operation.Breakout=>Sector.Basin, _=>sector
            };
        }
        public bool Story=>mode>=Operation.Signal&&mode<=Operation.Breakout;
        public bool Defence=>mode==Operation.Siege||mode==Operation.Lifeline;
        public bool Capture=>mode==Operation.Control;
        public bool Build=>mode==Operation.Frontier;
        public int Chapter=>(int)mode-(int)Operation.Signal;
        public bool Wide=>sector>=Sector.Delta;
        public const int OilQuota=40;
        public int Target=>Oil?OilQuota:Wide?360:180;
        public int Deadline=>mode switch {
            Operation.Signal=>180, Operation.Lifeline=>210, Operation.Breakout=>420,
            Operation.Siege=>300, _=>0
        };
        public string Title=>mode switch{
            Operation.OilRush=>"油田争夺",Operation.Assault=>"正面交锋",Operation.Control=>"三塔争夺",
            Operation.Frontier=>"基地扩张",Operation.Siege=>"坚守防线",
            Operation.Signal=>"雪线回声",Operation.Lifeline=>"最后一班",_=>"破冰时刻"
        };
        public string Task=>mode switch{
            Operation.OilRush=>$"率先采收 {Target} 批原油",
            Operation.Control=>$"抢占三塔，先得 {Target} 分",
            Operation.Signal=>"夺取中继塔，连续控制 20 秒",
            Operation.Lifeline=>"保护指挥部，掩护渡轮离港",
            Operation.Siege=>"守住指挥部 5 分钟",
            Operation.Breakout=>"在封港前摧毁敌军指挥部",
            _=>"摧毁敌军指挥部"
        };
        public string Intro=>Sea?mode switch{
            Operation.OilRush=>"每座通电的采油台每 5 秒交付 1 批，收入 90。平局继续争夺，摧毁敌方指挥部也能获胜。",
            Operation.Frontier=>"在近岸建造船坞。巡逻艇为海上油田护航，登陆艇运送部队开辟第二座基地。留意三处断航的浅滩。",
            Operation.Control=>"三座中继塔环绕内海。把步兵送上对岸夺塔，派出炮舰沿河掩护。桥面行军时，留意桥下的敌船。",
            Operation.Siege=>"守住指挥部五分钟。用鱼雷艇巡河拦截登陆艇，在油田外布置炮台，把进攻挡在离岸水域。",
            _=>"五河通向外海。抢占油田维持舰队，从桥下驶入内海，或沿外海绕行，把登陆部队送到敌后。"
        }:FreeStart?mode switch{
            Operation.Frontier=>"基地只有指挥部和一辆矿车。先在本岸开工，或用第一批步兵去远处建哨站，再就地设厂。",
            Operation.Control=>"三片陆地各有一座中继塔。驻守五秒夺取控制权。留意同岸的侧道，别只盯着桥面。",
            Operation.Siege=>"守住指挥部五分钟。观察敌军基地的方位，在来路部署防线，派出侦察车警戒支路。",
            _=>"沿弯道夺取高地，用浅滩绕过桥头。派小队在远处建立哨站，绕到敌军基地侧后方就地增援。"
        }:Wide?mode switch {
            Operation.Frontier=>"从指挥部与一辆矿车起步。先建熔炼厂和兵营，派出小队前往南北岸开分矿。以新矿区为据点向河心岛扩张。",
            Operation.Control=>"北桥、中央大桥、南桥各通往一座中继塔。占塔每秒得 1 分，交战时暂停。侧翼浅滩可以绕开桥头守军。",
            Operation.Siege=>"守卫西岸五分钟。敌军从三线推进。抢占近岸矿区，沿道路架设炮台。浅滩附近也要留人警戒。",
            _=>"双河把战场分成三片陆地。夺取岛上的富矿，在桥头建厂补充装甲。主力牵制中路，轻装部队可涉水包抄。"
        }:mode switch{
            Operation.Assault=>"敌军已在山口架起炮台。建电站与战车厂，集结装甲部队，从正面突破或绕到侧翼。",
            Operation.Frontier=>"双方从指挥部和一辆矿车起步。指挥部可临时收矿。先建熔炼厂扩大收入，或直奔兵营抢占中线。",
            Operation.Control=>"每座中继塔每秒得 1 分，双方争夺时暂停得分。兵力分散能抢分，却会让基地暴露。摧毁敌方指挥部也能取胜。",
            Operation.Siege=>"敌军将从不同方向发动八轮进攻。你有一座战车厂和额外补给。守住五分钟，或提前摧毁敌军指挥部。",
            Operation.Signal=>"“这里是白鸥号，我是领航员林岚。孩子们画了盏红灯贴在舷窗上。我能看见岸，收不到航标。”",
            Operation.Lifeline=>"“码头还有一车人。再给我三分半钟，等舷窗上的小红灯离开防波堤，你们就可以撤了。”",
            _=>"“敌方指挥部还在给岸炮报坐标。七分钟后海面会结冰，我们只有这一次机会。”"
        };
        public string Dispatch=>mode switch{
            Operation.Signal=>"林岚  /  收到信号了。白鸥号正驶向码头。",
            Operation.Lifeline=>"林岚  /  已越过防波堤。航道尽头还有一座敌军指挥部。",
            _=>"林岚  /  已穿过封锁线。孩子把红灯画在了海图的终点。"
        };
        public string BriefOrder(string attack)=>Oil?
            "9 选舰队，右击金环建采油台。每台每 5 秒交付 1 批，缺电停产。":Sea?(Build?
            "F7 规划首座船坞，F8 打开海军面板。靠近油田后建采油台。":
            "9 选舰队，右击金环开采油田。载兵艇右击陆地可登陆，F8 造船。"):FreeStart?mode switch{
            Operation.Frontier=>"按 B 建熔炼厂和兵营。再选部队，按 O 开矿或 Shift+O 建哨站。",
            Operation.Control=>$"按 Tab 查看三座塔。按 {attack} 抢占据点，先得 {Target} 分获胜。",
            Operation.Siege=>"指挥部坚守 5 分钟。侦察敌军来路，沿线架设炮台。",
            _=>"选中部队，按 O 开矿或 Shift+O 建哨站。按 Tab 查看全图。"
        }:Wide?mode switch{
            Operation.Frontier=>"按 B 在主矿附近建熔炼厂，再建兵营。派兵按 O 开设分矿。",
            Operation.Control=>$"按 Tab 查看三座塔。用 {attack} 分兵占塔，抢到 {Target} 分获胜。",
            Operation.Siege=>"守住三条道路与两处浅滩。按 O 派兵开矿，沿路架设炮台。",
            _=>"选中部队按 O，点击矿脉开设分矿。按 Tab 查看三线战场。"
        }:mode switch{
            Operation.Signal=>$"按 F 全选，按 {attack} 后左击中央航标。敌人进圈会打断计时。",
            Operation.Lifeline=>"在基地前架设炮台。敌军将沿南北两条道路突袭。",
            Operation.Breakout=>"雷达与战车厂已经就绪。用火箭车远距离拆除炮台。",
            Operation.Control=>"将队伍分往 A、B、C。单独驻守 5 秒即可夺取中立塔。",
            Operation.Frontier=>"建熔炼厂恢复全额矿款。未建厂时每车交回 204。",
            Operation.Siege=>"守住指挥部，注意敌袭方向。按 Z 可投放抢修队。",
            _=>$"先建电站，再建战车厂。按 F 全选，{attack} 下令进攻。"
        };
        public int StartingCash(int normal){
            int supply=mode switch{Operation.Frontier=>4100,Operation.Siege=>4850,
                Operation.Lifeline=>3850,Operation.Control=>3150,Operation.Breakout=>4250,_=>normal};
            return supply+(Wide&&!Build?2200:0)+(difficulty==Challenge.Recruit?1800:0);
        }
        public float FirstWave(float normal){
            float sec=mode switch {Operation.Siege=>28,Operation.Lifeline=>30,Operation.Signal=>38,
                Operation.Control=>24,Operation.Breakout=>55,Operation.Frontier=>104,_=>normal};
            if(Wide&&!Defence)sec+=Capture?6:14;
            if(difficulty==Challenge.Veteran)return sec*.77f;
            if(difficulty==Challenge.Recruit)return sec*(mode==Operation.Assault?2:1.35f);
            return sec;
        }
        public string Difficulty=>difficulty switch{
            Challenge.Recruit=>"新兵", Challenge.Regular=>"标准",_=>"精锐"
        };
        public static BattlePlan OilFields=>new(Operation.OilRush,Sector.Tide,Challenge.Regular,extraGroups:3);
        public static BattlePlan Seaway=>new(Operation.Assault,Sector.Tide,Challenge.Regular,extraGroups:3);
        public static BattlePlan OpenField=>new(Operation.Assault,Sector.Reach,Challenge.Regular,extraGroups:3);
        public static BattlePlan Quick=>new(Operation.Assault,Sector.Delta,Challenge.Regular,extraGroups:3);
        public static BattlePlan Standard=>new(Operation.Assault,Sector.Basin,Challenge.Regular);
    }

    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class FieldLayout
    {
        public readonly string title, code, note;
        public readonly Vector3[] rocks;
        public readonly Vector2[] ore;
        public readonly Vector2 flank;
        public readonly ReachTerrain terrain;
        public readonly Mooring[] docks;
        readonly Vector2[] bases;
        public bool FreeStart=>terrain!=null;
        public bool Naval=>terrain?.Naval==true;
        public bool Large=>FreeStart||this==Delta;
        public Vector2 Base(int side)=>FreeStart?bases[side]:
            (Large?new Vector2(90,6):new Vector2(32,16))*(side==0?-1:1);
        public Vector2 Passage(int id)=>FreeStart?terrain.gates[id].centre:DeltaTerrain.Passage(id);
        public Vector2 Axis(int id)=>FreeStart?terrain.gates[id].axis:Vector2.right;
        public int Family(int id)=>FreeStart?terrain.gates[id].arm:id<=5?0:1;
        public int GateWidth(int id)=>FreeStart?terrain.gates[id].width:((id-1)%5) switch{2=>22,0 or 4=>15,_=>0};
        public Vector3 Normal(Vector2 p)=>FreeStart?terrain.Normal(p):Large?DeltaTerrain.Normal(p):Vector3.up;
        public float Road(Vector2 p)=>FreeStart?terrain.Road(p):DeltaTerrain.Road(p);
        public int X=>FreeStart?ReachTerrain.X:Large?112:47;
        public int Z=>FreeStart?ReachTerrain.Z:Large?77:33;
        public float ChartWidth=>Large?2*X:96;
        public float ChartDepth=>Z*2;
        public Vector2 Clamp(Vector2 p)=>new(Mathf.Clamp(p.x,-X,X),Mathf.Clamp(p.y,-Z,Z));
        public bool Contains(Vector2 p)=>Mathf.Abs(p.x)<=X&&Mathf.Abs(p.y)<=Z;
        public float Elevation(Vector2 p)=>FreeStart?terrain.Height(p):Large?DeltaTerrain.Height(p):0;
        public const float Waterline=-.742f;
        public Vector3 World(Vector2 p,float height=0)=>p.Ground(Elevation(p)+height);
        public Vector3 OnSurface(Kind kind,Vector2 p,float height=0)=>
            kind.Marine()&&Naval?p.Ground(Waterline+height):World(p,height);
        public bool Rich(int deposit)=>Large&&deposit>=(FreeStart?14:8);
        FieldLayout(string code,string title,string note,Vector3[] rocks,Vector2[] ore,Vector2 flank){
            this.code=code;this.title=title;this.note=note;this.rocks=rocks;this.ore=ore;this.flank=flank;
        }
        FieldLayout(BattlePlan plan){
            terrain=plan.Chart;
            if(!plan.ValidStart)throw new ArgumentException("Invalid landing sites");
            if(plan.Sea){code="51";title="潮门三角洲";note="海陆联战  /  五河 · 七桥 · 十处油田";}
            else{code="41";title="回澜群岬";note="自由选址  /  三岸 · 十渡 · 20 座矿区";}
            rocks=terrain.crags;bases=new Vector2[2];
            ore=new Vector2[ReachTerrain.MaxDeposits];
            Array.Copy(terrain.seams,0,ore,2,terrain.seams.Length);
            for(int side=0;side<2;side++){
                int id=terrain.Drop(plan,side);
                bases[side]=ReachTerrain.Position(id);
                ore[side]=terrain.Lot(id,1);
            }
            if(plan.Sea){
                docks=new Mooring[2];
                for(int side=0;side<2;side++){
                    int bank=terrain.Shore(terrain.Drop(plan,side));
                    docks[side]=terrain.channels.Port(bases[side],bank,Hydrography.PortRange,docks[0]);
                    if(!docks[side].Valid)throw new InvalidOperationException("Unreachable launch");
                }
            }
            flank=terrain.towers[1];
        }
        static FieldLayout reach,tide;
        public static FieldLayout Tide=>tide??=new FieldLayout(BattlePlan.Seaway);
        public static FieldLayout Reach=>reach??=new FieldLayout(BattlePlan.OpenField);
        public static FieldLayout For(BattlePlan plan)=>plan.FreeStart?new FieldLayout(plan):For(plan.sector);
        public Vector2 Point(int index)=>FreeStart?terrain.towers[index]:index==0?Vector2.zero:index==1?flank:-flank;
        public static FieldLayout For(Sector sector)=>sector switch{
            Sector.Glacier=>Ice,Sector.Harbour=>Port,Sector.Delta=>Delta,Sector.Reach=>Reach,Sector.Tide=>Tide,_=>Mine
        };
        public static readonly FieldLayout Mine=new("09","断崖矿区","晨光  /  双线公路 · 侧翼多矿",
            Grid.Bluffs,new Vector2[]{new(-39,-5),new(-17,-26),new(39,5),new(17,26),new(-22,20),new(22,-20)},new(-13,19));
        public static readonly FieldLayout Ice=new("17","白脊隘口","飘雪  /  两道冰脊 · 狭口突击",
            Mirror(new(-10,5,3.6f),new(-10,10,3.8f),new(-10,15,3),new(-10,-10,3.2f),
                new(-10,-15,3.4f),new(-10,-20,3.2f),new(-28,6,3.2f),new(-31,9,3),
                new(-3,29,3.1f),new(-39,26,2.8f),new(-24,-29,2.5f)),
            new Vector2[]{new(-41,-4),new(-23,1),new(41,4),new(23,-1),new(-19,25),new(19,-25)},new(-2,19));
        public static readonly FieldLayout Port=new("24","余烬港","黄昏  /  沿岸工业带 · 开阔中路",
            Mirror(new(-4,12,3.4f),new(-9,12,3.2f),new(-14,12,3.1f),new(-19,12,3.2f),
                new(-24,12,2.7f),new(-28,10,2.6f),new(-36,12,2.8f),new(-13,-1,2.5f),
                new(-35,-29,2.4f),new(-8,29,2.5f)),
            new Vector2[]{new(-39,-5),new(-12,-23),new(39,5),new(12,23),new(-32,21),new(32,-21)},new(-19,21));
        public static readonly FieldLayout Delta=new("36","双汊湾","河口  /  三线六桥 · 浅滩 · 富矿",
            Mirror(
                new(-105,38,4.3f),new(-101,35,4.5f),new(-96,33,3.5f),new(-90,33,3.1f),
                new(-80,72,4.1f),new(-74,71,3.4f),new(-68,69,3.1f),
                new(-69,36,3.9f),new(-64,34,4),new(-61,29,3.3f),new(-58,25,2.7f),
                new(-51,64,3.7f),new(-48,69,4.6f),new(-45,75,3.9f),
                new(-104,-41,4.1f),new(-99,-39,3.6f),new(-94,-36,3.1f),
                new(-74,-32,3.1f),new(-69,-34,3.7f),new(-64,-36,3.6f),new(-59,-37,2.9f),
                new(-54,-73,4.2f),new(-54,-67,4.1f),new(-57,-63,2.9f),
                new(-47,-23,3.1f),new(-44,-18,3.6f),
                new(-18,17,3.6f),new(-14,20,4.1f),new(-13,24,3.3f),new(-13,27,2.1f),
                new(-5,72,3.5f),new(-3,68,2.7f),new(-4,-35,3.1f),new(-1,-38,2.7f),
                new(-22,-63,3.4f),new(-19,-69,4.3f)),
            new Vector2[]{new(-101,9),new(101,-9),new(-90,56),new(90,-56),new(-85,-58),new(85,58),
                new(-48,32),new(48,-32),new(-14,-33),new(14,33),new(-15,62),new(15,-62)},new(-4,49));
        static Vector3[] Mirror(params Vector3[] half){
            var all=new Vector3[half.Length*2];
            for(int n=0;n<half.Length;n++){
                all[n]=half[n];var p=half[n];all[n+half.Length]=new Vector3(-p.x,-p.y,p.z);
            }
            return all;
        }
    }

    public sealed class RadioPost
    {
        public readonly Vector2 pos;
        public float control;
        public int owner=-1;
        public bool contested;
        public RadioPost(Vector2 at){pos=at;}
        public void Step(int present,float dt){
            contested=present==3;
            if(present!=1&&present!=2)return;
            control=Mathf.Clamp(control+(present==1?dt:-dt)*.2f,-1,1);
            if(Mathf.Abs(control)>=1)owner=control>0?0:1;
        }
    }
}
