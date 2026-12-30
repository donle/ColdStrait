using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Threading.Tasks;
using UnityEngine;

namespace Strait
{
    // Direct play between two trusted desktops on the same LAN. No discovery packets,
    // account or remote service. The host sequences both players' requests each tick.
    public sealed class DuelLink : IDisposable
    {
        public const int Port=38917;
        public enum Mode{ Idle, Listening, Dialing, Negotiating, Ready, Live, Dropped }
        const int Version=0x4353540E, MaxCommands=24, MaxFrame=32768;
        enum Packet:byte{ Hello, Setup, Ready, Input, Step, Heartbeat }
        public Mode State {get;private set;}
        public BattlePlan Plan{get;private set;}
        public bool Host{get;private set;}
        public string Address{get;private set;}
        public int Code{get;private set;}
        public string Problem{get;private set;}
        public bool Playing=>State==Mode.Live;
        public bool Busy=>State>=Mode.Listening&&State<=Mode.Live;
        TcpListener listener;
        TcpClient peer;
        Task connecting;
        Socket socket;
        readonly byte[] incoming=new byte[65536],outgoing=new byte[65536];
        int filled,sent,waiting;
        readonly MemoryStream readStream,writeStream;
        readonly BinaryReader reader;
        readonly BinaryWriter writer;
        readonly List<FieldOrder> home=new(MaxCommands),away=new(MaxCommands);
        float lastActivity;
        public DuelLink(){
            readStream=new MemoryStream(incoming,false);reader=new BinaryReader(readStream);
            writeStream=new MemoryStream(new byte[MaxFrame],0,MaxFrame,true,true);writer=new BinaryWriter(writeStream);
        }
        static bool LocalAddress(IPAddress address){
            if(address.AddressFamily!=AddressFamily.InterNetwork)return false;
            var a=address.GetAddressBytes();
            return a[0]==10||a[0]==127||(a[0]==172&&a[1]>=16&&a[1]<=31)||
                (a[0]==192&&a[1]==168)||(a[0]==169&&a[1]==254);
        }
        public static string Interface(){
            try{
                foreach(var net in NetworkInterface.GetAllNetworkInterfaces()){
                    if(net.OperationalStatus!=OperationalStatus.Up||net.NetworkInterfaceType==NetworkInterfaceType.Loopback)continue;
                    foreach(var address in net.GetIPProperties().UnicastAddresses)
                        if(LocalAddress(address.Address)&&!IPAddress.IsLoopback(address.Address))return address.Address.ToString();
                }
            }catch(NetworkInformationException){}
            catch(NotSupportedException){}
            return IPAddress.Loopback.ToString();
        }
        public void Listen(BattlePlan plan,string ip){
            Close();Host=true;Address=ip;Problem=null;
            if(!IPAddress.TryParse(ip,out var address)||!LocalAddress(address)||!plan.DuelRule){Drop("请选择局域网地址和对战规则");return;}
            Plan=new BattlePlan(plan.mode,plan.sector,Challenge.Regular,true,plan.extraGroups)
                .WithLanding(plan.landingA,plan.landingB,plan.opening);
            if(!Plan.ValidStart)throw new InvalidDataException("Invalid landing sites");
            Code=UnityEngine.Random.Range(100000,1000000);
            try{
                listener=new TcpListener(address,Port);listener.Start(1);
                State=Mode.Listening;
            }catch(SocketException){Drop("无法建立房间，请检查本机地址或端口占用");}
        }
        public void Join(string ip,int code){
            Close();Host=false;Address=ip;Code=code;Problem=null;
            if(!IPAddress.TryParse(ip,out var address)||!LocalAddress(address)||code<100000||code>999999){
                Drop("请输入主机的局域网地址和六位房间码");return;
            }
            try{
                peer=new TcpClient(AddressFamily.InterNetwork);
                connecting=peer.ConnectAsync(address,Port);
                lastActivity=Time.realtimeSinceStartup;State=Mode.Dialing;
            }catch(SocketException){Drop("无法连接房间");}
        }
        void Accept(){
            socket=peer.Client;socket.NoDelay=true;socket.Blocking=false;
            lastActivity=Time.realtimeSinceStartup;State=Mode.Negotiating;
            if(!Host){Begin(Packet.Hello);writer.Write(Version);writer.Write(Code);Send();}
        }
        void Begin(Packet type){writeStream.Position=0;writer.Write((byte)type);}
        void Send(){
            int n=(int)writeStream.Position;
            if(sent>0){Buffer.BlockCopy(outgoing,sent,outgoing,0,waiting-sent);waiting-=sent;sent=0;}
            if(waiting+n+2>outgoing.Length)throw new IOException();
            outgoing[waiting++]=(byte)n;outgoing[waiting++]=(byte)(n>>8);
            Buffer.BlockCopy(writeStream.GetBuffer(),0,outgoing,waiting,n);waiting+=n;
            Flush();
        }
        void Flush(){
            while(waiting>sent&&socket.Poll(0,SelectMode.SelectWrite)){
                int count=socket.Send(outgoing,sent,waiting-sent,SocketFlags.None,out SocketError error);
                if(error==SocketError.WouldBlock)return;
                if(error!=SocketError.Success||count<=0)throw new IOException();
                sent+=count;
            }
            if(sent==waiting)sent=waiting=0;
        }
        void Put(FieldOrder o){
            writer.Write((byte)o.action);writer.Write((byte)o.kind);writer.Write(o.target);
            writer.Write(o.point.x);writer.Write(o.point.y);writer.Write((byte)o.formation);writer.Write(o.append);writer.Write(o.direction);
            writer.Write((byte)(o.squad?.Length??0));
            if(o.squad!=null)foreach(var id in o.squad)writer.Write(id);
        }
        FieldOrder Get(){
            var o=new FieldOrder{action=(Directive)reader.ReadByte(),kind=(Kind)reader.ReadByte(),target=reader.ReadInt32(),
                point=new Vector2(reader.ReadSingle(),reader.ReadSingle()),formation=(Formation)reader.ReadByte(),append=reader.ReadBoolean(),direction=reader.ReadUInt16()};
            int count=reader.ReadByte();if(count>Skirmish.UnitLimit)throw new InvalidDataException();
            if(count>0){o.squad=new int[count];for(int i=0;i<count;i++)o.squad[i]=reader.ReadInt32();}
            if(!o.Valid())throw new InvalidDataException();return o;
        }
        public bool Queue(FieldOrder o){
            if(!Playing||!o.Valid())return false;
            if(Host){
                if(home.Count>=MaxCommands)return false;
                home.Add(o);
            }else{
                try{Begin(Packet.Input);Put(o);Send();}
                catch(Exception e)when(TransportError(e)){Drop("指令发送中断");return false;}
            }
            return true;
        }
        public void Start(){
            if(State==Mode.Ready){State=Mode.Live;lastActivity=Time.realtimeSinceStartup;}
        }
        public void Tick(Skirmish game){
            if(!Host||!Playing||game.phase!=Phase.Running)return;
            try{
                Begin(Packet.Step);writer.Write(game.ticks);
                Apply(game,home,0);Apply(game,away,1);
                game.Tick(Skirmish.Step);
                if(game.ticks%60==0)writer.Write(Signature(game));
                Send();
            }catch(Exception e)when(TransportError(e)){Drop("连接中断，已停止对战");}
        }
        void Apply(Skirmish game,List<FieldOrder> list,int side){
            writer.Write((byte)list.Count);
            foreach(var order in list){Put(order);game.Execute(order,side);}
            list.Clear();
        }
        public static int Signature(Skirmish game){
            unchecked{
                static int Cell(Vector2? p)=>p.HasValue?
                    Mathf.RoundToInt(p.Value.x*50)+Mathf.RoundToInt(p.Value.y*50)*5003:int.MinValue;
                int n=game.ticks+31*game.funds[0]+103*game.funds[1];
                for(int side=0;side<2;side++){
                    n=n*97+Cell(game.flags[side]);n=n*97+Cell(game.infantryFlag[side]);n=n*97+Cell(game.armourFlag[side]);
                    if(game.plan.Sea)n=n*83+Cell(game.navalFlag[side])+game.offshoreIncome[side]*13;
                    var line=game.production[side];
                    for(int j=0;j<line.Count;j++){
                        var job=line[j];n=n*61+(int)job.kind+job.preference*17+(job.site?.id??0)*19+Mathf.RoundToInt(job.progress*1000);
                    }
                    for(int i=0;i<game.layout.ore.Length;i++)
                        if(game.expeditions[side,i]!=null)n=n*109+i+side*23;
                    n=n*73+Mathf.RoundToInt(game.score[side]*30);
                }
                foreach(var u in game.units){
                    n=(n*397)^u.id^(u.hp<<13)^(int)u.kind^(u.side<<12);
                    n=n*167+Cell(u.pos);
                    n=n*53+u.deposit+u.ore*17+(u.escort?.deposit??-1)*41;
                    n=n*113+(u.holding?1:0)+(u.advance?2:0)+(u.directed?4:0)+(u.target?.id??0)*8;
                    if(game.plan.Sea){
                        n=n*47+(u.aboard?.id??0)*53+(u.rendezvous?.id??0)*59+u.concession;
                        if(u.HarbourOrder.Valid)n=n*43+Cell(u.HarbourOrder.sea);
                        if(u.passage!=null)n=n*23+Cell(u.passage.beach.sea)*41+Cell(u.passage.inland)+
                            u.passage.expires+u.passage.touching*3+(u.passage.pickup?7:3);
                        for(int j=0;j<u.Passengers;j++)n=n*313+u.Passenger(j).id;
                    }
                    if(u.localFlag.HasValue)n=n*43+Cell(u.localFlag);
                    if(game.layout.FreeStart&&u.trainedBy!=null)n=n*43+u.trainedBy.id;
                    if(u.directed)n=n*43+Cell(u.goal);
                    if(u.patrol!=null){
                        n=n*31+u.leg;
                        foreach(var p in u.patrol)n=n*409+Cell(p);
                    }
                    foreach(var mark in u.waypoints)n=n*139+Cell(mark.point)+(mark.fight?17:0)+(mark.enemy?.id??0)*19;
                }
                foreach(var post in game.outposts)n=n*59+Cell(post.pad)+post.side*397;
                foreach(var p in game.points)n=n*47+Mathf.RoundToInt(p.control*100)+p.owner*701;
                return n;
            }
        }
        void Receive(Skirmish game){
            switch((Packet)reader.ReadByte()){
                case Packet.Hello when Host&&State==Mode.Negotiating:
                    if(reader.ReadInt32()!=Version||reader.ReadInt32()!=Code){Drop("房间码或游戏版本不符，请重新建房");return;}
                    Begin(Packet.Setup);writer.Write(Version);writer.Write((byte)Plan.mode);writer.Write((byte)Plan.sector);writer.Write((byte)Plan.extraGroups);
                    writer.Write(Plan.landingA);writer.Write(Plan.landingB);writer.Write((byte)Plan.opening);Send();
                    break;
                case Packet.Setup when !Host&&State==Mode.Negotiating:
                    if(reader.ReadInt32()!=Version)throw new InvalidDataException();
                    var setup=new BattlePlan((Operation)reader.ReadByte(),(Sector)reader.ReadByte(),Challenge.Regular,true,reader.ReadByte());
                    setup.landingA=reader.ReadInt32();setup.landingB=reader.ReadInt32();setup.opening=(Opening)reader.ReadByte();
                    if(!setup.DuelRule||setup.sector>Sector.Tide||!setup.ValidStart)throw new InvalidDataException();
                    Plan=setup;
                    Begin(Packet.Ready);Send();State=Mode.Ready;break;
                case Packet.Ready when State==Mode.Negotiating&&Host:
                    State=Mode.Ready;break;
                case Packet.Heartbeat when Playing&&Host:break;
                case Packet.Input when Playing&&Host:
                    if(away.Count>=MaxCommands)throw new InvalidDataException();
                    away.Add(Get());break;
                case Packet.Step when Playing&&!Host:
                    if(reader.ReadInt32()!=game.ticks){Drop("双方进度不同，已停止对战");return;}
                    for(int side=0;side<2;side++){
                        int count=reader.ReadByte();if(count>MaxCommands)throw new InvalidDataException();
                        for(int i=0;i<count;i++)game.Execute(Get(),side);
                    }
                    game.Tick(Skirmish.Step);
                    if(game.ticks%60==0){
                        if(reader.ReadInt32()!=Signature(game))Drop("双方战场数据不一致，已停止对战");
                        else if(game.phase==Phase.Running){Begin(Packet.Heartbeat);Send();}
                    }
                    break;
                default:throw new InvalidDataException();
            }
        }
        static bool TransportError(Exception e)=>e is IOException||e is SocketException||e is InvalidDataException
            ||e is ObjectDisposedException||e is NotSupportedException;
        public void Pump(Skirmish game){
            if(!Busy||State==Mode.Ready)return;
            try{
                if(State==Mode.Listening){
                    if(!listener.Pending())return;
                    peer=listener.AcceptTcpClient();listener.Stop();listener=null;Accept();
                }
                if(State==Mode.Dialing){
                    if(connecting.IsFaulted||connecting.IsCanceled){_=connecting.Exception;Drop("主机没有响应，请核对地址");return;}
                    if(connecting.IsCompleted)Accept();
                    else if(Time.realtimeSinceStartup-lastActivity>9)Drop("连接超时，请检查两台电脑的网络");
                    else return;
                }
                if(socket==null)return;
                Flush();
                if(socket.Poll(0,SelectMode.SelectRead)){
                    int n=socket.Receive(incoming,filled,incoming.Length-filled,SocketFlags.None,out SocketError err);
                    if(err==SocketError.WouldBlock)return;
                    if(n==0||err!=SocketError.Success){Drop("对方已断开连接");return;}
                    filled+=n;lastActivity=Time.realtimeSinceStartup;
                }
                int start=0,limit=0;
                while(filled-start>=2&&limit++<64){
                    int n=incoming[start]|incoming[start+1]<<8;
                    if(n<1||n>MaxFrame)throw new InvalidDataException();
                    if(filled-start<n+2)break;
                    readStream.Position=start+2;Receive(game);
                    if(!Busy)return;
                    start+=n+2;if(readStream.Position!=start)throw new InvalidDataException();
                    if(State==Mode.Ready||game?.phase==Phase.Victory||game?.phase==Phase.Defeat)break;
                }
                if(start>0){filled-=start;Buffer.BlockCopy(incoming,start,incoming,0,filled);}
                if(Time.realtimeSinceStartup-lastActivity>12)Drop("连接超时，已退出房间");
            }catch(Exception e)when(TransportError(e)){Drop("连接中断，请确认双方版本和房间码");}
        }
        public void Close(){
            listener?.Stop();listener=null;peer?.Close();peer=null;socket=null;connecting=null;
            sent=waiting=filled=0;home.Clear();away.Clear();State=Mode.Idle;
        }
        void Drop(string message){Close();Problem=message;State=Mode.Dropped;}
        public void Dispose(){Close();reader.Dispose();writer.Dispose();}
    }
}
