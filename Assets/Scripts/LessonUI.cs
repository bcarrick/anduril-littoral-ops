using System;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
using static Dustfall.Geometry;

namespace Dustfall
{
    public partial class Game
    {
        void WrapText(string t,float x,float y,float w,int size,Color c,float spacing)
        {
            if(Event.current.type!=EventType.Repaint)return;
            string s="";label.fontSize=size;label.font=menu;label.fontStyle=FontStyle.Normal;
            foreach(string word in t.Split(' ')){
                string next=s.Length==0?word:s+" "+word;
                if(s.Length>0&&label.CalcSize(new GUIContent(next)).x>w){
                    Text(s,x,y,size,c);y+=spacing;s=word;
                }else s=next;
            }
            Text(s,x,y,size,c);
        }
        bool comparePhoto;
        Vector2 lastPointer;
        void CloseReference(){
            comparePhoto=false;
            if(localFrame)Destroy(localFrame);
            localFrame=null;
        }
        void PinReference(int step=0){
            if(active.photos.Length==0)return;
            if(lesson!=Lesson.Photos){
                if(comparePhoto){photoPaused=stopped;lesson=Lesson.Photos;}
                Photo(step);
            }
            stopped=photoPaused;lesson=Lesson.Explore;comparePhoto=true;notesOpen=hideInfo=false;
        }
        void Inset(){
            float width=425,height=localFrame?Clamp(width*localFrame.height/localFrame.width,210,395):242;
            Box(32,102,width+16,height+63,Black(.86f));
            if(localFrame)Pic(localFrame,40,110,width,height,Color.white,ScaleMode.ScaleToFit);
            else Text("Local reference unavailable",253,110+height*.5f,19,White,true,1);
            float y=height+137;
            Tech((chapter==7&&photoIndex>0?"FACTORY CONTEXT":"LOCAL REFERENCE")+"   "+(photoIndex+1)+" / "+active.photos.Length,52,y,White);
            if(Tool("left",340,y))PinReference(-1);
            if(Tool("right",384,y))PinReference(1);
            if(Tool("cross",438,y))CloseReference();
        }
        void Photo(int delta){
            if(active.photos.Length==0)return;
            if(lesson!=Lesson.Photos){if(!comparePhoto)photoIndex=0;photoPaused=stopped;}
            comparePhoto=false;
            lesson=Lesson.Photos;stopped=true;
            if(localFrame)Destroy(localFrame);localFrame=null;
            var src=active.photos;
            photoIndex=(photoIndex+delta+src.Length)%src.Length;
            string name=src[photoIndex];
            var folder=name.Split('_')[0];
            string basePath=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads","anduril-context-pack","model_ready");
            string path=Path.Combine(basePath,folder,name+".jpg");
            if(!File.Exists(path))return;
            try{
                var img=new Texture2D(2,2,TextureFormat.RGB24,false);
                if(img.LoadImage(File.ReadAllBytes(path),true))localFrame=img;
                else Destroy(img);
            }catch(IOException){localFrame=null;}catch(UnauthorizedAccessException){localFrame=null;}
        }
        void PhotoView(){
            FullBox(Black(.96f));Header("LOCAL REFERENCE    /    "+(chapter==7&&photoIndex!=0?"FACTORY CONTEXT":active.product.ToUpperInvariant()));
            if(localFrame)Pic(localFrame,L,100,W-2*L,H-256,Color.white,ScaleMode.ScaleToFit);
            else{
                Text("Local reference unavailable",W*.5f,H*.5f-22,30,White,true,1);
                Text("Place the supplied anduril-context-pack folder in Downloads to view original frames.",W*.5f,H*.5f+31,19,Gray,false,1);
            }
            Tech(active.photos[photoIndex]+".jpg",L,H-66,Gray);
            Tech((photoIndex+1)+"    /    "+active.photos.Length,W*.5f,H-66,White,1,17);
            if(Tool("left",W*.5f-104,H-66))Photo(-1);
            if(Tool("right",W*.5f+104,H-66))Photo(1);
            if(Flat(PadUI?PadTag(PadSouth)+"COMPARE IN 3D":"B   COMPARE IN 3D",W-L-229,H-66,229))PinReference();
        }
        void DrawAcademy(){
            if(showing){DrawTour();return;}if(indexOpen){Sources();return;}
            if(lesson==Lesson.Photos){PhotoView();return;}
            if(lesson==Lesson.Catalog){Library();return;}
            if(lesson==Lesson.Report){ResultCard();return;}
            if(hideInfo&&!stopped)return;
            bool demo=lesson==Lesson.Explore;
            bool tools=notesOpen||comparePhoto||stopped||scrubbing||introFade>0;
            float cx=W*.5f;
            if(demo&&tools){
                Pic(down,uiFullX,uiFullY,uiFullW,128-uiFullY,Black(.77f));
                Pic(up,uiFullX,H-(IsPhone?132:157),uiFullW,uiFullY+uiFullH-(H-(IsPhone?132:157)),Black(.88f));

                if(IsPhone&&!qa&&!filming){
                    float topY=34f;
                    Text(active.product,18,topY,22,White,true);
                    float scenW=Clamp(W*.26f,180f,250f);
                    if(Flat((alternate?"02 ":"01 ")+DisplayTitle.ToUpperInvariant(),195,topY,scenW,alternate)){ChangeActivity();return;}
                    if(Tool("cross",W-26,topY)){LessonBack();return;}
                    if(Flat("PLAY",W-176,topY,116,true)){Catalog(chapter,Lesson.Challenge);return;}
                    if(Flat(notesOpen?"CLOSE":"NOTES",W-294,topY,108,notesOpen)){if(comparePhoto)CloseReference();notesOpen=!notesOpen;}
                    if(notesOpen){
                        float nw=Min(430f,W*.48f);
                        Pic(shade,uiFullX,62,nw-uiFullX+90,H-168,Black(.97f));
                        Tech(active.domain,18,86,Orange,0,13);
                        Text(DisplayTitle,18,120,26,White,true);
                        WrapText(active.idea,18,158,nw-28,16,White,22);
                        StoryNote(18);
                    }
                    float y=H-68f,left=18f,right=W-18f,w=right-left;
                    Box(left,y,w,4,A(White,.35f));Box(left,y,w*Phase,4,Orange);Box(left+w*Phase-4,y-7,8,18,White);
                    if(Event.current.type==EventType.MouseDown&&Hover(left-6,y-18,w+12,38)){scrubbing=true;Event.current.Use();}
                    if(scrubbing){
                        story=Clamp01((Event.current.mousePosition.x-left)/w)*23.999f;
                        Pose(0);
                        if(Event.current.type==EventType.MouseUp||(Input.touchCount==0&&!Input.GetMouseButton(0)))scrubbing=false;
                    }
                    float by=H-30f;
                    if(Flat(stopped?"PLAY":"PAUSE",left,by,96))stopped=!stopped;
                    if(Flat(rate.ToString("0.##")+"×",left+104,by,74))rate=rate==1?.25f:rate==.25f?.5f:rate==.5f?2:1;
                    if(Flat("RESET",left+186,by,88))ResetView();
                    if(Flat(freeLook?"FREE":"ORBIT",left+282,by,86,freeLook))freeLook=!freeLook;
                    Tech("DRAG ORBIT  ·  PINCH ZOOM",cx+40,by,Gray,1,13);
                    if(Tool("left",right-70,by)){Catalog(chapter-1,Lesson.Explore);return;}
                    if(Tool("right",right-16,by)){Catalog(chapter+1,Lesson.Explore);return;}
                }else{
                    bool showLocalRefs=hasLocalRefPack&&active.photos.Length>0;
                    Text(active.product,40,43,23,White,true);
                    string tabLbl=(PadUI?"▲  ":"TAB  ")+DisplayTitle.ToUpperInvariant();
                    if(Flat(tabLbl,238,44,258,alternate)){ChangeActivity();return;}
                    if(Flat(PadUI?PadTag(PadSelect,"  ")+"SOURCES":"J   SOURCES",506,44,PadUI?154:134)){indexOpen=true;sourceSelection=chapter;return;}
                    if(Tool("cross",W-40,44)){LessonBack();return;}
                    if(Flat(PadUI?PadTag(PadSouth)+"PLAY":"ENTER   PLAY",W-244,44,166,PadUI)){Catalog(chapter,Lesson.Challenge);return;}
                    float rx=W-254;
                    if(showLocalRefs){
                        rx-=137;
                        if(Flat("V   PHOTOS",rx,44,130)){Photo(0);return;}
                        rx-=10;
                    }
                    rx-=172;
                    if(Flat(notesOpen?(PadUI?PadTag(PadNorth)+"CLOSE":"I   CLOSE"):(PadUI?PadTag(PadNorth)+"NOTES":"I   FIELD NOTES"),rx,44,172,notesOpen)){if(comparePhoto)CloseReference();notesOpen=!notesOpen;}
                    if(showLocalRefs){
                        rx-=158;
                        if(Flat(comparePhoto?"B   UNPIN":"B   COMPARE",rx,44,150,comparePhoto)){
                            if(comparePhoto)CloseReference();else PinReference();
                        }
                    }
                    if(comparePhoto)Inset();
                    if(notesOpen){
                        Pic(shade,uiFullX,72,583-uiFullX,H-194,Black(.99f));
                        Tech(active.domain,43,136,Orange);
                        Text(DisplayTitle,40,185,33,White,true);
                        WrapText(active.idea,43,238,349,18,White,25);
                        StoryNote(43);
                        Tech(chapter==8||chapter==9?"PHOTO STUDY":"INTERACTIVE SCENE",43,H-262,Blue);
                        WrapText(ActivityGoal,43,H-226,340,18,White,24);
                    }
                    float y=H-80,left=44,right=W-44,w=right-left;
                    Box(left,y,w,3,A(White,.35f));Box(left,y,w*Phase,3,Orange);Box(left+w*Phase-3,y-5,6,13,White);
                    if(Event.current.type==EventType.MouseDown&&Hover(left-5,y-12,w+10,28)){scrubbing=true;Event.current.Use();}
                    if(scrubbing){
                        story=Clamp01((Event.current.mousePosition.x-left)/w)*23.999f;
                        Pose(0);
                        if(Event.current.type==EventType.MouseUp||!Input.GetMouseButton(0))scrubbing=false;
                    }
                    if(Flat(PadUI?(stopped?PadTag(PadWest,"  ")+"PLAY":PadTag(PadWest,"  ")+"PAUSE"):(stopped?"PLAY":"PAUSE"),left,y+43,PadUI?112:94))stopped=!stopped;
                    if(Flat((PadUI?"▼ ":"")+rate.ToString("0.##")+"×",left+(PadUI?119:101),y+43,PadUI?94:86))rate=rate==1?.25f:rate==.25f?.5f:rate==.5f?2:1;
                    if(!PadUI&&Flat("REPLAY",left+195,y+43,96)){story=0;stopped=false;}
                    if(Flat(PadUI?(freeLook?PadTag(PadL3,"  ")+"FREE":PadTag(PadL3,"  ")+"ORBIT"):(freeLook?"F   FREE FLIGHT":"F   ORBIT"),right-(PadUI?354:396),y+43,PadUI?132:165))freeLook=!freeLook;
                    if(Flat(PadUI?PadTag(PadR3,"  ")+"RESET":"R   RESET",right-(PadUI?214:223),y+43,PadUI?116:116))ResetView();
                    if(Tool("left",right-69,y+43)){Catalog(chapter-1,Lesson.Explore);return;}
                    if(Tool("right",right-13,y+43)){Catalog(chapter+1,Lesson.Explore);return;}
                    string barHint=PadUI
                        ?(PadIsRemote?(freeLook?"SWIPE LOOK   MENU BACK":"SWIPE ORBIT   ◀/▶ STAGES   PLAY/PAUSE HIDE   MENU BACK"):freeLook?"L-STICK FLY   R-STICK LOOK   "+PadL2+"/"+PadR2+" ALT   "+PadL1+"/"+PadR1+" CHAPTERS   "+PadEast+" BACK":"STICKS ORBIT   "+PadL2+"/"+PadR2+" ZOOM   ◀/▶ STAGES   "+PadL1+"/"+PadR1+" CHAPTERS   "+PadStart+" HIDE   "+PadEast+" BACK")
                        :(freeLook?"DRAG TO LOOK    WASD TO FLY    Q / E FOR HEIGHT    SHIFT FOR SPEED":"DRAG TO ORBIT    SCROLL TO ZOOM    H TO HIDE    ESC FOR CHAPTERS");
                    Tech(barHint,cx-(PadUI?18:38),H-37,White,1,PadUI?13:15);
                }
            }
            if(Trial)TrialHud();
        }
        bool Flat(string s,float x,float y,float w,bool on=false){
            bool hot=Hover(x,y-21,w,42);
            Box(x,y-21,w,42,on?Orange:hot?A(Orange,.81f):Black(.69f));
            if(on)FocusRing(x,y-21,w,42);else Border(x,y-21,w,42,A(White,.26f));
            Tech(s,x+w*.5f,y,on||hot?Ink:White,1,IsPhone?14:15);
            return Click(x,y-21,w,42);
        }
        void Library(){
            if(IsPhone&&!qa&&!filming){LibraryPhone();return;}

            float x=54,w=449;
            Pic(shade,uiFullX,uiFullY,766-uiFullX,uiFullH,Black(.95f));
            Box(uiFullX,uiFullY,499-uiFullX,uiFullH,Black(.62f));
            Box(498,uiFullY,1,uiFullH,A(White,.21f));
            Icon("brand",x+17,54,34,White,2.5f);Text("A N D U R I L",x+50,55,20,White,true);
            Tech("PRODUCT EXPLORER",x+242,55,Blue,0,14);
            Text("Atlas",x,130,42,White,true);
            Tech("12 CHAPTERS   /   24 SCENARIOS",456,136,Gray,2);
            float listTop=176f,listBot=H-102f;
            float gap=(listBot-listTop)/syllabus.Length;
            for(int i=0;i<syllabus.Length;i++){
                float y=listTop+i*gap;
                bool on=i==chapter,hot=Hover(x-14,y,w-27,gap-3);
                if(on||hot)Box(x-14,y,w-27,gap-3,A(on?Orange:White,on?.19f:.11f));
                if(on)Box(x-14,y,5,gap-3,Orange);
                Box(x-14,y+gap-2,w-27,1,A(White,.104f));
                Tech((i+1).ToString("00"),x+4,y+gap*.48f,on?Orange:Gray,0,15);
                Text(syllabus[i].product,x+43,y+gap*.48f,18,on?Orange:White,true);
                Text(on?DisplayTitle:syllabus[i].title,x+362,y+gap*.48f,15,Gray,false,2);
                if((book.completed&(1<<i))!=0)Box(x-5,y+gap*.48f-6,3,5,Blue);
                if((book.completed&(1<<(i+12)))!=0)Box(x-5,y+gap*.48f+2,3,5,Orange);
                Icon("right",x+378,y+gap*.48f,19,on?Orange:Gray);
                if(Click(x-14,y,w-27,gap-3)){Catalog(i,on?Lesson.Explore:Lesson.Catalog);return;}
            }
            if(ActionButton(x-13,H-81,423,PadUI?PadTag(PadNorth)+"DUSTFALL / ARCADE":"DUSTFALL   /   ARCADE",false,"plane",53)){Show(ScreenId.Home);return;}

            if(Flat(PadUI?PadTag(PadStart,"   ")+"GUIDED TOUR":"T   GUIDED TOUR   3:30",536,54,PadUI?240:252)){StartTour();return;}
            if(Flat(PadUI?PadTag(PadSelect,"   ")+"SOURCES":"J   PUBLIC SOURCES",PadUI?788:801,54,PadUI?196:212)){indexOpen=true;sourceSelection=chapter;return;}

            float toolRight=W-49f;
            if(CanQuit){if(Tool("power",toolRight,54))Application.Quit();toolRight-=58f;}
            if(CanToggleWindow){if(Tool("expand",toolRight,54))ToggleWindow();toolRight-=60f;}
            if(Tool(book.silent?"mute":"audio",toolRight,54))Sound();

            if(IsTV){
                string padTag=hasGamepad?(Pad==PadKind.PlayStation?"PS5 CONTROLLER":"CONTROLLER CONNECTED"):"CONNECT CONTROLLER";
                Box(toolRight-236,36,198,34,Black(.64f));
                Border(toolRight-236,36,198,34,hasGamepad?A(Blue,.65f):A(Orange,.75f));
                Tech(padTag,toolRight-137,53,hasGamepad?Blue:Orange,1,12);
            }

            float a=544f;
            Pic(up,499,H-345,uiFullX+uiFullW-499,uiFullY+uiFullH-(H-345),Black(.96f));
            Box(a-11,H-248,403,31,Black(.61f));Stripes(a,H-232);Tech(active.domain,a+41,H-232,Orange);
            Text(active.product,a-2,H-176,43,White,true);
            Text("Illustrative 3D scenes",a+265,H-169,17,White);

            float btnW=Min(276f,(W-a-90f)*.5f);
            if(Flat((PadUI?PadTag(PadL1,"  01 "):"01   ")+active.title,a,H-120,btnW,!alternate)&&alternate){ChangeActivity();return;}
            if(Flat((PadUI?PadTag(PadR1,"  02 "):"02   ")+portfolio[chapter][4],a+btnW+10,H-120,btnW,alternate)&&!alternate){ChangeActivity();return;}
            if(ActionButton(a,H-86,btnW,PadUI?PadTag(PadSouth)+"EXPLORE IN 3D":"EXPLORE IN 3D",PadUI,"view",52,PadUI)){Catalog(chapter,Lesson.Explore);return;}
            if(ActionButton(a+btnW+10,H-86,btnW,PadUI?PadTag(PadWest)+"PLAY CHALLENGE":"PLAY CHALLENGE",false,"arrow",52)){Catalog(chapter,Lesson.Challenge);return;}
            Tech((chapter+1).ToString("00")+"    /    "+syllabus.Length,W-44,H-64,Gray,2,16);

            if(PadUI)
                Tech((PadIsRemote?"SWIPE: CHAPTERS   ·   CLICK: EXPLORE   ·   MENU: BACK":"D-PAD / L-STICK: CHAPTERS   ·   R-STICK: ORBIT   ·   "+PadL1+"/"+PadR1+": SCENARIO   ·   "+PadSouth+": EXPLORE   ·   "+PadWest+": CHALLENGE   ·   "+PadNorth+": ARCADE"),a,H-18,Gray,0,12);
        }
        void LibraryPhone(){
            float railW=Clamp(W*.38f,350f,430f);
            Pic(shade,uiFullX,uiFullY,railW-uiFullX+140,uiFullH,Black(.94f));
            Box(uiFullX,uiFullY,railW-uiFullX,uiFullH,Black(.68f));
            Box(railW,uiFullY,1,uiFullH,A(White,.22f));

            Icon("brand",24,28,24,White,2.3f);
            Text("A N D U R I L",48,29,16,White,true);
            Tech("ATLAS  ·  12 CHAPTERS",16,66,Blue,0,13);
            Tech("24 SCENARIOS",railW-14,66,Gray,2,12);

            Rect listRect=new Rect(0,88,railW,H-162);
            float rowH=56f;
            GUI.BeginGroup(listRect);
            for(int i=0;i<syllabus.Length;i++){
                float iy=i*rowH-catalogScroll;
                if(iy+rowH<0||iy>listRect.height)continue;
                bool on=i==chapter;
                if(on)Box(0,iy,railW-1,rowH-3,A(Orange,.20f));
                if(on)Box(0,iy,5,rowH-3,Orange);
                Box(10,iy+rowH-2,railW-20,1,A(White,.11f));
                Tech((i+1).ToString("00"),16,iy+20,on?Orange:Gray,0,14);
                Text(syllabus[i].product,48,iy+20,19,on?Orange:White,true);
                Text(on?DisplayTitle:syllabus[i].title,48,iy+41,14,Gray);
                if((book.completed&(1<<i))!=0)Box(railW-36,iy+19,6,6,Blue);
                if((book.completed&(1<<(i+12)))!=0)Box(railW-24,iy+19,6,6,Orange);
                Icon("right",railW-16,iy+rowH*.5f,16,on?Orange:Gray);
                if(!listSuppressClick&&Click(0,iy,railW,rowH-3)){
                    GUI.EndGroup();
                    Catalog(i,on?Lesson.Explore:Lesson.Catalog);
                    return;
                }
            }
            GUI.EndGroup();

            if(ActionButton(12,H-64,railW-24,"DUSTFALL / ARCADE",false,"plane",52)){Show(ScreenId.Home);return;}

            float rx=railW+18f,rw=W-rx-14f;
            if(Flat("TOUR 3:30",rx,34,132)){StartTour();return;}
            if(Flat("SOURCES",rx+140,34,120)){indexOpen=true;sourceSelection=chapter;return;}
            if(Tool(book.silent?"mute":"audio",W-28,34))Sound();

            Pic(up,railW,H-245,uiFullX+uiFullW-railW,uiFullY+uiFullH-(H-245),Black(.95f));
            Stripes(rx+2,H-186,.9f);Tech(active.domain,rx+36,H-186,Orange,0,13);
            Tech((chapter+1).ToString("00")+" / "+syllabus.Length,W-18,H-186,Gray,2,14);
            Text(active.product,rx,H-144,34,White,true);

            float half=(rw-10f)*.5f;
            if(Flat("01  "+active.title,rx,H-96,half,!alternate)&&alternate){ChangeActivity();return;}
            if(Flat("02  "+portfolio[chapter][4],rx+half+10,H-96,half,alternate)&&!alternate){ChangeActivity();return;}
            if(ActionButton(rx,H-64,half,"EXPLORE 3D",false,"view",52)){Catalog(chapter,Lesson.Explore);return;}
            if(ActionButton(rx+half+10,H-64,half,"PLAY CHALLENGE",true,"arrow",52)){Catalog(chapter,Lesson.Challenge);return;}

            if(androidBackPrompt>0){
                Box(W*.5f-175,H-110,350,36,Black(.92f));Border(W*.5f-175,H-110,350,36,Orange);
                Tech("PRESS BACK AGAIN TO EXIT",W*.5f,H-92,White,1,14);
            }
        }
        void TrialHud(){
            float cx=W*.5f;
            if(stopped){
                DrawChallengePause();
                return;
            }
            Pic(up,uiFullX,H-(IsPhone?144:158),uiFullW,uiFullY+uiFullH-(H-(IsPhone?144:158)),Black(.84f));
            bool help=notesOpen||introFade>0||IsPhone;
            if(help){
                Pic(down,uiFullX,uiFullY,uiFullW,(IsPhone?104:176)-uiFullY,Black(IsPhone?.78f:.91f));
                Text(active.product+"  ·  "+DisplayTitle,IsPhone?18:41,IsPhone?26:39,IsPhone?20:23,White,true);
                if(!IsPhone||notesOpen)
                    Text(notesOpen?ActivityGoal:InputGuide,IsPhone?18:41,IsPhone?58:78,IsPhone?16:19,White);
                if(IsPhone){
                    if(Flat(notesOpen?"HIDE BRIEF":"BRIEF",W-226,28,116,notesOpen))notesOpen=!notesOpen;
                    if(Flat("PAUSE",W-102,28,88)){stopped=true;challengePauseFocus=0;}
                }else if(PadUI){
                    Tech((PadIsRemote?"CLICK  BRIEF     PLAY/PAUSE  PAUSE     MENU  CHAPTERS":PadTag(PadSelect,"  ")+"BRIEF     "+PadStart+"  PAUSE     "+PadEast+"  CHAPTERS"),W-40,42,White,2,14);
                }else{
                    Tech("I   BRIEF     H   HIDE     P   PAUSE     ESC   CHAPTERS",W-44,42,White,2);
                }
            }
            string hint="";
            string actKey=PadUI?PadAction:TouchUI?"TAP":"SPACE";
            switch(chapter){
                case 0:
                    hint=Abs(Phase*3-gate-.5f)<.165f?(actKey+"   Take photograph"):new[]{"Water tower","Bridge","Reservoir"}[LandmarkIndex];break;
                case 1:hint=Abs(progress-9-18*gate)<3.15f?(alternate?("Hold "+actKey+"   Collect sample"):("Hold "+actKey+"   Deliver parcel")):"Follow the next island";break;
                case 2:if(help)hint=PadUI?(PadIsRemote?"Swipe left / right   Steer through rings":"L-Stick / D-Pad   Steer through rings"):TouchUI?"Hold LEFT or RIGHT to steer":"A    Left                  D    Right";break;
                case 3:
                    Box(cx-177,H-(IsPhone?102:58),354,4,A(White,.48f));Box(cx-49,H-(IsPhone?104:60),98,8,Blue);
                    Box(cx+168*Trolley-3,H-(IsPhone?111:67),6,22,White);
                    hint=new[]{"Slide","Lift","Settle"}[Min(marks,2)]+"     /     "+actKey;break;
                case 4:hint="Stored energy  "+CeilToInt(battery)+"%      Sunlight  "+RoundToInt(100*Sunlight)+"%";break;
                case 5:hint="Open road    "+(Road(marks)==0?"Left":"Right");break;
                case 6:hint="Water level    "+WaterLevel;break;
                case 7:hint=marks==6?"Teams returning":"Request    "+relief[Request];break;
                case 8:case 9:
                    hint=(chapter==8?char.ToUpper(bands[marks][0])+bands[marks].Substring(1)+" lighthouse":framesWanted[marks])+"      /      "+FrameHelp();break;
                case 10:hint=holdFor>0?"Ridge aligned":alternate?(PadUI?(PadIsRemote?"Tap a pair below":PadWest+" Left pair   "+PadSouth+" Right pair   "+PadNorth+" Both ends"):"1   Left pair     2   Right pair     3   Both ends"):(PadUI?(PadIsRemote?"Tap a panel below to flip it":"Press "+PadWest+", "+PadSouth+" or "+PadNorth+" to flip a panel"):"Flip a tile with 1, 2 or 3");break;
                case 11:hint=alternate?"Match the black bars to a bay":"Bay "+(Bay+1)+"    /    "+bands[Bay]+" stripe";break;
            }

            // Choice buttons for chapters 4, 5, 6, 7, 10, 11 (works with Mouse, Touch, AND shows PS5 glyphs on Apple TV!)
            if(chapter>=4&&chapter<=7||chapter==10||chapter==11){
                int n=chapter==5?2:3;
                float bw=IsPhone?(n==2?210f:174f):184f;
                float gap=IsPhone?12f:10f;
                float totalW=n*bw+(n-1)*gap;
                float startX=cx-totalW*.5f;
                float btnY=H-(IsPhone?34f:36f);
                string[] padGlyphs=PadIsRemote?new[]{"","",""}:n==2?new[]{PadWest+" / "+PadL1,PadSouth+" / "+PadR1}:new[]{PadWest,PadSouth,PadNorth};
                for(int k=0;k<n;k++){
                    string cap;
                    if(chapter==4)cap=new[]{"ECO","NORMAL","HIGH"}[k];
                    else if(chapter==5)cap=k==0?"LEFT":"RIGHT";
                    else if(chapter==6)cap=High(k)+" UNITS";
                    else if(chapter==7)cap=busy[k]>0?"BUSY "+CeilToInt(busy[k])+"s":relief[k].ToUpperInvariant();
                    else if(chapter==10)cap=alternate?new[]{"LEFT PAIR","RIGHT PAIR","BOTH ENDS"}[k]:new[]{"PANEL 1","PANEL 2","PANEL 3"}[k];
                    else cap="BAY "+(k+1);
                    string prefix=PadUI?(padGlyphs[k]+"  "):(TouchUI?"":(k+1)+"  ");
                    bool activeChoice=chapter==4||chapter==5||chapter==11?choice==k:false;
                    float bx=startX+k*(bw+gap);
                    if(Flat(prefix+cap,bx,btnY,bw,activeChoice)){touchChoicePick=k;return;}
                    if(chapter==11)Box(bx,btnY-21,bw,4,Paint(ChapterWorld.tones[k]));
                    if(chapter==6||chapter==7){
                        var p=WorldToUi(ChapterWorld.Station(k)+Vector3.up*1.16f);
                        if(p.z>0&&p.y>88&&p.y<H-118){
                            Box(p.x-42,p.y-16,84,32,Black(.72f));
                            string tag=PadUI?(padGlyphs[k]+(chapter==6?" / "+High(k):"")):chapter==6?(k+1)+" / "+High(k):"0"+(k+1);
                            Tech(tag,p.x,p.y,Blue,1,15);
                        }
                    }
                }
            }

            // Touch-first interactive action buttons for non-choice chapters (0, 1, 2, 3, 8, 9)
            if(TouchUI){
                if(chapter==0){
                    bool inWin=Abs(Phase*3-gate-.5f)<.165f;
                    if(ActionButton(cx-135,H-70,270,"CAPTURE PHOTO",inWin,"view",54))touchActionPress=true;
                }else if(chapter==1){
                    bool overPad=Abs(progress-9-18*gate)<3.15f;
                    Rect hr=new Rect(cx-155,H-70,310,56);
                    bool holding=IsUiRectHeld(hr,14f);
                    touchActionHold=holding;
                    Box(hr.x,hr.y,hr.width,hr.height,holding?Orange:overPad?A(Orange,.82f):Black(.74f));
                    Border(hr.x,hr.y,hr.width,hr.height,holding||overPad?Orange:A(White,.35f));
                    Tech(holding?"HOVERING...":(alternate?"HOLD TO COLLECT":"HOLD TO HOVER"),cx,hr.y+hr.height*.5f,holding||overPad?Ink:White,1,16);
                }else if(chapter==2){
                    Rect lr=new Rect(24,H-82,164,64);
                    Rect rr=new Rect(W-188,H-82,164,64);
                    bool lh=IsUiRectHeld(lr,16f),rh=IsUiRectHeld(rr,16f);
                    touchSteerAxis=(rh?1f:0f)-(lh?1f:0f);
                    Box(lr.x,lr.y,lr.width,lr.height,lh?Orange:Black(.72f));Border(lr.x,lr.y,lr.width,lr.height,lh?Orange:A(White,.32f));
                    Tech("◀  LEFT",lr.x+lr.width*.5f,lr.y+lr.height*.5f,lh?Ink:White,1,17);
                    Box(rr.x,rr.y,rr.width,rr.height,rh?Orange:Black(.72f));Border(rr.x,rr.y,rr.width,rr.height,rh?Orange:A(White,.32f));
                    Tech("RIGHT  ▶",rr.x+rr.width*.5f,rr.y+rr.height*.5f,rh?Ink:White,1,17);
                }else if(chapter==3){
                    if(ActionButton(cx-135,H-66,270,"ALIGN CRANE",Abs(Trolley)<.29f,"arrow",52))touchActionPress=true;
                }else if(chapter==8||chapter==9){
                    if(ActionButton(cx-135,H-68,270,"CAPTURE PHOTO",Framed,"view",52))touchActionPress=true;
                    Rect zo=new Rect(W-148,H-66,58,50),zi=new Rect(W-82,H-66,58,50);
                    bool zoh=IsUiRectHeld(zo,10f),zih=IsUiRectHeld(zi,10f);
                    touchZoomAxis=(zoh?1f:0f)-(zih?1f:0f);
                    Box(zo.x,zo.y,zo.width,zo.height,zoh?Orange:Black(.72f));Border(zo.x,zo.y,zo.width,zo.height,A(White,.3f));
                    Tech("-",zo.x+29,zo.y+25,zoh?Ink:White,1,24);
                    Box(zi.x,zi.y,zi.width,zi.height,zih?Orange:Black(.72f));Border(zi.x,zi.y,zi.width,zi.height,A(White,.3f));
                    Tech("+",zi.x+29,zi.y+25,zih?Ink:White,1,24);
                }
            }

            if(chapter==2&&(notesOpen||IsPhone))StripChart(IsPhone?18:42,IsPhone?96:H-86);
            if(chapter==10||chapter==11)for(int k=0;k<3;k++){
                var p=WorldToUi(chapter==10?V((k-1)*1.034f,2.26f,.19f):V(3.4f*(k-1),3,8.85f));
                float w=Clamp(H*(chapter==10?.48f:1.48f)/Max(1,p.z),41,136);
                if(p.z>0&&p.y<H-82&&Click(p.x-w,p.y-w,2*w,2*w)){touchChoicePick=k;return;}
            }
            if(feedTime>.22f)hint=feedback;
            if(hint!=""){
                bool hasBottomControls=(chapter>=4&&chapter<=7)||chapter==10||chapter==11||(TouchUI&&(chapter==0||chapter==1||chapter==3||chapter==8||chapter==9));
                float y=H-(hasBottomControls?(IsPhone?92:91):(chapter==3&&IsPhone?124:43));
                if(chapter==3&&IsPhone)y=H-128;
                Text(hint,cx+1,y+1,IsPhone?18:20,Black(.92f),true,1);
                Text(hint,cx,y,IsPhone?18:20,feedTime>.22f?Blue:White,true,1);
            }
            if(timeLeft<10)Tech(CeilToInt(timeLeft)+"s",W-(IsPhone?22:43),H-(IsPhone?104:44),Orange,2,18);
        }
        void DrawChallengePause(){
            Panel(Min(500,W-48),Min(400,H-48),out float x,out float y);
            float pw=Min(500,W-48),bw=pw-80;
            x+=40;y+=44;
            Tech(active.product.ToUpperInvariant()+"   /   "+DisplayTitle.ToUpperInvariant(),x,y,Orange,0,14);
            Text("Paused",x,y+52,40,White,true);
            if(ActionButton(x,y+106,bw,PadUI?PadTag(PadSouth)+"RESUME":"RESUME",true,"arrow",56,PadUI&&challengePauseFocus==0)){stopped=false;return;}
            if(ActionButton(x,y+174,bw,PadUI?PadTag(PadWest)+"RESTART":"RESTART CHALLENGE",false,"arrow",56,PadUI&&challengePauseFocus==1)){Catalog(chapter,Lesson.Challenge);return;}
            if(ActionButton(x,y+242,bw,PadUI?PadTag(PadEast)+"CHAPTERS":"BACK TO CHAPTERS",false,"left",56,PadUI&&challengePauseFocus==2)){Catalog(chapter);return;}
        }
        void ResultCard(){
            if(chapter==0||chapter==8||chapter==9){
                float margin=IsPhone?28f:Max(44f,(W-1200f)*.5f);
                float gap=IsPhone?12f:15f;
                float thumbW=Min(390f,(W-margin*2f-gap*2f)/3f);
                float thumbH=thumbW*(244f/390f);
                float topY=H*.5f-thumbH*.5f-10f;
                Pic(shade,uiFullX,uiFullY,uiFullW,uiFullH,Black(.67f));FullBox(Black(.55f));
                Text(DisplayTitle,margin,topY-86,IsPhone?30:37,White,true);
                Tech(cleared?"CONTACT SHEET":"INCOMPLETE STUDY",margin,topY-40,Blue);
                for(int k=0;k<3;k++){
                    float a=margin+k*(thumbW+gap);
                    Box(a,topY,thumbW,thumbH,Black(.74f));
                    if(portraits[k])Pic(portraits[k],a,topY,thumbW,thumbH,Color.white);
                    Tech(chapter==0?new[]{"WATER TOWER","BRIDGE","RESERVOIR"}[k]:chapter==8?bands[k].ToUpperInvariant()+" LIGHTHOUSE":framesWanted[k].ToUpperInvariant(),a,topY+thumbH+24,White,0,IsPhone?13:14);
                }
                float by=topY+thumbH+54;
                if(ActionButton(margin,by,IsPhone?230:278,PadUI?(cleared?PadTag(PadSouth)+"NEXT CHAPTER":PadTag(PadSouth)+"RETRY"):(cleared?"NEXT CHAPTER":"RETRY"),true,"arrow",IsPhone?54:62,PadUI)){Catalog(cleared?chapter+1:chapter,cleared?Lesson.Explore:Lesson.Challenge);return;}
                if(ActionButton(margin+(IsPhone?244:300),by,IsPhone?210:261,PadUI?PadTag(PadEast)+"CHAPTERS":"CHAPTERS",false,"left",IsPhone?54:62))Catalog(chapter);
                return;
            }
            float pw=Min(674f,W-48f),ph=Min(422f,H-48f);
            Panel(pw,ph,out float x,out float y);x+=38;y+=44;
            Tech(active.product.ToUpperInvariant()+"    /    "+DisplayTitle.ToUpperInvariant(),x,y,Orange);
            Text(cleared?"Chapter complete":"Try another pass",x-2,y+62,IsPhone?34:42,White,true);
            Text(cleared?"Study complete":ActivityGoal,x,y+116,16,Blue);
            WrapText(cleared?active.idea:InputGuide,x,y+158,pw-76,17,Gray,23);
            float bw=(pw-92f)*.5f;
            if(ActionButton(x,y+ph-120,bw,PadUI?(cleared?PadTag(PadSouth)+"NEXT CHAPTER":PadTag(PadSouth)+"RETRY"):(cleared?"NEXT CHAPTER":"RETRY"),true,"arrow",56,PadUI)){if(cleared)Catalog(chapter+1);else Catalog(chapter,Lesson.Challenge);return;}
            if(ActionButton(x+bw+16,y+ph-120,bw,PadUI?PadTag(PadEast)+"CHAPTERS":"CHAPTERS",false,"left",56))Catalog(chapter);
        }
    }
}
