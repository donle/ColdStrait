using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using Strait;

// Headless fixture. Cash is supplied to test the building limit and power
// ledger. Site selection and construction use normal match rules.
public static class PowerChecks
{
    static void Check(bool pass,string rule){
        if(!pass)throw new InvalidOperationException("Construction: "+rule);
    }
    public static string Run(){
        var s=new Skirmish(new BattlePlan(Operation.Assault,Sector.Delta,Challenge.Regular,true,7)){phase=Phase.Running};
        s.funds[0]=s.funds[1]=1000000;
        int openings=0,finishes=0,steps=0;
        void Audit(){
            int[] power={0,0},load={0,0};
            foreach(var u in s.units)if(u.building&&u.alive&&!u.constructing){
                if(u.spec.power>=0)power[u.side]+=u.spec.power;
                else load[u.side]-=u.spec.power;
            }
            for(int i=0;i<=1;i++)Check(s.capacity[i]==power[i]&&s.drain[i]==load[i],"ledger drift "+i+" at "+steps);
        }
        void Finish(){
            int map=s.grid.Revision;
            int n=s.units.Count(u=>u.constructing&&u.alive);
            for(int j=0;j<=950&&s.units.Any(u=>u.constructing&&u.alive);j++){
                s.Tick(Skirmish.Step);steps++;
                Check(map==s.grid.Revision,"completion triggered route change");
                Audit();
            }
            Check(!s.units.Any(u=>u.constructing&&u.alive),"completion");
            finishes+=n;
        }
        Kind[] types={Kind.Dynamo,Kind.Barracks,Kind.Foundry,Kind.Dynamo,Kind.Sentry,Kind.Relay};
        var pads=new List<Vector2>();
        for(int z=-69;z<=69;z+=8)for(int x=-105;x<=-45;x+=8)pads.Add(new Vector2(x,z));
        var order=pads.OrderBy(v=>(v-new Vector2(-92,-6)).sqrMagnitude).ToArray();
        // Use the same placement checks on shifted lots when a nominal
        // 8 m grid would skip a buildable patch near a road or ridge.
        var offsets=new[]{Vector2.zero,new Vector2(4,4),new Vector2(0,4),new Vector2(4,0),
            new Vector2(2,2),new Vector2(2,6),new Vector2(6,2),new Vector2(6,6)};
        int before=s.structures[0]+s.structures[1],waves=0;
        for(;waves<14&&s.structures.Sum()<s.SiteLimit*2;waves++){
            for(int side=0;side<2;side++)foreach(var offset in offsets)foreach(var cell in order){
                if(s.structures[side]>=s.SiteLimit)break;
                var p=(cell+offset)*(side==0?1:-1);
                var k=types[s.structures[side]%types.Length];
                if(s.Invalid(k,p,side)!=null)continue;
                int revision=s.grid.Revision;
                Check(s.Place(k,p,side)&&s.grid.Revision>revision&&!s.grid.Free(p),"open site");
                openings++;Audit();
            }
            Finish();
        }
        Check(s.structures.Sum()==2*s.SiteLimit,"limit "+string.Join("/",s.structures));
        Check(openings==finishes&&finishes==2*s.SiteLimit-before,"opening count");
        for(int i=0;i<=1;i++){
            var site=s.units.Last(u=>u.side==i&&u.kind==Kind.Dynamo&&u.alive);
            Check(!s.Place(Kind.Dynamo,site.pos,i),"limit rejection");
            Check(s.Salvage(site,i)&&s.grid.Free(site.pos),"remove");
            s.Tick(Skirmish.Step);Audit();
            Check(s.Place(site.kind,site.pos,i),"rebuild");
            openings++;Finish();
        }
        return $"PASS {s.structures.Sum()} sites in {waves} construction waves, {finishes} completions, two replacements, {steps} power checks, no navigation changes on completion.";
    }
}
