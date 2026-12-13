using System.Linq;
using UnityEngine;
using static UnityEngine.Mathf;
using static Dustfall.Geometry;

namespace Dustfall
{
    public partial class Game
    {
        void Guide()
        {
            Box(0,0,W,H,Black(.88f));
            Header("CONTROLS");
            float x=W*.5f-570,y=H*.5f-259;
            Stripes(x+4,y);Tech("MISSION BRIEF",x+45,y,Orange);
            Text("Hold Red Basin",x,y+67,52,White,true);
            Text("Stop the convoy before it crosses the blue line. Keep your hull and the outpost intact for all four waves.",x,y+129,21,White);
            Box(x,y+179,1140,1,A(White,.25f));
            string[] keys={"W A S D","SHIFT","MOUSE 1","SPACE","E / MOUSE 2","C / TAB","ESC","M"};
            string[] desc={"Fly across the valley","Boost while moving","Aim and hold for pulses","Fire at the leading NPC","Use your craft ability","Switch camera view","Pause the mission","Toggle audio"};
            for(int k=0;k<8;k++){
                float a=x+(k/4)*600,b=y+235+(k%4)*59;
                Box(a,b-19,149,38,A(White,.08f));Border(a,b-19,149,38,A(White,.21f));
                Tech(keys[k],a+74,b,White,1,16);Text(desc[k],a+175,b,20,White);
            }
            Box(x,y+467,1140,1,A(White,.25f));
            Text("Leave red circles before they close. Chain eliminations within 4.2 seconds for up to 5× bonus points.",x,y+502,20,Gray);
            Text("Press Q to clear drone swarms with Sky Pulse. Clear wave four to unlock overtime.",x,y+534,20,Gray);
            if(ActionButton(x,y+567,285,"GOT IT"))Back();
        }
        void Board()
        {
            Box(0,0,W,H,Black(.905f));Header("LOCAL SCORES");
            float x=W*.5f-565,y=H*.5f-264;
            Text("Leaderboard",x,y+15,51,White,true);
            Text("Best run per callsign in the selected category",x,y+71,19,Gray);
            for(int k=0;k<3;k++){
                float a=x+634+k*169;
                bool hot=Hover(a,y,158,52);
                Box(a,y,158,52,k==rankBy?Orange:A(White,hot?.2f:.073f));
                Text(order[k],a+79,y+26,18,k==rankBy?Ink:White,true,1);
                if(Click(a,y,158,52)){rankBy=k;boardPage=0;RefreshBoard();}
            }
            int[] dx={20,107,371,593,782,970,1109};
            string[] columns={"RANK","CALLSIGN","CRAFT","SCORE","DAMAGE","ELIMINATIONS","WAVE"};
            for(int k=0;k<columns.Length;k++)Tech(columns[k],x+dx[k],y+146,rankBy+3==k?Orange:Gray,k>=3?2:0);
            Box(x,y+171,1130,1,A(White,.36f));
            if(leaders.Length==0){
                Icon("cup",W/2,y+306,55,Orange,1.4f);
                Text("No runs recorded",W/2,y+385,29,White,true,1);
                Text("Finish a mission to post the first score on this Mac.",W/2,y+430,19,Gray,false,1);
            }
            for(int k=0;k<7;k++){
                int index=boardPage*7+k;if(index>=leaders.Length)break;
                var r=leaders[index];float b=y+201+58*k;
                bool own=string.Equals(r.name,book.pilot,System.StringComparison.OrdinalIgnoreCase);
                if(own){Box(x,b-28,1130,57,A(Orange,.12f));Box(x,b-28,3,57,Orange);}
                Box(x,b+29,1130,1,A(White,.135f));
                Tech((index+1).ToString("00"),x+dx[0],b,index==0?Orange:White,0,18);
                Text(r.name,x+dx[1],b,20,White,true);
                Text(Fleet.Names[r.frame],x+dx[2],b,17,Gray);
                for(int j=0;j<3;j++)Tech(r.Value(j).ToString("N0"),x+dx[j+3],b,j==rankBy?Orange:White,2,19);
                Tech(r.overtime>0?"OT "+r.overtime:r.win?"WIN":r.wave+" / 4",x+dx[6],b,r.win?Blue:White,2,16);
            }
            float bottom=y+626;
            Tech(book.results.Count+" RUNS SAVED ON THIS MAC",x,bottom,Gray);
            if(leaders.Length>7){
                if(boardPage>0&&Tool("left",x+940,bottom))boardPage--;
                Tech((boardPage+1)+"  /  "+CeilToInt(leaders.Length/7f),x+1023,bottom,White,1,17);
                if((boardPage+1)*7<leaders.Length&&Tool("right",x+1107,bottom))boardPage++;
            }
        }
        void Pause()
        {
            Panel(510,578,out float x,out float y);
            x+=44;y+=53;Tech(run.overtime>0?"OVERTIME  /  "+run.overtime:"WAVE 0"+run.wave+" / 04",x,y,Orange);
            Text("Paused",x,y+58,48,White,true);
            if(ActionButton(x,y+122,422,"RESUME")){Confirm();return;}
            if(ActionButton(x,y+198,422,"CONTROLS",false,"controls")){previous=page;Show(ScreenId.Guide);return;}
            if(ActionButton(x,y+274,422,book.overhead?"USE CHASE VIEW":"USE OVERHEAD VIEW",false,"view")){ChangeView();Save();}
            if(ActionButton(x,y+350,422,book.reducedMotion?"CAMERA SHAKE   /   OFF":"CAMERA SHAKE   /   ON",false,"")){book.reducedMotion=!book.reducedMotion;Save();}
            if(ActionButton(x,y+426,422,"ABANDON RUN",false,"cross")){Save();Home();}
        }
        void Debrief()
        {
            Panel(734,606,out float x,out float y);
            x+=47;y+=52;
            Tech("MISSION REPORT    /    "+run.name.ToUpperInvariant(),x,y,Orange);
            Text(run.overtime>0?"Overtime complete":run.win?"Outpost secured":hull<=0?"Craft lost":"Outpost lost",x,y+66,50,White,true);
            bool extend=run.win&&run.overtime==0;
            string stage=run.overtime>0?"Overtime "+run.overtime:"Wave "+run.wave+" of 4";
            Text(stage+"     /     "+Fleet.Names[Id]+"     /     Best streak "+peak+"×",x,y+123,20,Gray);
            Box(x,y+167,640,1,A(White,.28f));
            for(int k=0;k<3;k++){
                Tech(order[k].ToUpperInvariant(),x+k*221,y+212,Gray);
                Text(run.Value(k).ToString("N0"),x+k*221,y+261,39,k==0?Orange:White,true);
            }
            Box(x,y+316,640,1,A(White,.28f));
            Text(saveError?"Scores available for this session":extend?"Survival bonus   +"+(baseHp*20+hull*5).ToString("N0")+"     /     Keep scoring until the outpost falls.":"Score recorded on this Mac",x,y+360,19,White);
            if(ActionButton(x,y+405,303,extend?"OVERTIME":"FLY AGAIN")){Confirm();return;}
            if(ActionButton(x+319,y+405,321,"LEADERBOARD",false,"cup")){previous=page;Show(ScreenId.Board);return;}
            bool hot=Hover(x+215,y+480,210,50);
            Text("MAIN MENU",x+320,y+508,17,hot?Orange:White,true,1);
            if(Click(x+215,y+480,210,50))Home();
        }
        void Meter(string name,float x,float y,float w,int value,int total,Color c)
        {
            Tech(name,x,y,White,0,15);Tech(value.ToString(),x+w,y,c,2,16);
            Box(x,y+17,w,6,A(White,.24f));
            Box(x,y+17,w*value/total,6,c);
        }
        void Hud()
        {
            float cx=W*.5f;
            Pic(vignette,0,0,W,H,hurt>0?A(Red,hurt):Black(.24f));
            if(detailHud){
            if(book.overhead){
                Vector3 line=Project(V(0,.82f,-3));
                Box(cx-230,line.y/S,460,2,Blue);
            }
            foreach(var e in enemies){
                var p=Project(e.Center);float x=p.x/S,y=p.y/S;
                if(p.z<0||x<34||x>W-34||y>H-55||y<65){
                    if(p.z<0)x=W-x;
                    float u=Clamp(x,31,W-31),v=Clamp(p.z<0?H:y,86,H-115);
                    if(p.z<0||y>H-55){Line(u-8,v-8,u,v,3,Red);Line(u,v,u+8,v-8,3,Red);}
                    else Icon(x<W*.5f?"left":"right",u,v,22,Red,3);
                    continue;
                }
                float d=book.overhead?23:Clamp(2.8f*H/Max(1,p.z),21,116);
                float t=y-d;
                Color c=e==aim?Orange:e.type>=5?Paint(0xffb74b):Red;
                if(e==aim||e.type==4){
                    string unit=Vehicles.Classes[e.type].ToUpperInvariant();
                    Box(x-63,t-42,126,25,Black(.8f));Tech(unit,x,t-29,White,1,14);
                    for(int k=-1;k<=1;k+=2)for(int a=-1;a<=1;a+=2){
                        Line(x+d*k,y+d*a,x+(d-9)*k,y+d*a,2,c);Line(x+d*k,y+d*a,x+d*k,y+(d-9)*a,2,c);
                    }
                }
                Box(x-24,t-11,48,6,Black(.85f));Box(x-23,t-10,46f*e.hp/MaxHp[e.type],4,c);
            }
                Meter("OUTPOST",39,39,223,baseHp,100,baseHp<=30?Red:Blue);
                Meter("HULL",39,H-66,223,hull,Fleet.Health(Id),hull<=30?Red:White);
                Tech("Q  SKY PULSE    "+(pulseTimer>0?CeilToInt(pulseTimer)+"s":"READY"),39,H-105,Blue,0,16);
                Tech("E   "+Fleet.Power[Id%4].ToUpperInvariant()+"   "+(cooldown>0?CeilToInt(cooldown)+"s":"READY"),W-39,H-62,White,2,15);
            }
            bool risk=hazards.Any(Inside);
            string cue=risk?"Move clear":warning>0?"Outpost hit":intro>0?WaveName[run.wave-1]:
                elapsed<8?"WASD   Move      Space   Auto      Q   Sky pulse      E   Ability      C   View      H   Instruments":
                enemies.Any(e=>e.type>=5)&&pulseTimer<=0?"Q    Sky pulse":hull<=30?"Low hull":baseHp<=30?"Outpost critical":"";
            if(cue!=""){
                Pic(up,0,H-116,W,116,Black(.71f));
                Text(cue,cx,H-42,19,risk||warning>0?Red:White,true,1);
            }
            float px=pointer.x/S,py=pointer.y/S;
            var fg=impact>0?Orange:White;
            for(int k=-1;k<=1;k+=2){
                Line(px+7*k,py,px+16*k,py,4,Black(.63f));Line(px,py+7*k,px,py+16*k,4,Black(.63f));
                Line(px+7*k,py,px+16*k,py,2,fg);Line(px,py+7*k,px,py+16*k,2,fg);
            }
            Box(px-1.5f,py-1.5f,3,3,fg);
        }
    }
}
