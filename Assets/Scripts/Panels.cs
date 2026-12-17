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
            FullBox(Black(.88f));
            Header("CONTROLS");
            float gw=Min(1140f,W-2*L);
            float x=(W-gw)*.5f;
            float y=IsPhone?88f:H*.5f-259;
            Stripes(x+4,y);Tech("MISSION BRIEF",x+45,y,Orange);
            Text("Hold Red Basin",x,y+(IsPhone?42:67),IsPhone?34:52,White,true);
            Text("Stop the convoy before it crosses the blue line. Keep your hull and the outpost intact for all four waves.",x,y+(IsPhone?82:129),IsPhone?16:21,White);
            float div1=y+(IsPhone?108:179);
            Box(x,div1,gw,1,A(White,.25f));

            string[] keys;
            string[] desc;
            if(PadUI){
                keys=PadIsRemote?new[]{"TOUCH","—","—","CLICK","—","—","—","PLAY/PAUSE"}:new[]{"L-STICK","R-STICK",PadR2,PadSouth+" (HOLD)",PadL2+" / "+PadL3,PadWest+" / "+PadR1,PadNorth+" / "+PadL1,PadR3+" / "+PadStart};
                desc=new[]{"Fly across the valley","Aim targeting reticle","Manual fire (precision bonus)","Assisted auto-fire","Boost speed while moving","Use craft special ability","Sky Pulse (clear drones)","Switch view / Pause"};
            }else if(TouchUI){
                keys=new[]{"LEFT PAD","FIRE","TAP FIELD","BOOST","ABILITY","PULSE","VIEW","PAUSE"};
                desc=new[]{"Drag thumb to fly","Hold for assisted auto-fire","Tap/drag enemies to aim","Hold for high-speed thrust","Trigger craft special","Sky Pulse (clear drones)","Chase / Overhead camera","Pause mission"};
            }else{
                keys=new[]{"W A S D","SHIFT","MOUSE 1","SPACE","E / MOUSE 2","C / TAB","ESC","M"};
                desc=new[]{"Fly across the valley","Boost while moving","Aim and hold for pulses","Fire at the leading NPC","Use your craft ability","Switch camera view","Pause the mission","Toggle audio"};
            }

            float rowGap=IsPhone?48f:59f;
            float colOff=gw*.52f;
            float pillW=IsPhone?134f:164f;
            for(int k=0;k<8;k++){
                float a=x+(k/4)*colOff,b=div1+(IsPhone?34:56)+(k%4)*rowGap;
                Box(a,b-18,pillW,36,A(White,.08f));Border(a,b-18,pillW,36,A(White,.21f));
                Tech(keys[k],a+pillW*.5f,b,White,1,IsPhone?13:15);
                Text(desc[k],a+pillW+18,b,IsPhone?16:20,White);
            }
            float div2=div1+(IsPhone?230:288);
            Box(x,div2,gw,1,A(White,.25f));
            Text("Leave red circles before they close. Chain eliminations within 4.2 seconds for up to 5× bonus points.",x,div2+(IsPhone?26:35),IsPhone?16:20,Gray);
            string pulseTip=PadUI?(PadIsRemote?"Sky Pulse clears drone swarms (needs a game controller). Clear wave four to unlock overtime.":"Press "+PadNorth+" or "+PadL1+" to clear drone swarms with Sky Pulse. Clear wave four to unlock overtime.")
                :TouchUI?"Tap PULSE to clear drone swarms with Sky Pulse. Clear wave four to unlock overtime."
                :"Press Q to clear drone swarms with Sky Pulse. Clear wave four to unlock overtime.";
            Text(pulseTip,x,div2+(IsPhone?50:67),IsPhone?16:20,Gray);
            if(ActionButton(x,IsPhone?H-72:div2+100,285,PadUI?PadTag(PadSouth)+"GOT IT":"GOT IT",true,"arrow",IsPhone?52:62,PadUI))Back();
        }
        void Board()
        {
            FullBox(Black(.905f));Header("LOCAL SCORES");
            float bw=Min(1130f,W-2*L);
            float x=(W-bw)*.5f,y=IsPhone?88f:H*.5f-264;
            Text("Leaderboard",x,y+12,IsPhone?34:51,White,true);
            Text("Best run per callsign in the selected category",x,y+(IsPhone?50:71),IsPhone?16:19,Gray);
            float tabW=IsPhone?136f:158f,tabGap=10f;
            float tabStart=x+bw-(tabW*3+tabGap*2);
            for(int k=0;k<3;k++){
                float a=tabStart+k*(tabW+tabGap);
                bool hot=Hover(a,y,tabW,IsPhone?44:52);
                Box(a,y,tabW,IsPhone?44:52,k==rankBy?Orange:A(White,hot?.2f:.073f));
                Text(order[k],a+tabW*.5f,y+(IsPhone?22:26),IsPhone?16:18,k==rankBy?Ink:White,true,1);
                if(Click(a,y,tabW,IsPhone?44:52)){rankBy=k;boardPage=0;RefreshBoard();}
            }
            float[] dx={bw*.018f,bw*.095f,bw*.328f,bw*.525f,bw*.692f,bw*.858f,bw*.982f};
            string[] columns={"RANK","CALLSIGN","CRAFT","SCORE","DAMAGE","ELIMS","WAVE"};
            float headY=y+(IsPhone?96:146);
            for(int k=0;k<columns.Length;k++)Tech(columns[k],x+dx[k],headY,rankBy+3==k?Orange:Gray,k>=3?2:0,IsPhone?13:14);
            Box(x,headY+20,bw,1,A(White,.36f));
            if(leaders.Length==0){
                Icon("cup",W/2,headY+110,50,Orange,1.4f);
                Text("No runs recorded",W/2,headY+180,26,White,true,1);
                Text("Finish a mission to post the first score on this "+DeviceLabel+".",W/2,headY+220,18,Gray,false,1);
            }
            float rowH=IsPhone?46f:58f;
            int rowsPerPage=IsPhone?6:7;
            for(int k=0;k<rowsPerPage;k++){
                int index=boardPage*rowsPerPage+k;if(index>=leaders.Length)break;
                var r=leaders[index];float b=headY+48+rowH*k;
                bool own=string.Equals(r.name,book.pilot,System.StringComparison.OrdinalIgnoreCase);
                if(own){Box(x,b-rowH*.48f,bw,rowH-1,A(Orange,.12f));Box(x,b-rowH*.48f,3,rowH-1,Orange);}
                Box(x,b+rowH*.5f,bw,1,A(White,.135f));
                Tech((index+1).ToString("00"),x+dx[0],b,index==0?Orange:White,0,IsPhone?16:18);
                Text(r.name,x+dx[1],b,IsPhone?18:20,White,true);
                Text(Fleet.Names[r.frame],x+dx[2],b,IsPhone?15:17,Gray);
                for(int j=0;j<3;j++)Tech(r.Value(j).ToString("N0"),x+dx[j+3],b,j==rankBy?Orange:White,2,IsPhone?17:19);
                Tech(r.overtime>0?"OT "+r.overtime:r.win?"WIN":r.wave+" / 4",x+dx[6],b,r.win?Blue:White,2,15);
            }
            float bottom=H-(IsPhone?34f:52f);
            string foot=PadUI?(PadIsRemote?"MENU: BACK":PadL1+" / "+PadR1+": CATEGORY   ·   "+PadEast+": BACK"):(book.results.Count+" RUNS SAVED ON THIS "+DeviceLabel.ToUpperInvariant());
            Tech(foot,x,bottom,Gray,0,13);
            if(leaders.Length>rowsPerPage){
                if(boardPage>0&&Tool("left",x+bw-150,bottom))boardPage--;
                Tech((boardPage+1)+"  /  "+CeilToInt(leaders.Length/(float)rowsPerPage),x+bw-75,bottom,White,1,16);
                if((boardPage+1)*rowsPerPage<leaders.Length&&Tool("right",x+bw-14,bottom))boardPage++;
            }
        }
        void Pause()
        {
            float pw=Min(510f,W-48f),ph=Min(560f,H-44f);
            Panel(pw,ph,out float x,out float y);
            float bw=pw-88f,bh=IsPhone?50f:60f,gap=IsPhone?60f:74f;
            x+=44;y+=IsPhone?36:50;
            Tech(run.overtime>0?"OVERTIME  /  "+run.overtime:"WAVE 0"+run.wave+" / 04",x,y,Orange);
            Text("Paused",x,y+(IsPhone?44:58),IsPhone?36:48,White,true);
            float top=y+(IsPhone?88:120);
            if(ActionButton(x,top,bw,PadUI?PadTag(PadSouth)+"RESUME":"RESUME",true,"arrow",bh,PadUI&&pauseFocus==0)){Confirm();return;}
            if(ActionButton(x,top+gap,bw,"CONTROLS",false,"controls",bh,PadUI&&pauseFocus==1)){previous=page;Show(ScreenId.Guide);return;}
            if(ActionButton(x,top+gap*2,bw,book.overhead?"USE CHASE VIEW":"USE OVERHEAD VIEW",false,"view",bh,PadUI&&pauseFocus==2)){ChangeView();Save();}
            if(ActionButton(x,top+gap*3,bw,book.reducedMotion?"CAMERA SHAKE   /   OFF":"CAMERA SHAKE   /   ON",false,"",bh,PadUI&&pauseFocus==3)){book.reducedMotion=!book.reducedMotion;Save();}
            if(ActionButton(x,top+gap*4,bw,"ABANDON RUN",false,"cross",bh,PadUI&&pauseFocus==4)){Save();Home();}
        }
        void Debrief()
        {
            float pw=Min(734f,W-48f),ph=Min(580f,H-44f);
            Panel(pw,ph,out float x,out float y);
            x+=44;y+=IsPhone?34:48;
            float cw=pw-88f;
            Tech("MISSION REPORT    /    "+run.name.ToUpperInvariant(),x,y,Orange);
            Text(run.overtime>0?"Overtime complete":run.win?"Outpost secured":hull<=0?"Craft lost":"Outpost lost",x,y+(IsPhone?48:64),IsPhone?36:50,White,true);
            bool extend=run.win&&run.overtime==0;
            string stage=run.overtime>0?"Overtime "+run.overtime:"Wave "+run.wave+" of 4";
            Text(stage+"     /     "+Fleet.Names[Id]+"     /     Best streak "+peak+"×",x,y+(IsPhone?94:120),IsPhone?16:20,Gray);
            float d1=y+(IsPhone?124:162);
            Box(x,d1,cw,1,A(White,.28f));
            float colW=cw/3f;
            for(int k=0;k<3;k++){
                Tech(order[k].ToUpperInvariant(),x+k*colW,d1+(IsPhone?30:44),Gray);
                Text(run.Value(k).ToString("N0"),x+k*colW,d1+(IsPhone?72:92),IsPhone?30:39,k==0?Orange:White,true);
            }
            float d2=d1+(IsPhone?112:148);
            Box(x,d2,cw,1,A(White,.28f));
            Text(saveError?"Scores available for this session":extend?"Survival bonus   +"+(baseHp*20+hull*5).ToString("N0")+"     /     Keep scoring until the outpost falls.":"Score recorded on this "+DeviceLabel,x,d2+(IsPhone?30:42),IsPhone?16:19,White);
            float by=d2+(IsPhone?60:84);
            float half=(cw-16f)*.5f;
            if(ActionButton(x,by,half,PadUI?(extend?PadTag(PadSouth)+"OVERTIME":PadTag(PadSouth)+"FLY AGAIN"):(extend?"OVERTIME":"FLY AGAIN"),true,"arrow",IsPhone?54:62,PadUI&&debriefFocus==0)){Confirm();return;}
            if(ActionButton(x+half+16,by,half,PadUI?PadTag(PadWest)+"LEADERBOARD":"LEADERBOARD",false,"cup",IsPhone?54:62,PadUI&&debriefFocus==1)){previous=page;Show(ScreenId.Board);return;}
            bool menuFocus=PadUI&&debriefFocus==2;
            bool hot=Hover(x+cw*.5f-115,by+(IsPhone?68:76),230,48)||menuFocus;
            if(menuFocus){Box(x+cw*.5f-115,by+(IsPhone?68:76),230,48,Orange);FocusRing(x+cw*.5f-115,by+(IsPhone?68:76),230,48);}
            Text(PadUI?PadTag(PadEast)+"MAIN MENU":"MAIN MENU",x+cw*.5f,by+(IsPhone?92:100),17,menuFocus?Ink:hot?Orange:White,true,1);
            if(Click(x+cw*.5f-115,by+(IsPhone?68:76),230,48))Home();
        }
        void Meter(string name,float x,float y,float w,int value,int total,Color c)
        {
            Tech(name,x,y,White,0,IsPhone?13:15);Tech(value.ToString(),x+w,y,c,2,IsPhone?14:16);
            Box(x,y+15,w,6,A(White,.24f));
            Box(x,y+15,w*Clamp01(value/(float)Max(1,total)),6,c);
        }
        void Hud()
        {
            float cx=W*.5f;
            Pic(vignette,uiFullX,uiFullY,uiFullW,uiFullH,hurt>0?A(Red,hurt):Black(.24f));
            if(detailHud){
                if(book.overhead){
                    Vector3 line=WorldToUi(V(0,.82f,-3));
                    Box(cx-230,line.y,460,2,Blue);
                }
                foreach(var e in enemies){
                    var p=WorldToUi(e.Center);float x=p.x,y=p.y;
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
                if(TouchUI){
                    Meter("OUTPOST",20,24,180,baseHp,100,baseHp<=30?Red:Blue);
                    Meter("HULL",218,24,180,hull,Fleet.Health(Id),hull<=30?Red:White);
                }else{
                    Meter("OUTPOST",39,39,223,baseHp,100,baseHp<=30?Red:Blue);
                    Meter("HULL",39,H-66,223,hull,Fleet.Health(Id),hull<=30?Red:White);
                    Tech((PadUI?PadTag(PadNorth,"  ")+"SKY PULSE    ":"Q  SKY PULSE    ")+(pulseTimer>0?CeilToInt(pulseTimer)+"s":"READY"),39,H-105,Blue,0,15);
                    Tech((PadUI?PadTag(PadWest,"  "):"E   ")+Fleet.Power[Id%4].ToUpperInvariant()+"   "+(cooldown>0?CeilToInt(cooldown)+"s":"READY"),W-39,H-62,White,2,15);
                }
            }
            bool risk=hazards.Any(Inside);
            string cue=risk?"Move clear":warning>0?"Outpost hit":noticeTime>0?notice:intro>0?WaveName[run.wave-1]:
                elapsed<8?(PadUI?(PadIsRemote?"SWIPE Move   CLICK Auto-fire   PLAY/PAUSE Pause   MENU Back":"L-STICK Move   R-STICK Aim   "+PadR2+" Fire   "+PadSouth+" Auto   "+PadL2+" Boost   "+PadWest+" Ability   "+PadNorth+" Pulse   "+PadR3+" View"):
                    TouchUI?"Left pad: Move   ·   Hold FIRE or tap enemies   ·   Boost / Ability / Pulse":
                    "WASD   Move      Space   Auto      Q   Sky pulse      E   Ability      C   View      H   Instruments"):
                enemies.Any(e=>e.type>=5)&&pulseTimer<=0?(PadUI?(PadIsRemote?"Sky pulse (controller)":PadNorth+" / "+PadL1+"    Sky pulse"):TouchUI?"Tap PULSE for Sky Pulse":"Q    Sky pulse"):
                hull<=30?"Low hull":baseHp<=30?"Outpost critical":"";
            if(cue!=""){
                float cueY=TouchUI?84f:H-42f;
                if(!TouchUI)Pic(up,uiFullX,H-116,uiFullW,uiFullY+uiFullH-(H-116),Black(.71f));
                Text(cue,cx,cueY,IsPhone?17:19,risk||warning>0?Red:White,true,1);
            }

            if(TouchUI){
                DrawTouchFlightControls();
            }else{
                Vector2 pUi=ScreenTopLeftToUi(pointer);
                float px=pUi.x,py=pUi.y;
                var fg=impact>0?Orange:White;
                for(int k=-1;k<=1;k+=2){
                    Line(px+7*k,py,px+16*k,py,4,Black(.63f));Line(px,py+7*k,px,py+16*k,4,Black(.63f));
                    Line(px+7*k,py,px+16*k,py,2,fg);Line(px,py+7*k,px,py+16*k,2,fg);
                }
                Box(px-1.5f,py-1.5f,3,3,fg);
            }
        }
        void DrawTouchFlightControls()
        {
            // Top-right compact flight utility buttons
            if(Flat(book.overhead?"CHASE":"OVERHEAD",W-282,30,104))ChangeView();
            if(Flat(detailHud?"HUD ON":"HUD",W-170,30,72,detailHud))detailHud=!detailHud;
            if(Flat("PAUSE",W-90,30,76)){Show(ScreenId.Pause);return;}

            // Bottom-left virtual analog flight stick
            Vector2 center=joyFingerId>=0?joyOriginUi:new Vector2(118f,H-118f);
            float rad=74f;
            for(int j=0;j<24;j++){
                float a0=j*PI/12f,a1=(j+1)*PI/12f;
                Line(center.x+Cos(a0)*rad,center.y+Sin(a0)*rad,center.x+Cos(a1)*rad,center.y+Sin(a1)*rad,2f,A(White,joyFingerId>=0?.55f:.28f));
            }
            Vector2 nub=center+new Vector2(touchMoveVec.x,-touchMoveVec.y)*rad;
            Box(nub.x-22,nub.y-22,44,44,joyFingerId>=0?A(Orange,.85f):A(White,.22f));
            Border(nub.x-22,nub.y-22,44,44,White,2);

            // Bottom-right multi-touch combat cluster (FIRE, BOOST, ABILITY, PULSE)
            Rect fireR=new Rect(W-132,H-126,112,104);
            bool fireHeld=IsUiRectHeld(fireR,12f);
            touchFlightFire=fireHeld;
            Box(fireR.x,fireR.y,fireR.width,fireR.height,fireHeld?Orange:A(Orange,.82f));
            Border(fireR.x,fireR.y,fireR.width,fireR.height,White,fireHeld?2:1);
            Tech("FIRE",fireR.x+fireR.width*.5f,fireR.y+fireR.height*.5f,Ink,1,19);

            Rect boostR=new Rect(W-252,H-106,108,84);
            bool boostHeld=IsUiRectHeld(boostR,10f);
            touchFlightBoost=boostHeld;
            Box(boostR.x,boostR.y,boostR.width,boostR.height,boostHeld?Orange:Black(.72f));
            Border(boostR.x,boostR.y,boostR.width,boostR.height,boostHeld?Orange:A(White,.35f));
            Tech("BOOST",boostR.x+boostR.width*.5f,boostR.y+boostR.height*.5f,boostHeld?Ink:White,1,15);

            Rect abR=new Rect(W-132,H-196,112,58);
            bool abReady=cooldown<=0;
            Box(abR.x,abR.y,abR.width,abR.height,abReady?A(Paint(Fleet.Trim[Id]),.25f):Black(.68f));
            Border(abR.x,abR.y,abR.width,abR.height,abReady?Paint(Fleet.Trim[Id]):A(White,.22f));
            Tech(abReady?"ABILITY":CeilToInt(cooldown)+"s",abR.x+abR.width*.5f,abR.y+abR.height*.5f,abReady?White:Gray,1,14);
            if(Click(abR.x,abR.y,abR.width,abR.height))touchFlightSpecial=true;

            bool dronesUp=enemies.Any(e=>e.type>=5);
            Rect plR=new Rect(W-252,H-176,108,58);
            bool plReady=pulseTimer<=0;
            Box(plR.x,plR.y,plR.width,plR.height,plReady&&dronesUp?A(Blue,.32f):Black(.68f));
            Border(plR.x,plR.y,plR.width,plR.height,plReady&&dronesUp?Blue:A(White,.22f));
            Tech(plReady?"PULSE":CeilToInt(pulseTimer)+"s",plR.x+plR.width*.5f,plR.y+plR.height*.5f,plReady?Blue:Gray,1,14);
            if(Click(plR.x,plR.y,plR.width,plR.height))touchFlightPulse=true;

            // Show reticle while directly tapping/aiming on the 3D battleground
            if(touchAimFire){
                Vector2 pUi=ScreenTopLeftToUi(pointer);
                for(int k=-1;k<=1;k+=2){
                    Line(pUi.x+8*k,pUi.y,pUi.x+18*k,pUi.y,2.5f,Orange);
                    Line(pUi.x,pUi.y+8*k,pUi.x,pUi.y+18*k,2.5f,Orange);
                }
            }
        }
    }
}
