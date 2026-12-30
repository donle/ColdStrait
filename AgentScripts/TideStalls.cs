using System;
using System.Collections.Generic;
using System.Text;
using Stopwatch=System.Diagnostics.Stopwatch;
using UnityEngine;
using Strait;

public sealed class TideStalls {
    readonly int[] serial=new int[2];
    static readonly Kind[] force={Kind.Rifle,Kind.Kite,Kind.Lancer,Kind.Grenadier,Kind.Lancer,Kind.Kite,Kind.Volley};
    int reinforcements;
        static void DevelopReach(Skirmish s){
            var f=s.layout;
            // Pair each development with a vein, a clear haul road, two real
            // truck lanes and the same occupancy checks as the game.
            for(int i=2;i<f.ore.Length;i++){
                Vector2 vein=f.ore[i];
                int owner=(vein-f.Base(0)).sqrMagnitude<(vein-f.Base(1)).sqrMagnitude?0:1;
                bool built=false;
                for(int ring=11;!built&&ring<=18;ring++)for(int j=0;j<48;j++){
                    float a=j*Mathf.PI/24;
                    var q=vein+new Vector2(Mathf.Round(Mathf.Cos(a)*ring),Mathf.Round(Mathf.Sin(a)*ring));
                    if(!s.grid.Lot(q,Kind.Smelter.Info().radius)||!s.grid.Clear(vein,q,2))continue;
                    if(s.Closest(q,0,null,5.9f)!=null||s.Closest(q,1,null,5.9f)!=null||s.NearestMine(q,8)>=0)continue;
                    var refinery=s.Spawn(Kind.Smelter,owner,q);
                    refinery.deposit=i;built=true;break;
                }
            }
            s.Refresh();
            for(int side=0;side<2;side++){
                for(int i=0;i<f.ore.Length;i++){
                    var plant=s.Refinery(i,side);
                    if(plant==null)continue;
                    var vein=f.ore[i];
                    var axis=(vein-plant.pos).normalized;
                    var right=new Vector2(axis.y,-axis.x);
                    for(int j=s.Workers(side,i);j<2;j++){
                        var point=s.grid.Spawn(vein-axis*1.6f+right*(j==0?-2:2));
                        var truck=s.Spawn(Kind.Mule,side,point);
                        typeof(Troop).GetField("home",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).SetValue(truck,plant);truck.deposit=i;
                    }
                }
            }
            Kind[] cycle={Kind.Dynamo,Kind.Foundry,Kind.Barracks,Kind.Sentry,Kind.Dynamo,Kind.Relay,Kind.Sentry};
            for(int side=0;side<2;side++){
                var home=f.Base(side);
                var opposite=f.Base(1-side);
                for(int pass=0;pass<6&&s.structures[side]<s.SiteLimit;pass++){
                    for(int radius=1;radius<=19&&s.structures[side]<s.SiteLimit;radius++)
                        for(int j=0;j<radius*6&&s.structures[side]<s.SiteLimit;j++){
                            float a=(j+pass*.23f)*Mathf.PI/(radius*3);
                            var p=home+new Vector2(Mathf.Round(Mathf.Cos(a)*radius*9),Mathf.Round(Mathf.Sin(a)*radius*9));
                            if((p-home).sqrMagnitude>(p-opposite).sqrMagnitude||!f.Contains(p))continue;
                            var k=pass>2?Kind.Sentry:cycle[s.structures[side]%cycle.Length];
                            if(s.Invalid(k,p,side)==null)s.Spawn(k,side,p);
                        }
                }
            }
            s.Refresh();
            Debug.Log($"STRAIT developments={s.MineCount(0)+s.MineCount(1)} sites={s.structures[0]}/{s.structures[1]} workers={s.Count(Kind.Mule,0)+s.Count(Kind.Mule,1)}");
        }
        static Vector2 ApproachReach(FieldLayout f,int side,int j,out Vector2 target){
            int id=(j%3) switch{0=>3,1=>4,_=>8};
            var gate=f.terrain.gates[id];
            float sign=(Vector2.Dot(f.Base(0)-gate.centre,gate.axis)>0?1:-1)*(side==0?1:-1);
            int k=j/3;
            var flank=gate.Right*((k*7)%19-9)*3.9f;
            target=gate.centre-gate.axis*(sign*8);
            return gate.centre+gate.axis*(sign*(9+(k/19%4)*5))+flank;
        }

