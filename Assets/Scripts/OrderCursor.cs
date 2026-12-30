using UnityEngine;
using UnityEngine.InputSystem;
using Pointer=UnityEngine.Cursor;

namespace Strait
{
    // Hardware pointer. Only change it when the action at the hotspot changes.
    // Clicks and drags still go through the existing Input System module.
    sealed class OrderCursor
    {
        enum Style { Pointer, Select, Move, Rally, Fire, March, Scan, Repair, Patrol, Blocked }
        readonly Texture2D[] sprites=new Texture2D[(int)Style.Blocked+1];
        int current=-1;
        public OrderCursor(){
            for(int i=0;i<sprites.Length;i++)
                sprites[i]=Resources.Load<Texture2D>("Front/Orders/"+(Style)i);
        }
        static Style Context(BattleCommand game){
            if(!game.CanAct||game.Ui.MapOpen||!game.Aiming||game.Dragging)return Style.Pointer;
            if(game.Blueprint.HasValue)
                return game.Battle.Invalid(game.Blueprint.Value,game.Landing,preview:true)==null?Style.Select:Style.Blocked;
            if(game.Request==Support.Restore)return Style.Repair;
            if(game.Request==Support.Sweep)return Style.Scan;
            if(game.Aim==OrderAim.Charter)return game.HarbourPreview.Valid?Style.Rally:Style.Blocked;
            if(game.Aim==OrderAim.Outpost)return game.Battle.CampError(game.Landing)==null?Style.Rally:Style.Blocked;
            if(game.Aim==OrderAim.Expansion)return game.Battle.NearestMine(game.Ground(game.Cursor))>=0?Style.Rally:Style.Blocked;
            if(game.PlacingFlag)return Style.Rally;
            if(game.Aim==OrderAim.Move||game.SettingFront)return Style.Move;
            if(game.Aim==OrderAim.Patrol)return Style.Patrol;
            var focus=game.Focus;
            if(game.Hover?.side==game.Battle.Opponent&&focus!=null&&focus.weapon&&!focus.building)return Style.Fire;
            if(game.March)return Style.March;
            if(game.Hover?.side==game.Battle.player)return Style.Select;
            if(focus==null)return Style.Pointer;
            if(!focus.building)return Style.Move;
            return focus.kind==Kind.Foundry||focus.kind==Kind.Barracks?Style.Rally:Style.Pointer;
        }
        public void Step(BattleCommand game){
            if(Mouse.current==null||!Mouse.current.enabled||!Application.isFocused||game.TouchControls){
                Reset();return;
            }
            int id=(int)Context(game);
            if(current==id)return;
            current=id;
            var t=sprites[id];
            Vector2 pivot=id<(int)Style.Fire?new Vector2(2,2):new Vector2(16,16);
            Pointer.SetCursor(t,t?pivot:Vector2.zero,CursorMode.Auto);
        }
        public void Reset(){
            if(current<0)return;
            Pointer.SetCursor(null,Vector2.zero,CursorMode.Auto);
            current=-1;
        }
    }
}
