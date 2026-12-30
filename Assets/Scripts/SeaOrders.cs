using UnityEngine;
using static Strait.Palette;

namespace Strait
{
    public sealed partial class BattleCommand
    {
        int lastPort;
        float lastFleet=-1;
        public bool FleetSelected {
            get{
                if(!Plan.Sea||Focus==null||Focus.building)return false;
                foreach(var u in Battle.units)if(u.selected&&u.alive&&!u.kind.Vessel())return false;
                return true;
            }
        }
        public bool HasFerry {
            get{
                if(!Plan.Sea)return false;
                foreach(var u in Battle.units)if(u.selected&&u.alive&&u.kind==Kind.Ferry)return true;
                return false;
            }
        }
        public void HarbourMode(){
            if(!CanAct||!Plan.Sea)return;
            if(Aim==OrderAim.Charter){CancelPlace();return;}
            if(!FleetSelected||!HasFerry){Battle.Note("选中登陆艇后按 Alt + O 远征建港");return;}
            UnitMode(OrderAim.Charter);
        }
        public Mooring HarbourPreview {get;private set;}
        public bool HasLandingParty {
            get{
                if(!Plan.Sea)return false;
                foreach(var u in Battle.units)if(u.selected&&u.alive&&u.kind==Kind.Ferry&&u.Load>0)return true;
                return false;
            }
        }
        public void SelectFleet(){
            if(!CanAct||!Plan.Sea)return;
            CancelPlace();SelectNone();
            foreach(var u in Battle.units)if(u.alive&&u.side==Battle.player&&u.kind.Vessel())u.selected=true;
            Recount();
            if(Selected==0){Port();return;}
            if(FieldTime.Now-lastFleet<.49f)FrameSelection();
            else if(!Ui.MapOpen)LookAt(Focus.pos);
            lastFleet=FieldTime.Now;Sound.Click();
            Battle.Note("舰队    /    右击油田开采    ·    载兵时右击陆地登陆    ·    连按聚焦",3);
        }
        public void Port(){
            if(!CanAct||!Plan.Sea)return;
            Troop first=null,choice=null;
            foreach(var u in Battle.units)if(u.side==Battle.player&&u.alive&&u.kind==Kind.Shipyard){
                first??=u;
                if(u.id>lastPort){choice=u;break;}
            }
            choice??=first;
            if(Ui.MapOpen)Ui.ToggleMap();
            if(choice==null){
                LookAt(Battle.layout.docks[Battle.player].sea);
                Choose(Kind.Shipyard);
                return;
            }
            lastPort=choice.id;
            InspectStructure(choice);Ui.Navy(true);
        }
        public void OilMode(){
            if(!CanAct||!Plan.Sea)return;
            if(!FleetSelected)SelectFleet();
            if(FleetSelected)UnitMode(OrderAim.Prospect);
        }
        public void BeachMode(){
            if(!CanAct||!Plan.Sea)return;
            if(!HasLandingParty){Battle.Note("选中岸上部队，右击己方登陆艇登船");return;}
            UnitMode(OrderAim.Landing);
        }
        public void FleetAction(){
            if(HasLandingParty)BeachMode();else OilMode();
        }
        bool MaritimeOrder(Directive act,Vector2 point,Troop carrier=null,int[] ids=null){
            if(!CanAct||!Plan.Sea)return false;
            point=Battle.layout.Clamp(point);
            if(act==Directive.Charter){
                var site=Battle.ExpeditionPort(point);
                if(!site.Valid){Battle.Note("附近没有可用深水泊位，请另选海岸");return true;}
                point=site.sea;
            }
            if(act==Directive.Prospect){
                int index=Battle.Sea.Oil(point,9);
                if(index<0){Battle.Note("点击金色圆环标记的油田，按 Tab 查看海图");return true;}
                point=Battle.Sea.fields[index];
            }
            var order=new FieldOrder{action=act,formation=Shape,point=point,squad=ids??SelectedIds(),target=carrier?.id??0};
            if(Issue(order)){
                board.Mark(point,act==Directive.Prospect?Gold:Aqua);
                Sound.Play(ActionFx.Move,point);CancelPlace();
            }
            return true;
        }
        // Context clicks never replace an explicit move, patrol, hold or queue.
        public bool NavalContext(Vector2 position,Troop pick=null){
            if(!CanAct||!Plan.Sea||Pointing||Focus==null||Focus.building||Appending)return false;
            bool friendly=pick!=null&&pick.alive&&pick.side==Battle.player;
            if(friendly&&pick.kind==Kind.Ferry&&!Focus.kind.Vessel()&&Focus.kind.Seats()>0)
                return MaritimeOrder(rightDown&&rightAlt?Directive.BoardFleet:Directive.Board,pick.pos,pick);
            if(!FleetSelected)return false;
            if(friendly&&Focus.kind==Kind.Ferry&&Focus.Load==0&&pick.kind.Seats()>0)
                return MaritimeOrder(Directive.Board,pick.pos,Focus,new[]{pick.id});
            if(pick!=null&&!friendly)return false;
            int index=Battle.Sea.Oil(position,5.4f);
            if(index>=0&&Battle.Platform(index,Battle.player)==null)
                return MaritimeOrder(Directive.Prospect,position);
            if(HasLandingParty&&Battle.grid.Shore(position)>0)
                return MaritimeOrder(Directive.Unload,position);
            return false;
        }
    }
}
