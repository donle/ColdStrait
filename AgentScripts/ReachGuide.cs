using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using Strait;
using UnityEngine;

public static class ReachGuide {
    // Query the real deployment chart solver. Nothing in the handbook may
    // depend on current line of sight, issued orders or either army.
    public static string Run(){
        const string file="Logs/ReachBook/Journeys.tsv";
        var guide=typeof(FieldLayout).Assembly.GetType("Strait.ShoreGuide",true);
        var pick=guide.GetMethod("For",BindingFlags.Public|BindingFlags.Static);
        var plot=guide.GetMethod("Plot",BindingFlags.Public|BindingFlags.Instance);
        var path=new List<Vector2>(64);
        var rows=new StringBuilder();
        int openings=0,routes=0;
        var centres=new HashSet<Vector2>();
        Strait.Grid grid=null;
        var links=new StringBuilder();
        void Coverage(Vector2 from){
            if(!centres.Add(from))return;
            foreach(int r in new[]{34,36}){
                int size=2*r+1;
                var pixels=new byte[size*size];
                var overlay=new BuildCoverage(r==34?Kind.Bastion:Kind.Relay);
                if(!overlay.Refresh(grid.map.terrain,from)||overlay.Refresh(grid.map.terrain,from)||overlay.size!=size)
                    throw new Exception("Coverage cache did not settle");
                for(int j=0;j<size;j++)for(int i=0;i<size;i++){
                    int x=i-r,z=r-j;
                    Vector2 to=from+new Vector2(x,z);
                    if(x*x+z*z<r*r&&Mathf.Abs(to.x)<=ReachTerrain.X&&Mathf.Abs(to.y)<=ReachTerrain.Z&&grid.Linked(from,to))
                        pixels[i+j*size]=1;
                    if((overlay.pixels[i+(size-1-j)*size]>0)!=(pixels[i+j*size]>0))
                        throw new Exception("Incorrect supply edge at "+from+" towards "+to);
                }
                links.Append((int)from.x).Append('\t').Append((int)from.y).Append('\t').Append(r).Append('\t').Append(Convert.ToBase64String(pixels)).Append('\n');
            }
        }
        foreach(string code in File.ReadLines("Logs/ReachBook/Openings.txt")){
            if(!LandingCode.Read(code,false,out var plan)||!plan.ValidStart)throw new Exception(code);
            var map=FieldLayout.For(plan);
            if(grid==null){
                grid=new Strait.Grid();
                grid.Configure(null,map,Array.Empty<RadioPost>());
                foreach(var ore in map.ore)Coverage(ore);
                for(int i=0;i<3;i++)Coverage(map.Point(i));
            }
            Coverage(map.Base(0));Coverage(map.Base(1));
            var sheet=pick.Invoke(null,new object[]{map,plan.Capture});
            void Trace(int side,int target,Vector2 goal){
                var from=map.Base(side);
                plot.Invoke(sheet,new object[]{path,from,goal,0});
                float length=0;
                rows.Append(code).Append('\t').Append(side).Append('\t').Append(target).Append('\t');
                void Mark(Vector2 v){
                    if(v.x!=Mathf.Round(v.x)||v.y!=Mathf.Round(v.y))throw new Exception("Expected whole metre nodes");
                    rows.Append((int)v.x+ReachTerrain.X+((int)v.y+ReachTerrain.Z)*(2*ReachTerrain.X+1));
                }
                Mark(from);
                foreach(var p in path){
                    length+=(from-p).magnitude;
                    rows.Append(',');Mark(p);from=p;
                }
                rows.Append('\t').Append(Mathf.RoundToInt(length)).Append('\n');
                routes++;
            }
            Trace(0,0,map.Base(1));
            for(int side=0;side<2;side++){
                for(int i=0;i<map.ore.Length;i++)Trace(side,i+1,map.ore[i]);
                for(int i=0;i<(plan.Capture?3:1);i++)Trace(side,21+i,map.Point(i));
            }
            openings++;
        }
        if(openings<108||routes<43*openings)throw new Exception("Too few routes");
        File.WriteAllText(file,rows.ToString(),new UTF8Encoding(false));
        File.WriteAllText("Logs/ReachBook/Links.tsv",links.ToString(),new UTF8Encoding(false));
        return $"PASS {centres.Count*2} linked areas and {routes} deployment paths from {openings} openings in {file}";
    }
}