        static readonly Vector2 anchorage=new(-9,1);
        readonly int[] buoy=new int[2];
        // Sustain a mixed sea and land engagement. Introduce replacement
        // ships on open, unoccupied water along the five river approaches.
        void SupplyShips(Skirmish s,int side){
            int available=0;
            foreach(var u in s.units)if(u.alive&&u.side==side&&u.kind.Vessel())available++;
            int quota=Math.Min(56-available,s.ArmyLimit-s.troops[side]);
            int attempts=0;
            while(quota>0&&attempts++<1100){
                int j=buoy[side]++%580;
                float heading=((j*77)%291)*(.5f*Mathf.PI/145)-.75f+(side==0?0:Mathf.PI);
                var direction=new Vector2(Mathf.Cos(heading),Mathf.Sin(heading));
                var home=anchorage+direction*(13+(j%17)*3.5f);
                if(!s.lanes.Free(home)||s.Closest(home,0,null,2.25f)!=null||s.Closest(home,1,null,2.25f)!=null)continue;
                var aim=s.lanes.Nearest(anchorage-direction*10);
                var hull=s.Spawn((j%5) switch{0=>Kind.Monitor,1 or 3=>Kind.Torpedo,_=>Kind.Cutter},side,home);
                hull.aim=hull.oldAim=hull.heading=hull.oldHeading=Mathf.Atan2(-direction.x,-direction.y)*Mathf.Rad2Deg;
                hull.Go(aim,true);
                reinforcements++;quota--;
            }
        }
        void Reinforce(Skirmish s,bool opening){
            for(int side=0;side<2;side++){
                int dir=side==0?-1:1;
                if(opening){
                    var wing=new int[10];int platoon=0,n=0;
                    foreach(var u in s.units){
                        if(u.side!=side||!u.weapon||u.building||!u.alive||u.kind.Vessel())continue;
                        wing[n++]=u.id;
                        if(n!=10)continue;
                        s.Execute(new FieldOrder{action=Directive.Attack,squad=wing,
                            point=s.plan.FreeStart?s.layout.Passage((platoon%3) switch{0=>3,1=>4,_=>8}):new Vector2(-6*dir,(platoon%3-1)*47+platoon/3*3)},side);
                        n=0;platoon++;
                    }
                }
                if(s.plan.Sea&&s.troops[side]<s.ArmyLimit)SupplyShips(s,side);
                int attempts=0;
                while(s.troops[side]<s.ArmyLimit&&attempts++<250){
                    // Keep the island and both approaches in play. Stagger
                    // spawns and keep adjacent chassis apart at introduction.
                    int j=serial[side]++;
                    float z=(j*7%31-15)*4.28f;
                    var p=new Vector2(8+(j/31%3)*6,z)*dir;
                    var target=new Vector2(-7*dir,p.y*.83f);
                    if(s.plan.FreeStart)p=ApproachReach(s.layout,side,j,out target);
                    if(s.grid.Room(p)<2||s.Closest(p,side,null,2)!=null||s.Closest(p,1-side,null,2)!=null)continue;
                    var t=s.Spawn(force[(reinforcements/2)%force.Length],side,p);
                    t.heading=t.aim=t.oldAim=t.oldHeading=s.plan.FreeStart?Mathf.Atan2(target.x-p.x,target.y-p.y)*Mathf.Rad2Deg:-dir*90;
                    t.Go(target,true);
                    reinforcements++;
                }
            }
            if(opening){s.Reveal();}
        }
    string Sample(int ticks) {
        var m=ReachTerrain.Tide;
        var plan=new BattlePlan(Operation.Control,Sector.Tide,Challenge.Regular,extraGroups:7);
        var s=new Skirmish(plan.WithLanding(m.hints[0],m.hints[4])){phase=Phase.Running};
        DevelopReach(s);Reinforce(s,true);
        var text=new StringBuilder();
        double peak=0; int over=0,stories=0;
        var times=new double[ticks];
        for(int i=0;i<ticks;i++){
            s.score[0]=s.score[1]=0;
            foreach(var hq in s.headquarters)hq.hp=hq.spec.hp;
            Reinforce(s,false);
            if(i>210&&s.scanReady[0]<=s.time)s.Execute(new FieldOrder{action=Directive.Scan,point=Vector2.zero},0);
            int rev=s.grid.Revision,sea=s.lanes.Revision,n=s.units.Count;
            long begin=Stopwatch.GetTimestamp();
            s.Tick(Skirmish.Step);
            times[i]=(Stopwatch.GetTimestamp()-begin)*(1000.0/Stopwatch.Frequency);
            if(i<60)continue;
            peak=Math.Max(peak,times[i]);
            if(times[i]>6){
                over++;
                if(stories++<25)text.AppendLine($"{i} {s.time:F2}s {times[i]:F1}ms v{rev}/{sea} +{s.grid.Revision-rev}/{s.lanes.Revision-sea} n{n}->{s.units.Count} sites {s.structures[0]}+{s.structures[1]}");
            }
        }
        Array.Sort(times);
        return $"industry {ticks} over6={over} P95={times[(int)(ticks*.95)]:F2} peak={peak:F2} sites={s.structures[0]+s.structures[1]}\n"+text;
    }
    public static string Run()=>new TideStalls().Sample(1600);
    public static string Long()=>new TideStalls().Sample(3450);
}
