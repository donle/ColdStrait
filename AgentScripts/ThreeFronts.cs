// Simultaneous attacks on the three relay stations. Record actual crossing,
// cohesion and aperture traffic with no enemy fire to obscure movement faults.
using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using Strait;
public static class ThreeFronts
{
    static string Trial(int army,int offset,int mirror,bool trace=false){
        int side=mirror==1?0:1;
        var s=new Skirmish(new BattlePlan(Operation.Control,Sector.Delta,Challenge.Regular,true,army/10-1),null,side){phase=Phase.Running};
        s.units.RemoveAll(u=>u.side!=side);s.Refresh();
        var party=s.units.Where(u=>u.weapon&&!u.building).ToArray();
        int n=party.Length;
        if(n!=army)throw new Exception("deployment");
        for(int i=0;i<60;i++)s.Tick(Skirmish.Step);
        int[] count=new int[5],chosen=new int[n],when=new int[n],finished=new int[n],zones=new int[3];
        var launch=System.Diagnostics.Stopwatch.StartNew();
        for(int j=0;j<n/10;j++){
            var ids=party.Skip(j*10).Take(10).Select(u=>u.id).ToArray();
            int index=(j+offset)%3;
            if(side==1&&index>0)index=3-index;
            s.Execute(new FieldOrder{action=Directive.Attack,squad=ids,point=s.points[index].pos},side);
        }
        float order=(float)launch.Elapsed.TotalMilliseconds;
        int max=0,contacts=0,invalid=0,wrong=0,t=0,last=0;
        int[] ends=new int[n/10],firsts=new int[n/10],crossing=new int[n/10];
        float maxSplit=0;
        string report="";
        for(int i=0;i<3750;i++){
            s.Tick(Skirmish.Step);t=i;
            if(i%3!=2)continue;
            int central=0;
            for(int j=0;j<n;j++){
                var u=party[j];var p=u.pos*mirror;
                if(!s.grid.Free(u.pos))invalid++;
                if(p.x> -43&&p.x< -20&&Mathf.Abs(p.y)<12)central++;
                if(when[j]==0&&Math.Abs(p.x+DeltaTerrain.Channel(-p.y))<1.25f){
                    int k=Mathf.RoundToInt(p.y/25);
                    chosen[j]=k;count[k+2]++;when[j]=i;
                    crossing[j/10]=i;
                    if(firsts[j/10]==0)firsts[j/10]=i;
                    int desired=(j/10+offset)%3;
                    if(k!=(desired==0?0:desired==1?2:-2))wrong++;
                }
                if(!u.directed&&finished[j]==0){finished[j]=i;ends[j/10]=i;}
                if(i%15==14)for(int k=0;k<j;k++)if((party[k].pos-u.pos).sqrMagnitude<.64f*.64f)contacts++;
            }
            for(int h=0;h<3;h++)if(zones[h]==0&&s.points[h].owner==side)zones[h]=i;
            max=Math.Max(central,max);
            if(trace&&i%90==89)report+=$" {i/30+1}s central={central} crossing={when.Count(v=>v>0)} active={party.Count(u=>u.directed)}\n";
            if(party.All(u=>!u.directed)&&last==0)last=i;
            if(i>1800&&last>0&&i-last>210)break;
        }
        int split=0;
        for(int j=0;j<n/10;j++){
            maxSplit=Mathf.Max(maxSplit,(crossing[j]-firsts[j])/30f);
            split+=10-chosen.Skip(j*10).Take(10).GroupBy(x=>x).Max(g=>g.Count());
        }
        var zone=string.Join("/",zones.Select(v=>(int)(v/30)));
        var team=string.Join("/",crossing.Select((v,j)=>(v-firsts[j])/30));
        return $"{army} u{offset} side{side} 5 gates [{string.Join(",",count)}] miss {wrong} split {split} middle peak {max} objective {zone} last {last/30f:F1}s pending {party.Count(u=>u.directed)} intervals {team} invalid {invalid} contacts {contacts} orders {order:F2}ms\n"+report;
    }
    public static string Run()=>Trial(80,0,1)+Trial(80,0,-1)+Trial(40,0,1)+Trial(80,1,1)+Trial(80,2,1);
    public static string Detail()=>Trial(80,0,1,true);
}
