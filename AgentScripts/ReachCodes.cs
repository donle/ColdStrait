using System;
using Strait;

public static class ReachCodes{
    static void Require(bool ok,string what){if(!ok)throw new Exception("Landing code: "+what);}
    public static string Forces(){
        int cases=0;
        int[] dice=new[]{6,4,8,7,1,1,4,3};
        var terrain=ReachTerrain.Shared;
        for(int i=0;i<8;i++){
            foreach(var mode in new[]{Operation.Assault,Operation.Control,Operation.Siege})
            for(int force=0;force<=3;force++)for(byte rival=0;rival<=4;rival++){
                var p=new BattlePlan(mode,Sector.Reach,Challenge.Regular,false,i)
                    .WithLanding(terrain.hints[i],terrain.hints[dice[i]-1],(Opening)force).Against(rival);
                Require(LandingCode.Read(LandingCode.Write(p),false,out var read),"read opening");
                var s=new Skirmish(read);
                int wings=mode==Operation.Siege?2:i+1;
                for(int side=0;side<=1;side++){
                    var fleet=side==0||rival==0?(Opening)force:(Opening)(rival-1);
                    bool mining=fleet==Opening.Industry;
                    int trucks=s.Count(Kind.Mule,side);
                    int kites=fleet==Opening.Recon?4*wings:fleet==Opening.Armour?wings:2*wings-(mining?1:0);
                    Require(trucks==(mining?2:1)&&s.troops[side]==10*wings+(mining?0:1),"force count "+fleet);
                    Require(s.Count(Kind.Kite,side)==kites,"scouts "+fleet+" "+wings);
                    Require(s.funds[side]==p.StartingCash(2950)+(mining?600:0),"finance "+side+" "+fleet);
                }
                cases++;
            }
        }
        return "PASS "+cases+" asymmetric and matched plans, both teams, sizes 10–80, trucks, starting funds and scout counts";
    }
    // Read only the locally generated, public opening strings from the
    // offline handbook test. Never read or change the user's clipboard.
    public static string Guide(){
        int count=0;
        foreach(var code in System.IO.File.ReadLines("Logs/ReachBook/Openings.txt")){
            Require(LandingCode.Read(code,false,out var plan)&&plan.ValidStart,"guide import "+code);
            Require(code==LandingCode.Write(plan),"guide round trip "+code);
            var map=FieldLayout.For(plan);
            var s=new Skirmish(plan);
            for(int side=0;side<2;side++){
                int wings=plan.Defence?2:plan.extraGroups+1;
                int mobile=plan.Build?1:wings*10+(plan.Force(side)==Opening.Industry?0:1);
                Require(s.troops[side]==mobile,"guide force "+code);
                Require(s.headquarters[side].pos==map.Base(side),"guide location "+code);
                Require(s.layout.ore[side]==map.ore[side],"guide ore "+code);
            }
            count++;
        }
        Require(count>=108,"incomplete survey");
        return "PASS "+count+" offline guide codes imported with real forces and bases";
    }
    public static string Run(){
        var terrain=ReachTerrain.Shared;
        var dice=new Random(1383);
        int passed=0;
        foreach(bool online in new[]{false,true})
        for(byte i=0;i<=(online?2:3);i++)
        for(byte j=0;j<(online?1:3);j++)
        for(byte k=0;k<(i<=1?8:1);k++)
        for(byte force=0;force<(i==2?1:4);force++){
            var p=new BattlePlan((Operation)i,Sector.Reach,(Challenge)j,online,k).WithLanding(0,0,(Opening)force);
            for(int t=0;t<32;t++){
                if(t>0)p=terrain.Roll(p,(Approach)(t%4),dice).Against((byte)(t%5));
                string encoded=LandingCode.Write(p);
                Require(LandingCode.Read(" "+encoded+"\n",online,out var next),"read "+encoded);
                Require(next.mode==p.mode&&next.extraGroups==p.extraGroups&&next.difficulty==p.difficulty&&
                    next.duel==online&&next.opening==p.opening&&next.rival==p.rival&&next.landingA==terrain.Drop(p,0)&&
                    next.landingB==terrain.Drop(p,1)&&LandingCode.Write(next)==encoded,"round trip "+encoded);
                passed++;
            }
        }
        Require(LandingCode.Write(BattlePlan.OpenField)=="R41/-22,84/-45,-94/1241","default");
        string head="R41/-22,84/-45,-94/";
        string[] invalid={null,"","\n","/","R41/0,0/0,0/1241","R41/-22,84/-22,84/1241","R41/-188,0/-45,-94/1241",
            "R41/-22,84/2147483648,-94/1241","R41/175,140/-45,-94/1241","R41/x,84/-45,-94/1241",
            "R41/-22,84/-45,-94/1241/extra","A41/-22,84/-45,-94/1241",head+"abcd",head+"1201",
            head+"1291",head+"1441",head+"3242",head+"3212",head+"4221",head+"1215",head+"5211",head+"0121",
            head+"11110",head+"12135",head+"31112",head+"1111"+new string(' ',63)};
        foreach(string code in invalid)Require(!LandingCode.Read(code,false,out _),"accepted malformed "+code);
        Require(!LandingCode.Read(head+"12112",true,out _),"online asymmetric");
        Require(!LandingCode.Read(head+"4211",true,out _),"online survival");
        Require(LandingCode.Read(head+"2284",true,out var twin)&&twin.duel&&twin.extraGroups==7,"online");
        return $"PASS {passed} round trips, {invalid.Length} invalid inputs, multiplayer restrictions and default opening";
    }
}
