namespace Strait
{
    // A live recruit match. Only the hints are special. The lesson observes accepted
    // commands and never modifies an order or checks for a particular input device.
    public sealed partial class CommandPanel
    {
        bool drilling,mustered,patrolled,held,advanced,savedGroup;
        void Drill(){
            if(!Guide||s.phase!=Phase.Briefing||page!=Page.Home||game.Link.Busy)return;
            ToggleGuide();
            game.Begin(new BattlePlan(Operation.Control,Sector.Glacier,Challenge.Recruit,false,2));
            drilling=true;
            mustered=patrolled=held=advanced=savedGroup=false;
            Visible(coach,true);
            // Give the player breathing room. T returns to full speed at any time.
            game.Speed();game.Speed();
            s.Note("编队演练   /   点击左上角提示也能下令。按 T 恢复正常速度。",7);
            TeachSquad();
        }
        internal void DrillGathered(){
            if(!drilling)return;
            mustered=true;coachRefresh=0;
        }
        internal void DrillOrder(Directive order){
            if(!drilling)return;
            if(order==Directive.Patrol)patrolled=true;
            if(order==Directive.Hold)held=true;
            if(order==Directive.Attack)advanced=true;
            coachRefresh=0;
        }
        bool SquadAvailable(int i){
            var team=game.TeamStatus(i);
            return team.count>0&&team.kind.Info().speed>0&&team.kind.Info().damage>0;
        }
        void DirectSquad(){
            void Recall(int i){
                if(SquadAvailable(i))game.Team(i,false,false,false);
                else game.SelectAll();
            }
            TeachSquad();
            switch(step){
                case 1: Recall(0);break;
                case 2: game.Team(3,true,false,false);break;
                case 3: game.Home();game.RallyMode();break;
                case 4: Recall(3);game.Regroup();break;
                case 5: Recall(1);game.Home();game.PatrolMode();break;
                case 6: Recall(2);game.Hold();break;
                case 7: Recall(3);game.Home();game.AttackMode();break;
                default: Visible(coach,false);drilling=false;break;
            }
            coachRefresh=0;
        }
        void TeachSquad(){
            bool army=false;
            foreach(var u in s.units)if(u.selected&&u.side==s.player&&u.alive&&!u.building&&u.weapon){army=true;break;}
            savedGroup|=SquadAvailable(3);
            step=!savedGroup?(army?2:1):!mustered?(!s.rally.HasValue?3:4):!patrolled?5:!held?6:!advanced?7:8;
            Recommendation=null;
            string attack=game.ClassicKeys?"A":"G",hold=game.ClassicKeys?"H":"N",patrol=game.ClassicKeys?"P":"L";
            (string title,string action) hint=step switch{
                1=>("01   /   召回先遣队",SquadAvailable(0)?"按 1 选第一队，双按可聚焦":"按 F 选中作战部队"),
                2=>("02   /   保存新编队","按 Ctrl 或 ⌘ + 4 ，存入第 4 队"),
                3=>("03   /   增援集结点",game.PlacingFlag?"左击金色标记，新兵将在此集结":"按 Y 为新兵和战车统一插旗"),
                4=>("04   /   集合现有部队",SquadAvailable(3)?"按 4 召回，按 J 前往集结点":"按 F 全选，按 J 前往集结点"),
                5=>("05   /   巡逻北路",game.Aim==OrderAim.Patrol?"左击 B 塔附近，沿途往返迎敌":(SquadAvailable(1)?"按 2 换队，按 ":"按 F 全选，按 ")+patrol+" 开始巡逻"),
                6=>("06   /   留守基地",(SquadAvailable(2)?"按 3 换队，按 ":"按 F 全选，按 ")+hold+" 原地还击"),
                7=>("07   /   进攻中线",game.March?"左击 A 塔附近，沿途迎敌":(SquadAvailable(3)?"按 4 换队，按 ":"按 F 全选，按 ")+attack+" 进攻移动"),
                _=>("演练完成   /   继续争夺三塔","按 T 调整速度，点此收起提示")
            };
            if(step==3&&game.PlacingFlag)Recommendation=game.FlagGround(new UnityEngine.Vector2(-7,-4));
            if(step==5&&game.Aim==OrderAim.Patrol)Recommendation=s.points[1].pos;
            if(step==7&&game.March)Recommendation=s.points[0].pos;
            taskTitle.text=hint.title;taskAction.text=hint.action;
        }
    }
}
