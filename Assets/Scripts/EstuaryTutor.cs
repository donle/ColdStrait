using UnityEngine;

namespace Strait
{
    // The normal recruit rules apply. Hints follow the first expansion the
    // player chooses, even after loading a save, losing an outpost or cancelling.
    public sealed partial class CommandPanel
    {
        int lessonMine;
        Troop forwardCamp;
        void EstuaryDrill(){
            if(!Guide||s.phase!=Phase.Briefing||page!=Page.Home||game.Link.Busy)return;
            ToggleGuide();
            game.Begin(new BattlePlan(Operation.Assault,Sector.Delta,Challenge.Recruit,false,3));
            game.Speed();game.Speed();
            s.Note("开矿演练   /   点击左上角提示即可跟随操作。按 T 恢复常速。",7);
            TeachEstuary();
        }
        void GuideEstuary(){
            TeachEstuary();
            switch(step){
                case 1:
                    if(SquadAvailable(0))game.Team(0,false,false,false);
                    else game.SelectAll();
                    break;
                case 2:
                    game.LookAt(s.layout.ore[lessonMine]);
                    if(game.Aim!=OrderAim.Expansion)game.OpenMine();
                    break;
                case 3: game.LookAt(s.layout.ore[lessonMine]);break;
                case 4:
                    game.LookAt(s.Refinery(lessonMine).pos);
                    if(forwardCamp==null)game.Choose(Kind.Barracks);
                    break;
                case 5:
                    game.InspectStructure(forwardCamp);
                    game.Choose(Kind.Rifle);
                    break;
                case 6:
                    if(SquadAvailable(1))game.Team(1,false,false,false);
                    else game.SelectAll();
                    game.LookAt(s.points[0].pos);game.AttackMode();
                    break;
                default: Visible(coach,false);Recommendation=null;break;
            }
            coachRefresh=0;
        }
        Vector2? CampPad(Vector2 origin){
            for(int r=9;r<=20;r+=2)for(int j=0;j<24;j++){
                float yaw=(105+15*j)*Mathf.Deg2Rad;
                var p=origin+new Vector2(Mathf.Sin(yaw),Mathf.Cos(yaw))*r;
                p=new Vector2(Mathf.Round(p.x),Mathf.Round(p.y));
                if(s.Invalid(Kind.Barracks,p,s.player,true)==null)return p;
            }
            return null;
        }
        void TeachEstuary(){
            int side=s.player;
            lessonMine=6;
            if(s.plan.FreeStart){
                var origin=s.headquarters[side].pos;
                float cost=float.PositiveInfinity;
                for(int i=2;i<s.layout.ore.Length;i++){
                    var location=s.layout.ore[i];
                    float d=(origin-location).magnitude+(s.grid.Shore(origin)==s.grid.Shore(location)?0:33);
                    if(d<24||d>=cost)continue;
                    cost=d;lessonMine=i;
                }
            }
            Troop plant=null;
            Expedition escort=null;
            for(int i=2;i<s.layout.ore.Length;i++){
                var refinery=s.Refinery(i);
                if(refinery!=null){
                    plant=refinery;lessonMine=i;
                    if(!refinery.constructing)break;
                }else if(plant==null&&s.expeditions[side,i]!=null){
                    escort=s.expeditions[side,i];lessonMine=i;
                }
            }
            bool army=false,trained=false;
            forwardCamp=null;
            foreach(var u in s.units){
                if(!u.alive||u.side!=side)continue;
                if(u.selected&&!u.building&&u.weapon)army=true;
                if(plant!=null&&u.kind==Kind.Barracks&&(plant.pos-u.pos).sqrMagnitude<25*25&&
                    (forwardCamp==null||forwardCamp.constructing))forwardCamp=u;
            }
            if(forwardCamp!=null){
                // Follow a production order at the outpost, including one
                // accepted and completed before the guide was opened.
                trained=forwardCamp.jobProgress>0;
                for(int i=0;!trained&&i<s.queue.Count;i++)
                    trained=s.queue[i].preference==forwardCamp.id||s.queue[i].site==forwardCamp;
            }
            if(trained&&s.owner==side)finished=true;
            step=finished?7:plant==null&&escort==null?(army?2:1):
                plant==null||plant.constructing?3:forwardCamp==null||forwardCamp.constructing?4:trained?6:5;
            Recommendation=null;
            string attack=game.ClassicKeys?"A":"G";
            (string title,string action) hint=step switch{
                1=>("01   /   选择护送队",SquadAvailable(0)?"按 1 选中第一队，双按可聚焦":"按 F 选中作战部队"),
                2=>("02   /   在北岸开设分矿",game.Aim==OrderAim.Expansion?"点击金色菱形，或按 Tab 选 07 号矿":"按 O 派兵开矿，点此定位 07 号矿"),
                3=>("03   /   "+s.DepositName(lessonMine)+"   ·   "+(plant!=null?"施工":"护送"),
                    plant!=null?"完工附送矿车。按 F5 轮巡矿区":escort.contested?"清除矿区附近的敌军":escort.waiting?"移开矿脉旁的部队，留出工地":"护送队到达后自动开工，点此查看"),
                4=>("04   /   在分矿旁建兵营",forwardCamp!=null?"兵营施工中，等待完工":game.Blueprint==Kind.Barracks?
                    "左击金色标记处或矿站旁的空地":"按 B 选兵营，或点此开始建造"),
                5=>("05   /   从前线增援","选新兵营按 U 训练步兵，或点此排产"),
                6=>("06   /   进攻中央大桥",game.March?"左击中央塔，清场后占领 5 秒":"换一队按 "+attack+" 进攻，或点此定位"),
                _=>("演练完成   /   向东推进","点此收起提示，按 T 调整速度")
            };
            if(s.plan.FreeStart){
                string mine=(lessonMine+1).ToString("00");
                if(step==2)hint=("02   /   派兵开设分矿",game.Aim==OrderAim.Expansion?
                    "点击金色菱形，或按 Tab 选 "+mine+" 号矿":"按 O 派兵开矿，点此定位 "+mine+" 号矿");
                if(step==6)hint=("06   /   夺取中继塔",game.March?"左击中继塔，清场后占领 5 秒":"按 "+attack+" 进攻，或点此定位");
                if(step==7)hint=("演练完成   /   战线延伸","选小队按 Shift+O 在远处设哨");
            }
            if(step==2&&game.Aim==OrderAim.Expansion)Recommendation=s.layout.ore[lessonMine];
            if(step==4&&forwardCamp==null&&game.Blueprint==Kind.Barracks)Recommendation=CampPad(plant.pos);
            if(step==5)Recommendation=forwardCamp.pos;
            if(step==6&&game.March)Recommendation=s.points[0].pos;
            taskTitle.text=hint.title;taskAction.text=hint.action;
        }
    }
}
