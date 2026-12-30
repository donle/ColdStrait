using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Strait
{
    // Coordinates are addresses on the public one-metre survey. Transmit an
    // address, never a random seed or a rounded screen position, to the peer.
    public enum Opening : byte { Combined, Armour, Recon, Industry }
    public enum Approach : byte { Any, Neighbours, Across, Distant }

    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class ReachTerrain
    {
        public const int X=175,Z=140;
        const int U=192,V=152,Stride=2*U+1,Rows=2*V+1,Cells=Stride*Rows;
        public const int Separation=76;
        public const int MaxDeposits=20;
        public readonly struct Gate
        {
            public readonly int arm,width;
            public readonly Vector2 centre,axis;
            internal Gate(BinaryReader reader) {
                arm=reader.ReadByte();width=reader.ReadByte();
                centre=new Vector2(reader.ReadSingle(),reader.ReadSingle());
                axis=new Vector2(reader.ReadSingle(),reader.ReadSingle());
            }
            public Vector2 Right=>new(axis.y,-axis.x);
            public bool Ford=>width==0;
        }
        public readonly Vector2[] towers,seams;
        public readonly int[] hints;
        public readonly Vector3[] crags;
        public readonly Gate[] gates;
        readonly byte[] materials,shores,passages,ramps,flags,capacity,elevation,roads,coast,lots;
        readonly int[] legal;
        public int Count=>legal.Length;
        public int Site(int index)=>legal[index];
        static ReachTerrain instance,tidal;
        public bool Naval=>channels!=null;
        public readonly Hydrography channels;
        public static ReachTerrain Tide=>tidal??=new ReachTerrain(true);
        public static ReachTerrain Shared=>instance??=new ReachTerrain();
        public static int Cell(int x,int z)=>x+U+(z+V)*Stride;
        public static int Cell(Vector2 p)=>Cell(Mathf.RoundToInt(p.x),Mathf.RoundToInt(p.y));
        public static Vector2 Position(int id)=>new(id%Stride-U,id/Stride-V);

        // Distances on the empty map, shared by the simulation and the
        // independent plotting grids. Costs never include transient blockers.
        internal readonly ushort[] distances,crossings,columns;
        internal static ushort[] ReadTable(string path,uint magic,int layers,int count){
            var raw=Resources.Load<TextAsset>(path);
            if(!raw||raw.dataSize!=count*sizeof(ushort)+10)throw new InvalidDataException("Missing Reach distance table");
            var bytes=raw.bytes;
            using var reader=new BinaryReader(new MemoryStream(bytes,false));
            if(reader.ReadUInt32()!=magic||reader.ReadUInt16()!=2*X+1||
               reader.ReadUInt16()!=2*Z+1||reader.ReadUInt16()!=layers)
                throw new InvalidDataException("Invalid Reach navigation table");
            var table=new ushort[count];
            if(BitConverter.IsLittleEndian)Buffer.BlockCopy(bytes,10,table,0,count*2);
            else for(int i=0;i<count;i++)table[i]=reader.ReadUInt16();
            return table;
        }
        ReachTerrain(bool sea=false){
            const int count=(2*X+1)*(2*Z+1);
            var file=sea?"Ground/Tide":"Ground/Reach";
            distances=ReadTable(file+"Distances",0x31415452,16,count*16);
            if(sea)channels=new Hydrography();
            // One 11-row block per bank, plus one for the ten crossings.
            int rows=sea?66:44;
            crossings=ReadTable(file+"Crossings",0x31505452,10,(count+rows)*11);
            columns=ReadTable(file+"Columns",0x31575452,10,(count+rows)*11);
            var data=Resources.Load<TextAsset>(file+"Field");
            if(!data)throw new InvalidDataException("Missing Reach field");
            using var stream=new MemoryStream(data.bytes,false);
            using var reader=new BinaryReader(stream);
            if(reader.ReadUInt32()!=0x31525343||reader.ReadUInt16()!=U||reader.ReadUInt16()!=V)
                throw new InvalidDataException("Reach field format");
            towers=new Vector2[reader.ReadUInt16()];seams=new Vector2[reader.ReadUInt16()];
            gates=new Gate[reader.ReadUInt16()+1];crags=new Vector3[reader.ReadUInt16()];
            hints=new int[reader.ReadUInt16()];
            if(towers.Length!=3||seams.Length!=MaxDeposits-2||gates.Length!=11||hints.Length!=8)
                throw new InvalidDataException("Reach field dimensions");
            Vector2 Pair()=>new(reader.ReadInt16(),reader.ReadInt16());
            for(int n=0;n<towers.Length;n++)towers[n]=Pair();
            for(int n=0;n<seams.Length;n++)seams[n]=Pair();
            for(int n=0;n<hints.Length;n++)hints[n]=Cell(Pair());
            for(int n=1;n<gates.Length;n++)gates[n]=new Gate(reader);
            for(int n=0;n<crags.Length;n++)crags[n]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
            if(stream.Length-stream.Position!=Cells*19)throw new InvalidDataException("Truncated Reach field");
            materials=reader.ReadBytes(Cells);shores=reader.ReadBytes(Cells);
            passages=reader.ReadBytes(Cells);ramps=reader.ReadBytes(Cells);
            flags=reader.ReadBytes(Cells);capacity=reader.ReadBytes(Cells);elevation=reader.ReadBytes(Cells);
            roads=reader.ReadBytes(Cells);coast=reader.ReadBytes(Cells);lots=reader.ReadBytes(Cells*10);
            var sites=new List<int>(18000);
            for(int i=0;i<Cells;i++)if(Suitable(i))sites.Add(i);
            legal=sites.ToArray();IndexBanks();
            foreach(int hint in hints)if(!Suitable(hint))throw new InvalidDataException("Invalid Reach landing");
        }
        // A summed-area table of shoreline and bank transitions avoids
        // sampling long clear segments for every candidate building.
        readonly int[] breaks=new int[(2*X+2)*(2*Z+2)];
        void IndexBanks(){
            const int stride=2*X+2;
            for(int z=-Z;z<=Z;z++){
                int row=(z+Z+1)*stride,count=0;
                for(int x=-X;x<=X;x++){
                    int i=Cell(x,z);
                    byte bank=shores[i];
                    if(bank==0||bank!=shores[i-1]||bank!=shores[i-Stride])count++;
                    int k=row+x+X+1;
                    breaks[k]=breaks[k-stride]+count;
                }
            }
        }
        // Orders placed on integer survey squares have an exact grid trace.
        // Crossing a corner touches both neighbouring cells. This prevents
        // stretching a power connection diagonally through two cliff faces.
        internal bool LandLine(int x0,int z0,int x1,int z1){
            int tile=Cell(x0,z0);
            byte bank=shores[tile];
            if(bank==0||shores[Cell(x1,z1)]!=bank)return false;
            const int stride=2*X+2;
            int l=Math.Min(x0,x1)+X,r=Math.Max(x0,x1)+X+1;
            int bottom=(Math.Min(z0,z1)+Z)*stride,top=(Math.Max(z0,z1)+Z+1)*stride;
            if(breaks[top+r]-breaks[top+l]==breaks[bottom+r]-breaks[bottom+l])return true;
            int dx=Math.Abs(x1-x0),dz=Math.Abs(z1-z0),sx=x0<x1?1:-1,sz=z0<z1?Stride:-Stride;
            int tx=dz,tz=dx;
            for(int remaining=dx+dz;remaining>0;remaining--){
                if(tx==tz){
                    if(shores[tile+sx]!=bank||shores[tile+sz]!=bank)return false;
                    tile+=sx+sz;tx+=dz*2;tz+=dx*2;remaining--;
                }else if(tx<tz){tile+=sx;tx+=dz*2;}
                else{tile+=sz;tz+=dx*2;}
                if(shores[tile]!=bank)return false;
            }
            return true;
        }
        internal bool ClearBank(Vector2 a,Vector2 b){
            const int stride=2*X+2;
            int x0=Mathf.RoundToInt(a.x)+X,x1=Mathf.RoundToInt(b.x)+X;
            int z0=Mathf.RoundToInt(a.y)+Z,z1=Mathf.RoundToInt(b.y)+Z;
            int l=Math.Min(x0,x1),r=Math.Max(x0,x1)+1;
            int bottom=Math.Min(z0,z1)*stride,top=(Math.Max(z0,z1)+1)*stride;
            return breaks[top+r]-breaks[top+l]==breaks[bottom+r]-breaks[bottom+l];
        }
        internal void Grade(float radius,byte[] mask){
            int w=X-Mathf.CeilToInt(radius),h=Z-Mathf.CeilToInt(radius);
            int threshold=Mathf.CeilToInt(radius*40);
            for(int z=-h;z<=h;z++){
                int cell=Cell(-w,z),index=(z+Z)*(2*X+1)+X-w;
                for(int x=-w;x<=w;x++,cell++,index++)
                    if(capacity[cell]>=threshold)mask[index]=255;
            }
        }
        public Surface At(int i)=>(Surface)materials[i];
        public byte Shore(int i)=>shores[i];
        public byte GateAt(int i)=>passages[i];
        public int Ramp(Vector2 p)=>Mathf.Abs(p.x)<=X&&Mathf.Abs(p.y)<=Z?ramps[Cell(p)]:0;
        public bool Obscures(int i)=>(flags[i]&1)!=0;
        public byte Parking(int i)=>shores[i]==0?(byte)0:(byte)(shores[i]|((flags[i]&2)!=0?8:0));
        public bool Level(Vector2 p,float radius)=>capacity[Cell(p)]>=Mathf.CeilToInt(radius*40);
        public bool High(int i)=>elevation[i]>86;
        public float Road(Vector2 p)=>(roads[Cell(p)]-128)*.125f;
        public float Bank(int i)=>(coast[i]-128)*.125f;
        public float Height(Vector2 p){
            if(Mathf.Abs(p.x)>=U||Mathf.Abs(p.y)>=V)return 0;
            int x=Mathf.FloorToInt(p.x),z=Mathf.FloorToInt(p.y),i=Cell(x,z);
            float u=p.x-x,v=p.y-z;
            return .02f*Mathf.LerpUnclamped(
                Mathf.LerpUnclamped(elevation[i],elevation[i+1],u),
                Mathf.LerpUnclamped(elevation[i+Stride],elevation[i+Stride+1],u),v);
        }
        public Vector3 Normal(Vector2 p)=>new Vector3(Height(p-Vector2.right)-Height(p+Vector2.right),2,
            Height(p-Vector2.up)-Height(p+Vector2.up)).normalized;

        // Slot order is shared with SourceArt/Reach/bake_reach.py.
        public Vector2 Lot(int id,int slot){
            int offset=id*10+slot*2;
            return Position(id)+new Vector2(unchecked((sbyte)lots[offset]),unchecked((sbyte)lots[offset+1]));
        }
        public bool Suitable(int id)=>(uint)id<Cells&&(lots[id*10]!=0||lots[id*10+1]!=0);
        public bool Pairable(int id,int other)=>Suitable(id)&&Suitable(other)&&
            (Position(id)-Position(other)).sqrMagnitude>=Separation*Separation;
        public int Drop(BattlePlan setup,int side){
            int id=side==0?setup.landingA:setup.landingB;
            return id==0?hints[side==0?2:7]:id;
        }
        public bool Valid(BattlePlan setup)=>Pairable(Drop(setup,0),Drop(setup,1));
        public int Nearest(Vector2 aim,int other=0){
            int best=0;
            float distance=float.PositiveInfinity;
            var partner=Position(other);
            for(int i=0;i<legal.Length;i++){
                int id=legal[i];
                var p=Position(id);
                float d=(aim-p).sqrMagnitude;
                if(d>=distance||other!=0&&(p-partner).sqrMagnitude<Separation*Separation)continue;
                best=id;distance=d;
            }
            return best;
        }
        internal bool Match(int a,int b,Approach style){
            float d=(Position(a)-Position(b)).sqrMagnitude;
            if(d<Separation*Separation)return false;
            return style switch{
                Approach.Neighbours=>shores[a]==shores[b]&&d<=137*137,
                Approach.Across=>shores[a]!=shores[b]&&d<=165*165,
                Approach.Distant=>d>=238*238,
                _=>true
            };
        }
        // At the limit of a peninsula the requested strategy can leave a
        // single valid rival among 17,007. Scan exactly once, then use
        // reservoir sampling to give every alternative the same chance.
        // A null random source counts matches without changing the plan.
        public BattlePlan Opponent(BattlePlan plan,Approach style,System.Random dice,out int count){
            int home=Drop(plan,0),current=Drop(plan,1),choices=0;
            count=0;
            if(!Suitable(home))return plan;
            foreach(int other in legal){
                if(!Match(home,other,style))continue;
                count++;
                if(dice==null||other==current)continue;
                if(dice.Next(++choices)==0)plan.landingB=other;
            }
            return plan;
        }
        // Menu only. The actual fixed-tick simulation uses the two explicit IDs.
        public BattlePlan Roll(BattlePlan plan,Approach style,System.Random dice,bool keepFirst=false){
            if(keepFirst)return Opponent(plan,style,dice,out _);
            int first=Drop(plan,0),second=Drop(plan,1);
            for(int attempt=0;attempt<4000;attempt++){
                int a=legal[dice.Next(legal.Length)];
                int b=legal[dice.Next(legal.Length)];
                if(a==first&&b==second||!Match(a,b,style))continue;
                plan.landingA=a;plan.landingB=b;
                return plan;
            }
            return plan;
        }
        public string Region(int id)=>Naval?shores[id] switch{
            1=>"西岬",2=>"北岭",3=>"西洲",4=>"东港",5=>"南湾",_=>"河口"
        }:shores[id] switch{1=>"西岬",2=>"北岭",3=>"南湾",_=>"河口"};
    }
}
