using System;
using System.Globalization;
using UnityEngine;

namespace Strait
{
    // The guide and the game share a small, portable, versioned string.
    // Coordinates are metres, never a seed. No player identity, progress,
    // machine address, room key or other local data is included.
    public static class LandingCode
    {
        public static string Write(BattlePlan plan){
            if(!plan.FreeStart||!plan.ValidStart||plan.mode>Operation.Siege&&!plan.Oil)return "";
            var map=plan.Chart;
            string Location(int side){
                var p=ReachTerrain.Position(map.Drop(plan,side));
                return FormattableString.Invariant($"{(int)p.x},{(int)p.y}");
            }
            return FormattableString.Invariant($"{(plan.Sea?"T51":"R41")}/{Location(0)}/{Location(1)}/{(plan.Oil?5:(int)plan.mode+1)}{(int)plan.difficulty+1}{plan.extraGroups+1}{(int)plan.opening+1}")+
                (plan.rival==0?"":plan.rival.ToString(CultureInfo.InvariantCulture));
        }
        static bool Point(string text,out int id){
            id=0;var coordinates=text.Split(',');
            if(coordinates.Length!=2)return false;
            bool Number(string s,out int v)=>int.TryParse(s,NumberStyles.AllowLeadingSign,CultureInfo.InvariantCulture,out v);
            if(!Number(coordinates[0],out int x)||x< -ReachTerrain.X||x>ReachTerrain.X||
               !Number(coordinates[1],out int z)||z< -ReachTerrain.Z||z>ReachTerrain.Z)return false;
            id=ReachTerrain.Cell(x,z);
            return true;
        }
        public static bool Read(string text,bool duel,out BattlePlan result){
            result=default;
            if(string.IsNullOrEmpty(text)||text.Length>48)return false;
            var pieces=text.Trim().Split('/');
            if(pieces.Length!=4||(pieces[0]!="R41"&&pieces[0]!="T51")||(pieces[3].Length!=4&&pieces[3].Length!=5)||
               !Point(pieces[1],out int a)||!Point(pieces[2],out int b))return false;
            string code=pieces[3];
            int mode=code[0]-'1',level=code[1]-'1',size=code[2]-'1',force=code[3]-'1';
            bool oil=pieces[0]=="T51"&&mode==4;
            if(!oil&&(uint)mode>(duel?2:3)||(uint)level>2||(uint)size>7||(uint)force>3||
               mode==2&&force!=0||mode>1&&!oil&&size!=0)return false;
            int rival=code.Length==5?code[4]-'0':0;
            if(code.Length==5&&(rival<1||rival>4||mode==2||duel))return false;
            var plan=new BattlePlan(oil?Operation.OilRush:(Operation)mode,pieces[0]=="T51"?Sector.Tide:Sector.Reach,(Challenge)level,duel,size)
                .WithLanding(a,b,(Opening)force).Against((byte)rival);
            if(!plan.ValidStart)return false;
            result=plan;
            return true;
        }
    }
}
