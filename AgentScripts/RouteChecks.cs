using System;
using System.Collections.Generic;
using UnityEngine;
using Strait;
using System.Reflection;
using LiveGrid=Strait.Grid;

// Edit mode with ColdStrait open. Check the order and location of each
// corner against the route set before the search-loop optimisation.
// The hash is a regression checksum of the list of centimetre positions.
public static class RouteChecks {
    struct Sample {
        public Vector2 from,to;
        public int clearance;
        public bool live;
        public int[] delay;
    }
    // Per sector, cover the original terrain, a partial closure, then a
    // long wall that reaches or nearly reaches the northern edge.
    static readonly uint[] Expected={
        0x53e00a88u, 0x519b6b07u, 0x59cb2c7fu, // Basin
        0xcab75c08u, 0xe1ebc32bu, 0xf0705e69u, // Glacier
        0x987fc5a4u, 0x67dd755eu, 0xc6e3a92au, // Harbour
        0xa98dc758u, 0x03a42c52u, 0x09982d63u, // Delta
    };
    const int Gap=193;
    static int Seed(int id)=>unchecked((int)(id*2654435761U+443U));
    static Sample[] Set(Skirmish s,int count,int seed){
        var rng=new System.Random(seed);
        int x=s.layout.X,z=s.layout.Z;
        var list=new Sample[count];
        for(int i=0;i<count;i++){
            var from=new Vector2((.51f+.49f*(float)rng.NextDouble())*-x,rng.Next(-z,z+1));
            var to=new Vector2((.49f+.51f*(float)rng.NextDouble())*x,rng.Next(-z,z+1));
            if(i%5==4)from=new Vector2(rng.Next(-x,x+1),rng.Next(-z,z+1));
            if(i%9==8)to=new Vector2(rng.Next(-x,x+1),rng.Next(-z,z+1));
            if(i%13==2)from=new Vector2(-x,i%2==0?z:-z);
            if(i%13==7)to=new Vector2(x,i%2==0?-z:z);
            int margin=i%4==3?1+rng.Next(6):6;
            int[] q=i%3==0?null:new int[11];
            if(q!=null)for(int j=1;j<=10;j++)q[j]=rng.Next(4)==0?0:rng.Next(58);
            if(i%11==0&&q!=null)for(int j=1;j<=5;j++)q[j]=j==1+i%5?0:180;
            list[i]=new Sample{from=(i%2==0?from:to),to=(i%2==0?to:from),delay=q,live=i%5==0,clearance=margin};
        }
        return list;
    }
    static void Mix(ref uint digest,int value)=>digest=unchecked((digest^(uint)value)*16777619u);
    // Independently seal both map edges. On the delta a wall placed
    // every five metres can leave a one-cell slit on the northern rim.
    static int OpenAndClose(Skirmish s){
        int checks=0;
        var route=new List<Vector2>();
        var grid=s.grid;
        int last=s.layout.Z;
        if(grid.Free(new Vector2(16,last))){
            s.Spawn(Kind.Dynamo,0,new Vector2(16,last));
            s.Refresh();
        }
        for(int z=-last;z<=last;z++)
            if(grid.Free(new Vector2(16,z)))throw new Exception("Incomplete test wall at "+z);
        foreach(bool sealedOff in new[]{true,false}){
            if(!sealedOff){
                foreach(var u in s.units)if(u.kind==Kind.Dynamo)u.hp=0;
                s.Refresh();
            }
            foreach(int sign in new[]{1,-1})foreach(int z in new[]{-17,0,17}){
                int x=s.layout.X-5;
                var origin=grid.Spawn(new Vector2(-x*sign,z));
                var destination=grid.Spawn(new Vector2(x*sign,-z));
                if((origin.x-16)*(destination.x-16)>=0)throw new Exception("Invalid barrier test");
                grid.Path(origin,destination,route,3);
                if(route.Count==0)throw new Exception("No approach to wall");
                var from=origin;
                for(int i=route.Count-1;i>=0;i--){
                    var at=route[i];
                    if(!grid.Clear(from,at)||sealedOff&&(at.x-16)*(origin.x-16)<=0)
                        throw new Exception($"Invalid leg {from} to {at}, sealed {sealedOff}");
                    from=at;
                }
                if(!sealedOff&&route[0]!=destination)throw new Exception("Route stayed closed");
                checks++;
            }
        }
        return checks;
    }
    public static string Run(){
        int trials=0,points=0,barriers=0;
        var corners=new List<Vector2>(160);
        var checks=new List<string>(12);
        if(!GameObject.Find("Basin 09"))throw new Exception("Open ColdStrait.unity");
        foreach(Sector sector in new[]{Sector.Basin,Sector.Glacier,Sector.Harbour,Sector.Delta}){
            var scene=GameObject.Find("Basin 09")?.transform;
            var s=new Skirmish(new BattlePlan(Operation.Control,sector,Challenge.Regular,true,7),scene){phase=Phase.Running};
            var traffic=(byte[])typeof(LiveGrid).GetField("traffic",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(s.grid);
            for(int j=0;j<traffic.Length;j++)traffic[j]=(byte)(((j*31+j/9)%27)<6?Math.Abs(Seed(j)%24):0);
            for(int change=0;change<3;change++){
                if(change==1){
                    if(s.layout.Large)for(int z=-2;z<=2;z++)s.Spawn(Kind.Dynamo,0,new Vector2(32,6*z));
                    else for(int z=-2;z<=2;z++)s.Spawn(Kind.Dynamo,0,new Vector2(-6,6*z));
                }
                if(change==2){
                    foreach(var u in s.units)if(u.kind==Kind.Dynamo)u.hp=0;
                    for(int z=-s.layout.Z;z<=s.layout.Z;z+=5)s.Spawn(Kind.Dynamo,0,new Vector2(16,z));
                }
                s.Refresh();
                var batch=Set(s,change==2?36:142,Gap*(int)sector+change);
                uint signature=2166136261u;
                foreach(var sample in batch){
                    s.grid.Path(sample.from,sample.to,corners,sample.clearance,sample.live,sample.delay);
                    Mix(ref signature,corners.Count);
                    foreach(var p in corners){
                        if(!s.grid.Free(p))throw new Exception($"Blocked waypoint {p:F2} in {sector} {change}, trial {trials}");
                        Mix(ref signature,Mathf.RoundToInt(p.x*100));
                        Mix(ref signature,Mathf.RoundToInt(p.y*100));
                    }
                    trials++;points+=corners.Count;
                }
                if(signature!=Expected[checks.Count])
                    throw new Exception($"Route drift in {sector}/{change}: expected {Expected[checks.Count]:x8} got {signature:x8}");
                checks.Add($"{sector}/{change} {signature:x8}");
            }
            barriers+=OpenAndClose(s);
        }
        string codes=string.Join(" | ",checks);
        return $"PASS {trials} routes, {points} corners. {barriers} barrier and reopening checks. {codes}";
    }
}
