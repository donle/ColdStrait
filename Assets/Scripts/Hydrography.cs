using System;
using System.IO;
using UnityEngine;

namespace Strait
{
    // Every port has a coast, an offshore footprint and a clear launch point.
    // For beach landings the first two positions form a traversable pair.
    public readonly struct Mooring
    {
        public readonly Vector2 sea,land,launch;
        public readonly int coast;
        internal Mooring(BinaryReader data){
            sea=Hydrography.Read(data);
            land=Hydrography.Read(data);
            launch=Hydrography.Read(data);
            coast=data.ReadByte();
        }
        public Vector2 Facing=>(sea-land).normalized;
        public bool Valid=>coast!=0;
    }

    // A shared immutable survey. In particular, neither side can sense an
    // unseen oil platform by hovering an objective before the game starts.
    public sealed class Hydrography
    {
        public const float PortRange=50;
        internal const int X=ReachTerrain.X,Z=ReachTerrain.Z,W=X*2+1,H=Z*2+1,N=W*H;
        public readonly Vector2[] fields;
        public readonly Mooring[] ports,beaches;
        internal readonly byte[] prices;
        internal readonly ushort[] distances;
        internal static Vector2 Read(BinaryReader data)=>new(data.ReadInt16(),data.ReadInt16());
        internal Hydrography(){
            var raw=Resources.Load<TextAsset>("Ground/TideChannels");
            if(!raw)throw new InvalidDataException("Missing navigation chart");
            using var data=new BinaryReader(new MemoryStream(raw.bytes,false));
            if(data.ReadUInt32()!=0x31575343||data.ReadUInt16()!=W||data.ReadUInt16()!=H)
                throw new InvalidDataException("Invalid navigation chart");
            fields=new Vector2[data.ReadUInt16()];
            ports=new Mooring[data.ReadUInt16()];beaches=new Mooring[data.ReadUInt16()];
            prices=data.ReadBytes(N);
            for(int i=0;i<fields.Length;i++)fields[i]=Read(data);
            for(int i=0;i<ports.Length;i++)ports[i]=new Mooring(data);
            for(int i=0;i<beaches.Length;i++)beaches[i]=new Mooring(data);
            distances=ReachTerrain.ReadTable("Ground/TideLanes",0x31415452,16,N*16);
        }
        internal static int Id(Vector2 p)=>Mathf.RoundToInt(p.x)+X+(Mathf.RoundToInt(p.y)+Z)*W;
        internal static Vector2 At(int id)=>new(id%W-X,id/W-Z);
        internal static bool Inside(Vector2 p)=>Mathf.Abs(p.x)<=X&&Mathf.Abs(p.y)<=Z;
        public bool Water(Vector2 p)=>Inside(p)&&prices[Id(p)]!=0;
        public int Oil(Vector2 p,float radius=5){
            int choice=-1;
            float near=radius*radius;
            for(int i=0;i<fields.Length;i++){
                float d=(fields[i]-p).sqrMagnitude;
                if(d<=near){near=d;choice=i;}
            }
            return choice;
        }
        public Mooring Port(Vector2 point,int bank=0,float limit=PortRange,Mooring avoid=default){
            float best=float.MaxValue;
            Mooring result=default;
            foreach(var dock in ports){
                if(bank!=0&&dock.coast!=bank)continue;
                float d=(dock.sea-point).sqrMagnitude;
                if(d>limit*limit)continue;
                if(avoid.Valid&&((dock.sea-avoid.sea).sqrMagnitude<18*18||
                   (dock.launch-avoid.launch).sqrMagnitude<11*11||
                   (dock.launch-avoid.sea).sqrMagnitude<81||(dock.sea-avoid.launch).sqrMagnitude<81))continue;
                // Prefer a quay facing away from the home shore, with a short
                // overland trip to the water. Ties follow chart order.
                // Once a blueprint snaps to a slot it must keep that exact slot
                // through placement, spawning and the supply overlay.
                if(d==0)return dock;
                float cost=bank==0?d:d+.38f*(dock.land-point).sqrMagnitude;
                if(cost>=best)continue;
                best=cost;result=dock;
            }
            return result;
        }
        public Mooring Beach(Vector2 p,int bank=0,bool fromWater=false){
            float best=float.MaxValue;
            Mooring result=default;
            foreach(var beach in beaches){
                if(bank!=0&&beach.coast!=bank)continue;
                float d=((fromWater?beach.sea:beach.land)-p).sqrMagnitude;
                if(d>=best)continue;
                result=beach;best=d;
            }
            return result;
        }
    }
}
