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
            Box(0,0,W,H,Black(.96f));Header("LOCAL REFERENCE    /    "+(chapter==7&&photoIndex!=0?"FACTORY CONTEXT":active.product.ToUpperInvariant()));
            if(localFrame)Pic(localFrame,L,100,W-2*L,H-256,Color.white,ScaleMode.ScaleToFit);
            else{
                Text("Local reference unavailable",W*.5f,H*.5f-22,30,White,true,1);
                Text("Place the supplied anduril-context-pack folder in Downloads to view original frames.",W*.5f,H*.5f+31,19,Gray,false,1);
            }
            Tech(active.photos[photoIndex]+".jpg",L,H-66,Gray);
            Tech((photoIndex+1)+"    /    "+active.photos.Length,W*.5f,H-66,White,1,17);
            if(Tool("left",W*.5f-104,H-66))Photo(-1);
            if(Tool("right",W*.5f+104,H-66))Photo(1);
            if(Flat("B   COMPARE IN 3D",W-L-229,H-66,229))PinReference();
        }
        void DrawAcademy(){
            if(showing){DrawTour();return;}if(indexOpen){Sources();return;}
            if(lesson==Lesson.Photos){PhotoView();return;}
            if(lesson==Lesson.Catalog){Library();return;}
            if(lesson==Lesson.Report){ResultCard();return;}
            if(hideInfo)return;
            bool demo=lesson==Lesson.Explore;
            bool tools=notesOpen||comparePhoto||stopped||scrubbing||introFade>0;
            float cx=W*.5f;
            if(demo&&tools){
                Pic(down,0,0,W,128,Black(.77f));
                Pic(up,0,H-157,W,157,Black(.88f));
                Text(active.product,43,43,23,White,true);
                if(Flat("TAB    "+DisplayTitle.ToUpperInvariant(),261,44,272,alternate)){ChangeActivity();return;}
                if(Flat("J   SOURCES",545,44,134)){indexOpen=true;sourceSelection=chapter;return;}
                if(Flat(notesOpen?"I   CLOSE":"I   FIELD NOTES",W-592,44,170,notesOpen)){if(comparePhoto)CloseReference();notesOpen=!notesOpen;}
                if(active.photos.Length>0&&Flat(comparePhoto?"B   UNPIN":"B   COMPARE",W-752,44,150,comparePhoto)){
                    if(comparePhoto)CloseReference();else PinReference();
                }
                if(comparePhoto)Inset();
                if(active.photos.Length>0&&Flat("V   PHOTOS",W-412,44,137)){Photo(0);return;}
                if(Flat("ENTER   PLAY",W-265,44,165)){Catalog(chapter,Lesson.Challenge);return;}
                if(Tool("cross",W-47,44)){LessonBack();return;}
                if(notesOpen){
                    Pic(shade,0,72,583,H-194,Black(.99f));
                    Tech(active.domain,43,136,Orange);
                    Text(DisplayTitle,40,185,33,White,true);
                    WrapText(active.idea,43,238,349,18,White,25);
                    StoryNote(43);
                    Tech(chapter==8||chapter==9?"PHOTO STUDY":"INTERACTIVE SCENE",43,H-291,Blue);
                    WrapText(ActivityGoal,43,H-252,340,18,White,24);
                }
                float y=H-80,left=44,right=W-44,w=right-left;
                Box(left,y,w,3,A(White,.35f));Box(left,y,w*Phase,3,Orange);Box(left+w*Phase-3,y-5,6,13,White);
                if(Event.current.type==EventType.MouseDown&&Hover(left-5,y-12,w+10,28)){scrubbing=true;Event.current.Use();}
                if(scrubbing){
                    story=Clamp01((Event.current.mousePosition.x-left)/w)*23.999f;
                    Pose(0);
                    if(Event.current.type==EventType.MouseUp||!Input.GetMouseButton(0))scrubbing=false;
                }
                if(Flat(stopped?"PLAY":"PAUSE",left,y+43,94))stopped=!stopped;
                if(Flat(rate.ToString("0.##")+"×",left+101,y+43,86))rate=rate==1?.25f:rate==.25f?.5f:rate==.5f?2:1;
                if(Flat("REPLAY",left+195,y+43,96)){story=0;stopped=false;}
                if(Flat(freeLook?"F   FREE FLIGHT":"F   ORBIT",right-396,y+43,165))freeLook=!freeLook;
                if(Flat("R   RESET",right-223,y+43,116))ResetView();
                if(Tool("left",right-69,y+43)){Catalog(chapter-1,Lesson.Explore);return;}
                if(Tool("right",right-13,y+43)){Catalog(chapter+1,Lesson.Explore);return;}
                Tech(freeLook?"DRAG TO LOOK    WASD TO FLY    Q / E FOR HEIGHT    SHIFT FOR SPEED":"DRAG TO ORBIT    SCROLL TO ZOOM    H TO HIDE    ESC FOR CHAPTERS",cx-38,H-37,White,1,15);
            }
            if(Trial)TrialHud();
        }
        bool Flat(string s,float x,float y,float w,bool on=false){
            bool hot=Hover(x,y-21,w,42);
            Box(x,y-21,w,42,on?Orange:hot?A(Orange,.81f):Black(.69f));
            Border(x,y-21,w,42,A(White,.26f));Tech(s,x+w*.5f,y,on||hot?Ink:White,1,15);
            return Click(x,y-21,w,42);
        }
        void Library(){
            float x=54,w=449;
            Pic(shade,0,0,766,H,Black(.95f));
            Box(0,0,499,H,Black(.62f));
            Box(498,0,1,H,A(White,.21f));
            Icon("brand",x+17,54,34,White,2.5f);Text("A N D U R I L",x+50,55,20,White,true);
            Tech("PRODUCT EXPLORER",x+242,55,Blue,0,14);
            Text("Atlas",x,135,43,White,true);
            
            Tech("12 CHAPTERS   /   24 SCENARIOS",456,142,Gray,2);
            float gap=(H-292)/syllabus.Length;
            for(int i=0;i<syllabus.Length;i++){
                float y=185+i*gap;
                bool on=i==chapter,hot=Hover(x-14,y,w-27,gap-4);
                if(on||hot)Box(x-14,y,w-27,gap-4,A(on?Orange:White,on?.165f:.11f));
                if(on)Box(x-14,y,4,gap-4,Orange);
                Box(x-14,y+gap-3,w-27,1,A(White,.104f));
                Tech((i+1).ToString("00"),x+4,y+gap*.47f,on?Orange:Gray,0,15);
                Text(syllabus[i].product,x+43,y+gap*.47f,19,on?Orange:White,true);
                Text(on?DisplayTitle:syllabus[i].title,x+362,y+gap*.47f,16,Gray,false,2);
                if((book.completed&(1<<i))!=0)Box(x-5,y+gap*.47f-6,3,5,Blue);
                if((book.completed&(1<<(i+12)))!=0)Box(x-5,y+gap*.47f+2,3,5,Orange);
                Icon("right",x+378,y+gap*.47f,21,on?Orange:Gray);
                if(Click(x-14,y,w-27,gap-4)){Catalog(i,on?Lesson.Explore:Lesson.Catalog);return;}
            }
            if(ActionButton(x-13,H-81,423,"DUSTFALL   /   ARCADE",false,"plane",53)){Show(ScreenId.Home);return;}
            if(Flat("T   GUIDED TOUR   3:30",548,54,252)){StartTour();return;}
            if(Flat("J   PUBLIC SOURCES",813,54,212)){indexOpen=true;sourceSelection=chapter;return;}
            if(Tool(book.silent?"mute":"audio",W-167,54))Sound();
            if(Tool("expand",W-107,54))ToggleWindow();
            if(Tool("power",W-49,54))Application.Quit();
            float a=553;
            Pic(up,499,H-345,W-499,345,Black(.96f));
            Box(a-11,H-238,403,31,Black(.61f));Stripes(a,H-222);Tech(active.domain,a+41,H-222,Orange);
            Text(active.product,a-2,H-166,43,White,true);
            Text("Illustrative 3D scenes",a+265,H-159,17,White);
            if(Flat("01   "+active.title,a,H-108,276,!alternate)&&alternate){ChangeActivity();return;}
            if(Flat("02   "+portfolio[chapter][4],a+284,H-108,276,alternate)&&!alternate){ChangeActivity();return;}
            if(ActionButton(a,H-74,276,"EXPLORE IN 3D",false,"view",52)){Catalog(chapter,Lesson.Explore);return;}
            if(ActionButton(a+284,H-74,276,"PLAY CHALLENGE",false,"arrow",52)){Catalog(chapter,Lesson.Challenge);return;}
            Tech((chapter+1).ToString("00")+"    /    "+syllabus.Length,W-53,H-61,Gray,2,16);
        }
        void TrialHud(){
            float cx=W*.5f;
            Pic(up,0,H-158,W,158,Black(.84f));
            bool help=notesOpen||stopped||introFade>0;
            if(help){
                Pic(down,0,0,W,176,Black(.91f));
                Text(stopped?"Paused":active.product,41,39,23,White,true);
                Text(notesOpen?ActivityGoal:ActivityGuide,41,78,19,White);
                Tech("I   BRIEF     H   HIDE     P   "+(stopped?"RESUME":"PAUSE")+"     ESC   CHAPTERS",W-44,42,White,2);
            }
            if(stopped)return;
            string hint="";
            switch(chapter){
                case 0:
                    hint=Abs(Phase*3-gate-.5f)<.165f?"Space    Take photograph":new[]{"Water tower","Bridge","Reservoir"}[LandmarkIndex];break;
                case 1:hint=Abs(progress-9-18*gate)<3.15f?(alternate?"Hold Space    Collect sample":"Hold Space    Deliver parcel"):"Follow the next island";break;
                case 2:if(help)hint="A    Left                  D    Right";break;
                case 3:
                    Box(cx-177,H-58,354,4,A(White,.48f));Box(cx-49,H-60,98,8,Blue);
                    Box(cx+168*Trolley-3,H-67,6,22,White);
                    hint=new[]{"Slide","Lift","Settle"}[Min(marks,2)]+"     /     Space";break;
                case 4:hint="Stored energy  "+CeilToInt(battery)+"%      Sunlight  "+RoundToInt(100*Sunlight)+"%";break;
                case 5:hint="Open road    "+(Road(marks)==0?"Left":"Right");break;
                case 6:hint="Water level    "+WaterLevel;break;
                case 7:hint=marks==6?"Teams returning":"Request    "+relief[Request];break;
                case 8:case 9:
                    hint=(chapter==8?char.ToUpper(bands[marks][0])+bands[marks].Substring(1)+" lighthouse":framesWanted[marks])+"      /      "+FrameHelp();break;
                case 10:hint=holdFor>0?"Ridge aligned":alternate?"1   Left pair     2   Right pair     3   Both ends":"Flip a tile with 1, 2 or 3";break;
                case 11:hint=alternate?"Match the black bars to a bay":"Bay "+(Bay+1)+"    /    "+bands[Bay]+" stripe";break;
            }
            if(chapter>=4&&chapter<=7){
                int n=chapter==5?2:3;
                for(int k=0;k<n;k++){
                    string cap=chapter==4?new[]{"ECO","NORMAL","HIGH"}[k]:chapter==5?(k==0?"LEFT":"RIGHT"):chapter==6?High(k)+" UNITS":busy[k]>0?"BUSY "+CeilToInt(busy[k])+"s":relief[k].ToUpperInvariant();
                    if(Flat((k+1)+"  "+cap,cx+(k-n*.5f)*188,H-36,178,choice==k)){Challenge(0,false,false,0,k);return;}
                    if(chapter>=6){
                        var p=Project(ChapterWorld.Station(k)+Vector3.up*1.16f);float x=p.x/S,y=p.y/S;
                        if(p.z>0&&y>99&&y<H-123){Box(x-35,y-15,70,30,Black(.61f));Tech(chapter==6?(k+1)+" / "+High(k):"0"+(k+1),x,y,Blue,1,16);}
                    }
                }
            }
            if(chapter==2&&notesOpen)StripChart(42,H-86);
            if(chapter==10||chapter==11)for(int k=0;k<3;k++){
                var p=Project(chapter==10?V((k-1)*1.034f,2.26f,.19f):V(3.4f*(k-1),3,8.85f));
                float w=Clamp(H*(chapter==10?.48f:1.48f)/Max(1,p.z),41,136);
                if(p.z>0&&Click(p.x/S-w,p.y/S-w,2*w,2*w)){Challenge(0,false,false,0,k);return;}
            }
            if(feedTime>.22f)hint=feedback;
            if(hint!=""){
                float y=H-(chapter>=3&&chapter<=7?91:43);
                Text(hint,cx+1,y+1,20,Black(.92f),true,1);
                Text(hint,cx,y,20,feedTime>.22f?Blue:White,true,1);
            }
            if(timeLeft<8)Tech(CeilToInt(timeLeft)+"s",W-43,H-44,Orange,2,17);
        }
        void ResultCard(){
            if(chapter==0||chapter==8||chapter==9){
                float left=W*.5f-600;
                Pic(shade,0,0,W,H,Black(.67f));Box(0,0,W,H,Black(.55f));
                Text(DisplayTitle,left,H*.5f-214,37,White,true);
                Tech(cleared?"CONTACT SHEET":"INCOMPLETE STUDY",left,H*.5f-161,Blue);
                for(int k=0;k<3;k++){
                    float a=left+k*405;
                    Box(a,H*.5f-121,390,244,Black(.74f));
                    if(portraits[k])Pic(portraits[k],a,H*.5f-121,390,244,Color.white);
                    Tech(chapter==0?new[]{"WATER TOWER","BRIDGE","RESERVOIR"}[k]:chapter==8?bands[k].ToUpperInvariant()+" LIGHTHOUSE":framesWanted[k].ToUpperInvariant(),a,H*.5f+151,White);
                }
                if(ActionButton(left,H*.5f+201,278,cleared?"NEXT CHAPTER":"RETRY")){Catalog(cleared?chapter+1:chapter,cleared?Lesson.Explore:Lesson.Challenge);return;}
                if(ActionButton(left+300,H*.5f+201,261,"CHAPTERS",false,"left"))Catalog(chapter);
                return;
            }
            Panel(674,422,out float x,out float y);x+=42;y+=53;
            Tech(active.product.ToUpperInvariant()+"    /    "+DisplayTitle.ToUpperInvariant(),x,y,Orange);
            Text(cleared?"Chapter complete":"Try another pass",x-2,y+70,42,White,true);
            Text(cleared?"Study complete":ActivityGoal,x,y+132,16,Blue);
            WrapText(cleared?active.idea:ActivityGuide,x,y+182,586,17,Gray,24);
            if(ActionButton(x,y+265,278,cleared?"NEXT CHAPTER":"RETRY")){if(cleared)Catalog(chapter+1);else Catalog(chapter,Lesson.Challenge);return;}
            if(ActionButton(x+296,y+265,289,"CHAPTERS",false,"left"))Catalog(chapter);
        }
    }
}
