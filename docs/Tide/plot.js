// Offline copy of the deployment menu. All courses, bearings and alternate
// docks are exported from Unity. No requests or player preferences are used.
(function (root) {
    "use strict";
    const field=root.TideAtlas;
    const {sites,ports,reserve,hints}=field;
    const at=new Map(sites.map(([x,z],i)=>[x+","+z,i]));
    const distance2=(a,b)=>(a[0]-b[0])**2+(a[1]-b[1])**2;
    const valid=(a,b)=>sites[a]&&sites[b]&&distance2(sites[a],sites[b])>=76**2;
    const coordinates=i=>sites[i].slice(0,2).join(",");
    const hint=hints.map(p=>at.get(p.join(",")));
    function nearest(p,other=-1) {
        let best=-1,score=Infinity;
        for(let i=0;i<sites.length;i++){
            const d=distance2(p,sites[i]);
            if(d<score&&(other<0||valid(i,other))){best=i;score=d;}
        }
        return best;
    }
    const presets=[
        ["西岬出航","T51/-117,72/87,-88/5241",0,"按 9 选舰队，右击 01 号油田。再单选登陆艇，让它去北岭建港。"],
        ["抢北河口","T51/-117,72/20,89/5241",1,"双方抵达 02 号油田的航程只差 5 米。先造鱼雷艇，争夺河口。"],
        ["内海夺塔","T51/34,-41/121,47/2262",9,"把巡逻艇派到 10 号油田，步兵坐船抢 B 塔。坦克守住南面的桥。"],
        ["近岸夹击","T51/-117,72/-31,85/1241",0,"对方指挥部靠近海岸。用巡逻艇开采 01 号油田，补电站与雷达造炮舰，陆军经北桥包抄。"],
        ["同岸突击","T51/-117,72/-113,-4/1243",0,"两座基地同在西岬，直线相距约 76 米。用侦察车骚扰矿区，登陆艇侧击。"],
        ["远岸拓荒","T51/-46,-94/20,89/3211",6,"从指挥部和矿车起步。先建熔炼厂和电站，再向南岸建船坞，开采 07 号油田。"]
    ];
    const zones=["河口","西岬","北岭","西洲","东港","南湾"];
    const voyages=[
        "攻下西侧的海湾，沿外海接近西洲。","两座北岸基地都能从外海驶入河口。","东北浅滩阻断东侧航线，舰艇需从内海靠近。",
        "东河穿过两座桥，适合掩护岸上推进。","东南港湾有狭长支流，先侦察再驶入。","南部浅滩外侧，适合从外海切断补给。",
        "西洲南岸的油田，登陆艇可绕过浅滩。","在西河浅滩内侧。舰艇从内海进入，留意西岸火力。","内海西北角，适合把炮舰派入河道，支援 A 塔。",
        "内海南口，靠近南湾的河道入口。"
    ];
    function read(text) {
        const m=/^T51\/([+-]?\d+),([+-]?\d+)\/([+-]?\d+),([+-]?\d+)\/([1-5])([1-3])([1-8])([1-4])([1-4]?)$/.exec(text.trim());
        if(!m||text.length>48)return null;
        const a=at.get(+m[1]+","+ +m[2]),b=at.get(+m[3]+","+ +m[4]);
        if(!valid(a,b))return null;
        const [rule,level,wings,force,rival]=m.slice(5).map(Number);
        if((rule===3||rule===4)&&wings!==1||rule===3&&(force!==1||rival))return null;
        return {a,b,rule,level,wings,force,rival};
    }
    function code(s){
        return ["T51",coordinates(s.a),coordinates(s.b),""+s.rule+s.level+s.wings+s.force+(s.rival||"")].join("/");
    }
    function locate(s,side,p){
        const key=side?"b":"a",other=side?"a":"b";
        s[key]=nearest(p);
        if(!valid(s.a,s.b))s[other]=nearest(sites[s[other]],s[key]);
        return s;
    }
    function harbours({a,b}){
        const x=sites[a][3],y=reserve[x+"-"+b]??sites[b][3];
        return [ports[x],ports[y]];
    }
    function threat(s,side){
        const [hx,hz]=sites[side?s.b:s.a],docks=harbours(s),area=[];
        const r2=field.yardRadius**2,reach2=(field.monitor+field.hqRadius)**2;
        let best=Infinity,priority=Infinity,near=null;
        for(const [start,z,width] of field.lanes){
            const dz=z-hz;
            if(dz*dz>best&&dz*dz>reach2)continue;
            let begin=null;
            for(let x=start;x<start+width;x++){
                const dx=x-hx,d=dx*dx+dz*dz;
                const open=s.rule===3||docks.every(([u,v])=>(x-u)**2+(z-v)**2>r2);
                if(open&&d<=best){
                    // Tideway.Nearest walks expanding squares, horizontal
                    // edges first, alternating negative and positive sides.
                    const ring=Math.max(Math.abs(dx),Math.abs(dz));
                    const rank=ring*4096+(Math.abs(dz)===ring?2*dx+(dz>0):2048+2*dz+(dx>0));
                    if(d<best||rank<priority){best=d;near=[x,z];priority=rank;}
                }
                if(open&&d<=reach2)begin??=x;
                else if(begin!==null){area.push([begin,z,x-begin]);begin=null;}
            }
            if(begin!==null)area.push([begin,z,start+width-begin]);
        }
        return {area,near,edge:Math.sqrt(best)-field.hqRadius,canHit:area.length>0};
    }
    function matches(a,b,style){
        if(!valid(a,b))return false;
        const d=distance2(sites[a],sites[b]),same=sites[a][2]===sites[b][2];
        if(style===1)return same&&d<=137**2;
        if(style===2)return !same&&d<=165**2;
        return style!==3||d>=238**2;
    }
    function opponent(s,style,rand=Math.random){
        let n=0,slot=-1;
        sites.forEach((_,i)=>{
            if(i===s.b||!matches(s.a,i,style))return;
            if(rand()*(++n)<1)slot=i;
        });
        if(slot>=0)s.b=slot;
        return n;
    }
    root.TidePlot={read,code,hint,locate,nearest,harbours,threat,opponent,matches,valid,distance2,zones,voyages,presets};
})(globalThis);
