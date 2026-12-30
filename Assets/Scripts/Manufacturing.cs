using System;
using System.Collections.Generic;
using UnityEngine;

namespace Strait
{
    public sealed class WorkOrder
    {
        public Kind kind;
        public int preference;
        public Troop site;
        public float progress;
    }
    public sealed class TrainingLine
    {
        readonly List<WorkOrder> jobs=new(30);
        public int Count=>jobs.Count;
        public WorkOrder this[int index]=>jobs[index];
        public Kind Peek()=>jobs[0].kind;
        public int Active {
            get {
                int n=0;
                foreach(var j in jobs)if(j.site!=null&&j.site.alive)n++;
                return n;
            }
        }
        internal void Add(Kind kind,int preference)=>jobs.Add(new WorkOrder{kind=kind,preference=preference});
        internal void Remove(int index)=>jobs.RemoveAt(index);
        public IEnumerator<Kind> GetEnumerator(){
            foreach(var item in jobs)yield return item.kind;
        }
    }

    public sealed partial class Skirmish
    {
        public int QueueLimit=>layout.Large?30:10;
        public bool Order(Kind k,int side=-1,int preference=0,bool batch=false){
            if(side<0)side=player;
            if(phase!=Phase.Running||k.Info().speed==0)return false;
            if(preference!=0){
                var site=Find(preference);
                if(site==null||!site.alive||site.constructing||site.side!=side||Producer(k)!=site.kind)return false;
            }
            string need=Need(k,side);if(need!=null)return Fail(side,need);
            var line=production[side];
            if(line.Count>=QueueLimit)return Fail(side,"生产队列已满");
            if(troops[side]+line.Count>=ArmyLimit)return Fail(side,"部队已达 "+ArmyLimit+" 人上限");
            int n=Math.Min(batch?5:1,Math.Min(QueueLimit-line.Count,ArmyLimit-troops[side]-line.Count));
            n=Math.Min(n,funds[side]/k.Info().price);
            if(n<1)return Fail(side,"资金不足，等待矿车回厂");
            funds[side]-=k.Info().price*n;
            for(int i=0;i<n;i++)line.Add(k,preference);
            if(side==player)Note(k.Info().name+" × "+n+(preference==0?" 已排产":" 已在选中建筑排产"),1.4f);
            return true;
        }
        public bool Cancel(int side=-1,int index=0){
            if(side<0)side=player;
            var line=production[side];
            if(phase!=Phase.Running||index<0||index>=line.Count)return false;
            int refund=line[index].kind.Info().price;
            line.Remove(index);
            funds[side]+=refund;
            if(side==player)Note("已撤单，返还 "+refund);
            return true;
        }
        Troop OpenLine(int side,WorkOrder job,Kind kind){
            if(job.site!=null&&job.site.alive&&job.site.jobTick!=ticks)return job.site;
            if(job.preference!=0){
                var site=Find(job.preference);
                if(site!=null)return site.jobTick!=ticks?site:null;
                // Production already paid for can continue after losing a forward base.
                job.preference=0;
            }
            Troop choice=null;
            int staffing=int.MaxValue;
            foreach(var u in units){
                if(!u.alive||u.side!=side||u.kind!=kind||u.constructing||u.jobTick==ticks)continue;
                int crews=layout.Large&&kind==Kind.Smelter?
                    u.deposit<0?int.MaxValue:Workers(side,u.deposit,true):0;
                if(choice==null||crews<staffing||crews==staffing&&u.pos.sqrMagnitude<choice.pos.sqrMagnitude){
                    staffing=crews;choice=u;
                }
            }
            return choice;
        }
        void Produce(int side,float dt){
            var line=production[side];
            if(line.Count==0||troops[side]>=ArmyLimit)return;
            float rate=Low(side)?.3f:1;
            for(int i=0;i<line.Count&&troops[side]<ArmyLimit;i++){
                var job=line[i];var k=job.kind;var branch=Producer(k);
                var site=job.site=(k==Kind.Volley||k==Kind.Monitor)&&Count(Kind.Relay,side)==0?null:OpenLine(side,job,branch);
                if(site!=null){
                    site.jobTick=ticks;
                    float gain=layout.Large?rate:rate*(1+.26f*Mathf.Clamp(Count(branch,side)-1,0,3));
                    job.progress+=dt*gain/k.Info().seconds;
                    site.jobProgress=job.progress;
                    if(job.progress>=1){
                        line.Remove(i--);
                        Deploy(k,site);
                        if(side==player){completed++;Note(k.Info().name+(k.Infantry()?"已就绪":"已出厂"));}
                    }
                }
                if(!layout.Large)break;
            }
        }
    }
}
