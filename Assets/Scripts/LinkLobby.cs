using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using static Strait.Palette;
using Label=TMPro.TextMeshProUGUI;

namespace Strait
{
    public sealed partial class CommandPanel
    {
        DuelLink.Mode linkState;
        bool join;
        Sector linkSector=Sector.Tide;
        Operation linkRule=Operation.Assault;
        RectTransform form,guestBox,hostBox,standingBy;
        Label networkNote,networkStatus,accessCode,accessIp,scenario,linkSubtitle,hostNote;
        RadarChart hostChart;
        RectTransform linkOil;
        Button hostTab,guestTab,submitLink;
        readonly Button[] mapChoices=new Button[6],matchChoices=new Button[4];
        TMP_InputField destination,digits,localIp;
        bool IsEditing=>destination.isFocused||digits.isFocused||localIp.isFocused;
        TMP_InputField InputBox(RectTransform p,string hint,float x,float y,float width,int length,bool address){
            var frame=Box(p,hint,x,y,width,61);
            var bg=Film(frame,Ink,true,5);bg.edge=Edge;
            var window=Box(frame,"Viewport",15,0,width-30,61);
            window.gameObject.AddComponent<RectMask2D>();
            var placeholder=Text(window,hint,0,0,width-30,61,19,Cool);
            var value=Text(window,"",0,0,width-30,61,23,Paper);
            var input=frame.gameObject.AddComponent<TMP_InputField>();
            input.textViewport=window;input.textComponent=value;input.targetGraphic=bg;
            input.contentType=TMP_InputField.ContentType.Custom;input.characterLimit=length;
            input.lineType=TMP_InputField.LineType.SingleLine;input.placeholder=placeholder;
            input.keyboardType=address?TouchScreenKeyboardType.NumbersAndPunctuation:TouchScreenKeyboardType.NumberPad;
            input.onValidateInput=(_,_,c)=>c>='0'&&c<='9'||address&&c=='.'?c:'\0';
            input.caretColor=Aqua;input.customCaretColor=true;input.caretWidth=2;
            input.selectionColor=Team.Opacity(.7f);
            input.navigation=new Navigation{mode=Navigation.Mode.None};
            return input;
        }
        void BuildLink(){
            connection=Layer(scenery,"Peer duel");
            var frame=BriefFrame(connection,"双人对战","COLD STRAIT   /   LAN");
            linkSubtitle=Text(frame,"",296,89,565,43,17,Gold);
            form=Box(frame,"Room",0,168,1204,614);
            hostTab=Key(form,"创建房间",0,0,262,51,()=>{join=false;RefreshLink();});
            guestTab=Key(form,"加入房间",273,0,262,51,()=>{join=true;RefreshLink();});
            guestBox=Box(form,"Guest",0,91,1204,410);
            Text(guestBox,"房主地址",0,0,290,34,17,Silver);
            destination=InputBox(guestBox,"输入房主提供的内网 IPv4 地址",0,47,535,15,true);
            Text(guestBox,"六位房间码",0,153,290,33,17,Silver);
            digits=InputBox(guestBox,"输入数字",0,200,535,6,false);
            var joinInfo=Box(guestBox,"Join instructions",593,-48,611,424);
            Film(joinInfo,Glass);Glyph(joinInfo,Sign.Rival,44,42,73,Aqua);
            Text(joinInfo,"与另一名指挥官交锋",47,138,511,47,28,Chalk,TextAlignmentOptions.MidlineLeft,true);
            Wrap(Text(joinInfo,"双方连接同一个可信局域网，并运行相同版本。请房主创建房间，把屏幕上的地址和房间码告诉你。\n\n房主选择规则、战场和兵力，连接成功后自动开战。对局期间打开菜单，战场仍会继续。",47,202,503,210,19,Silver,TextAlignmentOptions.TopLeft));
            hostBox=Box(form,"Host",0,90,1204,394);
            hostSize=SizeSelector(hostBox,593,447,true,out hostCount);
            Text(hostBox,"规则",0,0,520,33,17,Silver);
            Text(hostBox,"战场",0,111,520,33,17,Silver);
            for(int i=0;i<matchChoices.Length;i++){
                int n=i;
                matchChoices[i]=Key(hostBox,new BattlePlan(BattlePlan.Rule(i,true),Sector.Tide,default).Title,i*145,41,136,48,()=>{
                    linkRule=BattlePlan.Rule(n,true);RefreshLink();
                });
            }
            for(int i=0;i<mapChoices.Length;i++){
                int n=i;
                mapChoices[i]=Key(hostBox,FieldLayout.For((Sector)i).title,i*96,152,91,48,()=>{
                    linkSector=(Sector)n;
                    if(linkSector!=Sector.Tide&&linkRule==Operation.OilRush)linkRule=Operation.Assault;
                    if(linkSector<Sector.Delta)hostStrength=Mathf.Min(hostStrength,2);
                    RefreshLink();
                });
            }
            Text(hostBox,"本机内网地址",0,239,520,33,17,Silver);
            localIp=InputBox(hostBox,"留空时自动选择本机地址",0,283,535,15,true);
            hostNote=Text(hostBox,"",0,355,555,29,15,Cool);
            var previewLink=Box(hostBox,"Selected sector",593,-90,611,519);
            Film(previewLink,Glass);
            scenario=Text(previewLink,"",26,14,550,46,23,Paper,TextAlignmentOptions.MidlineLeft,true);
            hostChart=Chart(previewLink,27,79,557,383,true,true);
            linkOil=Legend(previewLink,32,470);
            submitLink=ActionKey(form,Sign.Play,"创建房间",0,509,535,60,Connect,true,21);
            networkNote=Text(form,"",0,574,1150,32,16,Gold);
            standingBy=Box(frame,"In lobby",0,180,1204,539);
            Film(standingBy,Glass);
            Glyph(standingBy,Sign.Scan,120,93,96,Aqua);
            networkStatus=Text(standingBy,"",120,196,929,68,36,Paper,TextAlignmentOptions.MidlineLeft,true);
            accessIp=Text(standingBy,"",123,287,574,60,26,Silver);
            accessCode=Text(standingBy,"",646,282,443,61,34,Gold,Right,true);
            Tracking(accessCode,4);
            Text(standingBy,"双方连接成功后自动部署。只和同一局域网中的可信对手共享房间码。",123,360,997,42,18,Silver);
            ActionKey(standingBy,Sign.Back,"取消并返回",120,433,256,57,()=>{game.Link.Close();RefreshLink();});
        }
        void Connect(){
            var link=game.Link;
            if(link.Busy)return;
            EventSystem.current?.SetSelectedGameObject(null);
            if(join){
                int.TryParse(digits.text,out int code);
                link.Join(destination.text,code);
            }else{
                var setup=ApplyDrop(new BattlePlan(linkRule,linkSector,Challenge.Regular,true,hostStrength));
                if(setup.FreeStart){PlotLanding(setup);return;}
                Host(setup);
            }
            RefreshLink();
        }
        void Host(BattlePlan setup){
            var ip=string.IsNullOrWhiteSpace(localIp.text)?DuelLink.Interface():localIp.text;
            localIp.SetTextWithoutNotify(ip);
            game.Link.Listen(setup,ip);
        }
        void RefreshLink(){
            var link=game.Link;linkState=link.State;
            Visible(form,!link.Busy);Visible(standingBy,link.Busy);
            linkSubtitle.text="局域网直连     /     1 v 1";
            if(link.Busy){
                networkStatus.text=link.Host?"等待对手加入":"正在连接房主";
                accessIp.text="房主地址     "+link.Address;
                accessCode.text="房间码   "+link.Code.ToString("000000");
                if(link.Host&&link.Address.StartsWith("127."))networkStatus.text="本机测试房间，仅限同机连接";
                return;
            }
            Visible(guestBox,join);Visible(hostBox,!join);
            ActiveKey(hostTab,!join);ActiveKey(guestTab,join);
            Caption(submitLink).text=join?"连接房间":linkSector>=Sector.Reach?"选址并创建房间":"创建房间";
            networkNote.text=link.State==DuelLink.Mode.Dropped?link.Problem:"仅在本地网络内连接    /    TCP "+DuelLink.Port;
            hostNote.text="多网卡时可以手动填写地址。仅与可信对手对战。";
            if(!join){
                for(int i=0;i<mapChoices.Length;i++)ActiveKey(mapChoices[i],i==(int)linkSector);
                int rules=BattlePlan.RuleCount(linkSector,true);
            for(int i=0;i<matchChoices.Length;i++){
                Visible(matchChoices[i],i<rules);
                var slot=(RectTransform)matchChoices[i].transform;
                slot.anchoredPosition=new Vector2(i*(rules==4?145:182),-41);
                slot.sizeDelta=new Vector2(rules==4?136:171,48);
                ActiveKey(matchChoices[i],BattlePlan.Rule(i,true)==linkRule);
            }
                var plan=ApplyDrop(new BattlePlan(linkRule,linkSector,Challenge.Regular,true,hostStrength));
                Visible(hostSize,plan.Sized);hostCount.text=InitialCount(plan);Visible(linkOil,plan.Sea);
                hostChart.Bind(plan,charts);
                scenario.text=FieldLayout.For(linkSector).title+"    /    "+plan.Task;
            }
        }
    }
}
