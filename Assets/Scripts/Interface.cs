using UnityEngine;
using System;
using System.Collections.Generic;
using System.Linq;
using static UnityEngine.Mathf;
using static Dustfall.Geometry;

namespace Dustfall
{
    public partial class Game
    {
        static readonly Color White=Paint(0xf9f8f4),Gray=Paint(0xb9c0c4),Orange=Paint(0xff812f),Ink=Paint(0x111315),Blue=Paint(0x6ef3fc),Red=Paint(0xff6646);
        static Color A(Color c,float a){c.a=a;return c;}
        static Color Black(float a)=>A(Paint(0x090e11),a);
        Texture2D hero,shade,down,up,vignette,title,stroke;
        Font menu,mono;
        GUIStyle label,edit;
        float W,H,S,L;
        Run[] leaders;
        readonly string[] order={"Score","Damage","Eliminations"};
        void SetupGui()
        {
            hero=Resources.Load<Texture2D>("Dustfall");
            var installed=new HashSet<string>(Font.GetOSInstalledFontNames(),StringComparer.OrdinalIgnoreCase);
            var uiNames=new[]{"Helvetica Neue","Roboto","Noto Sans","Droid Sans","Arial"}.Where(installed.Contains).ToArray();
            var monoNames=new[]{"Menlo","Monaco","Roboto Mono","Droid Sans Mono","DejaVu Sans Mono","Roboto"}.Where(installed.Contains).ToArray();
            menu=uiNames.Length>0?Font.CreateDynamicFontFromOSFont(uiNames,32):Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            mono=monoNames.Length>0?Font.CreateDynamicFontFromOSFont(monoNames,24):Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label=new GUIStyle{clipping=TextClipping.Overflow,richText=false,wordWrap=false};
            edit=new GUIStyle{font=menu,alignment=TextAnchor.MiddleLeft,fontStyle=FontStyle.Bold,clipping=TextClipping.Clip,padding=new RectOffset(13,13,0,0)};
            edit.normal.textColor=edit.focused.textColor=White;
            shade=GradientTexture(512,1,(x,y)=>1-SmoothStep(0,1,x));
            down=GradientTexture(1,256,(x,y)=>y*y);
            up=GradientTexture(1,256,(x,y)=>(1-y)*(1-y));
            vignette=GradientTexture(256,160,(x,y)=>Clamp01(1.65f*Pow((x-.5f)*(x-.5f)+(y-.5f)*(y-.5f),1.39f)));
            title=TitleArt();
            stroke=GradientTexture(8,64,(x,y)=>1-SmoothStep(0,1,(Abs(y-.5f)-.145f)*4.8f));
        }
        Texture2D GradientTexture(int w,int h,Func<float,float,float> sample)
        {
            var t=new Texture2D(w,h,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            for(int j=0;j<h;j++)for(int i=0;i<w;i++)t.SetPixel(i,j,A(Color.white,sample(i/(float)Max(1,w-1),j/(float)Max(1,h-1))));
            t.Apply();return t;
        }
        // Chamfered display lettering, rasterized once at double resolution.
        Texture2D TitleArt()
        {
            string[] glyphs={
                "0,0 51,0 69,17 69,73 51,90 0,90|21,18 21,72 42,72 48,66 48,24 42,18",
                "0,0 21,0 21,66 27,72 42,72 48,66 48,0 69,0 69,75 54,90 15,90 0,75",
                "0,14 14,0 54,0 68,14 68,28 47,28 47,21 44,18 24,18 21,21 21,32 25,35 55,39 68,52 68,76 54,90 14,90 0,76 0,62 21,62 21,69 24,72 44,72 47,69 47,58 43,55 13,51 0,38",
                "0,0 69,0 69,19 45,19 45,90 24,90 24,19 0,19",
                "0,0 64,0 64,19 21,19 21,38 56,38 56,56 21,56 21,90 0,90",
                "0,90 24,0 54,0 79,90 57,90 53,73 26,73 22,90|30,56 48,56 39,20",
                "0,0 21,0 21,71 60,71 60,90 0,90",
                "0,0 21,0 21,71 60,71 60,90 0,90"
            };
            int[] offsets={0,77,154,229,305,363,447,514};
            var t=new Texture2D(585*3,90*3,TextureFormat.RGBA32,true);
            var pixels=new Color32[t.width*t.height];
            for(int i=0;i<pixels.Length;i++)pixels[i]=new Color32(255,255,255,0);
            for(int k=0;k<8;k++){
                var paths=glyphs[k].Split('|').Select(path=>path.Split(' ').Select(p=>{var xy=p.Split(',');return new Vector2(int.Parse(xy[0]),int.Parse(xy[1]));}).ToArray());
                foreach(var path in paths)for(int y=0;y<t.height;y++){
                    var hits=new List<float>();float f=(y+.5f)/3;
                    for(int j=0;j<path.Length;j++){
                        var a=path[j];var b=path[(j+1)%path.Length];
                        if((a.y>f)!=(b.y>f))hits.Add((offsets[k]+(90-f)*.095f+a.x+(b.x-a.x)*(f-a.y)/(b.y-a.y))*3);
                    }
                    hits.Sort();
                    for(int j=0;j+1<hits.Count;j+=2)for(int x=RoundToInt(hits[j]);x<RoundToInt(hits[j+1]);x++) {
                        int index=(t.height-1-y)*t.width+x;
                        pixels[index].a=(byte)(255-pixels[index].a);
                    }
                }
            }
            t.SetPixels32(pixels);t.Apply();t.wrapMode=TextureWrapMode.Clamp;return t;
        }
        void Pic(Texture t,float x,float y,float w,float h,Color c,ScaleMode mode=ScaleMode.StretchToFill)
        {
            if(Event.current.type!=EventType.Repaint||w<=0||h<=0)return;
            GUI.color=c;GUI.DrawTexture(new Rect(x,y,w,h),t,mode,true);GUI.color=Color.white;
        }
        void Box(float x,float y,float w,float h,Color c)=>Pic(Texture2D.whiteTexture,x,y,w,h,c);
        void Border(float x,float y,float w,float h,Color c,float t=1)
        {Box(x,y,w,t,c);Box(x,y+h-t,w,t,c);Box(x,y,t,h,c);Box(x+w-t,y,t,h,c);}
        void Line(float x,float y,float x1,float y1,float width,Color c){
            if(Event.current.type!=EventType.Repaint)return;
            var mat=GUI.matrix;
            GUI.matrix=mat*Matrix4x4.TRS(new Vector3(x,y,0),Quaternion.Euler(0,0,Atan2(y1-y,x1-x)*Rad2Deg),Vector3.one);
            Pic(stroke,-.36f,-width,Sqrt((x1-x)*(x1-x)+(y1-y)*(y1-y))+.72f,width*2,c);
            GUI.matrix=mat;
        }
        void Text(string t,float x,float y,int size,Color c,bool bold=false,int align=0,bool tech=false)
        {
            if(Event.current.type!=EventType.Repaint)return;
            label.font=tech?mono:menu;label.fontSize=size;label.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
            label.alignment=align==1?TextAnchor.MiddleCenter:align==2?TextAnchor.MiddleRight:TextAnchor.MiddleLeft;
            label.normal.textColor=c;
            GUI.Label(new Rect(x-500*align,y-size,1000,size*2),t,label);
        }
        void Tech(string s,float x,float y,Color c,int a=0,int size=14)=>Text(s,x,y,size,c,false,a,true);
        void Icon(string name,float x,float y,float size,Color c,float weight=1.85f)
        {
            float sc=size/24;
            void P(params float[] p){for(int i=2;i<p.Length;i+=2)Line(x+(p[i-2]-12)*sc,y+(p[i-1]-12)*sc,x+(p[i]-12)*sc,y+(p[i+1]-12)*sc,weight*sc,c);}
            void Circle(float a,float b,float r){for(int j=0;j<20;j++)P(a+r*Cos(j*PI/10),b+r*Sin(j*PI/10),a+r*Cos((j+1)*PI/10),b+r*Sin((j+1)*PI/10));}
            switch(name){
                case "brand":P(1,22,12,2,23,22);P(9,22,12,16,15,22);break;
                case "audio":case "mute":P(2,9,6,9,11,5,11,19,6,15,2,15,2,9);
                    if(name=="audio"){P(15,8,17,10,17,14,15,16);P(18,4,21,8,22,12,21,16,18,20);}
                    else{P(15,9,22,16);P(22,9,15,16);}break;
                case "expand":P(3,9,3,3,9,3);P(15,3,21,3,21,9);P(21,15,21,21,15,21);P(9,21,3,21,3,15);break;
                case "user":Circle(12,7,4);P(4,21,4,19,6,16,10,15,14,15,18,16,20,19,20,21);break;
                case "power":P(12,1,12,11);P(7,5,4,8,3,13,5,18,9,21,15,21,19,18,21,13,20,8,17,5);break;
                case "cross":P(5,5,19,19);P(5,19,19,5);break;
                case "plane":P(2,17,2,14,9,9,11,3,12,2,13,3,15,9,22,14,22,17,14,15,14,18,16,21,8,21,10,18,10,15,2,17);break;
                case "cup":P(6,3,18,3,17,11,15,14,12,15,9,14,7,11,6,3);P(6,5,2,5,3,10,7,11);P(18,5,22,5,21,10,17,11);P(12,15,12,21);P(6,21,18,21);break;
                case "controls":P(1,5,23,5,23,19,1,19,1,5);P(7,15.5f,17,15.5f);for(int i=5;i<=19;i+=4){P(i,9,i+2,9);P(i,12,i+2,12);}break;
                case "right":P(9,5,16,12,9,19);break;
                case "left":P(15,5,8,12,15,19);break;
                case "arrow":P(2,12,21,12);P(13,4,21,12,13,20);break;
                case "edit":P(4,16,16,4,20,8,8,20,3,21,4,16);P(13,7,17,11);break;
                case "view":P(1,12,6,6,12,4,18,6,23,12,18,18,12,20,6,18,1,12);Circle(12,12,3.5f);break;
                case "pause":P(8,4,8,20);P(16,4,16,20);break;
            }
        }
        void Stripes(float x,float y,float k=1){
            for(int j=0;j<3;j++)Line(x+j*8*k,y+7*k,x+(6+j*8)*k,y-7*k,4*k,Orange);
        }
        bool Hover(float x,float y,float w,float h)=>new Rect(x,y,w,h).Contains(Event.current.mousePosition);
        bool Click(float x,float y,float w,float h){
            var ev=Event.current;
            if(ev.type!=EventType.MouseDown||ev.button!=0||!Hover(x,y,w,h))return false;
            ev.Use();fx.Play(3,.27f);return true;
        }
        bool ActionButton(float x,float y,float w,string caption,bool primary=true,string icon="arrow",float h=62)
        {
            bool over=Hover(x,y,w,h);
            Color fg=primary?Ink:White;
            Box(x,y,w,h,primary?(over?Paint(0xffa15c):Orange):(over?A(White,.2f):A(White,.072f)));
            if(!primary)Border(x,y,w,h,A(White,over?.81f:.3f));
            Text(caption,x+23,y+h*.5f,18,fg,true);
            if(icon!="") Icon(icon,x+w-34,y+h*.5f,23,fg,2.1f);
            return Click(x,y,w,h);
        }
        bool Tool(string name,float x,float y)
        {
            bool hot=Hover(x-21,y-21,42,42);
            Icon(name,x,y,22,hot?Orange:White);
            return Click(x-21,y-21,42,42);
        }
        void RefreshBoard(){leaders=book.Ranked(rankBy);}
        void Sound(){book.silent=!book.silent;AudioListener.volume=book.silent?0:.82f;Save();}
        void ToggleWindow(){Screen.fullScreenMode=Screen.fullScreen?FullScreenMode.Windowed:FullScreenMode.FullScreenWindow;}
        void Back()
        {
            if(showing){EndTour(false);return;}if(indexOpen){indexOpen=false;return;}
            if(Academy){LessonBack();return;}
            if(Playing){Show(ScreenId.Pause);return;}
            if(page==ScreenId.Pause){Show(ScreenId.Flight);return;}
            if(page==ScreenId.Home){Catalog(chapter);return;}
            if(page==ScreenId.Guide&&previous==ScreenId.Pause){Show(ScreenId.Pause);return;}
            if(page==ScreenId.Board&&previous==ScreenId.Debrief){Show(ScreenId.Debrief);return;}
            Home();
        }
        void Home(){ClearUnits();Show(ScreenId.Home);}
        void AskName(bool start){editName=book.pilot;startAfterName=start;focus=true;Show(ScreenId.Pilot);}
        void Confirm()
        {
            switch(page){
                case ScreenId.Home:if(book.pilot.Length==0)AskName(true);else Launch();break;
                case ScreenId.Pilot:
                    if(string.IsNullOrWhiteSpace(editName))return;
                    book.pilot=editName.Trim();Save();if(startAfterName)Launch();else Home();break;
                case ScreenId.Hangar:book.frame=preview;Save();Home();break;
                case ScreenId.Pause:Show(ScreenId.Flight);break;
                case ScreenId.Debrief:if(run.win&&run.overtime==0)Overtime();else Launch();break;
                case ScreenId.Guide:case ScreenId.Board:Back();break;
            }
        }
        void OnGUI()
        {
            if(littoralActive||!hero)return;
            S=Min(Screen.width/1440f,Screen.height/850f);
            W=Screen.width/S;H=Screen.height/S;L=W*.052f;
            GUI.matrix=Matrix4x4.Scale(new Vector3(S,S,1));
            if(Academy){DrawAcademy();return;}
            if(!InField&&page!=ScreenId.Hangar){
                Pic(hero,0,0,W,H,Color.white,ScaleMode.ScaleAndCrop);
                Pic(shade,0,0,W*.64f,H,Black(.84f));
                Pic(down,0,0,W,H*.32f,Black(.68f));
                Pic(up,0,H*.55f,W,H*.45f,Black(.98f));
                Pic(vignette,0,0,W,H,Black(.52f));
            }
            switch(page){
                case ScreenId.Home:MainMenu();break;
                case ScreenId.Hangar:Hangar();break;
                case ScreenId.Pilot:Callsign();break;
                case ScreenId.Guide:Guide();break;
                case ScreenId.Board:Board();break;
                case ScreenId.Flight:Hud();break;
                case ScreenId.Pause:Pause();break;
                case ScreenId.Debrief:Debrief();break;
            }
            if(saveError)Tech("SAVE FAILED   /   Check disk access",W*.5f,H-19,Red,1);
        }
        void Brand()
        {
            Icon("brand",L+17,59,34,White,2.54f);
            Text("A N D U R I L",L+52,60,21,White,true);
        }
        void MainMenu()
        {
            Brand();
            if(Flat("PRODUCT EXPLORER",L+231,59,211)){Catalog(chapter);return;}
            float right=W-L,mid=H*.439f,baseLine=H-78;
            float prof=right-173;
            if(Click(prof-248,36,252,45)){AskName(false);return;}
            var col=Hover(prof-248,36,252,45)?Orange:White;
            Icon("edit",prof-5,59,16,col);
            Text(book.pilot.Length==0?"Set callsign":book.pilot,prof-25,59,18,col,true,2);
            Box(right-147,46,1,26,A(White,.39f));
            if(Tool(book.silent?"mute":"audio",right-110,59))Sound();
            if(Tool("expand",right-60,59))ToggleWindow();
            if(Tool("power",right-10,59))Application.Quit();
            Stripes(L+4,mid-121,1.12f);
            Text("O P E R A T I O N",L+47,mid-121,16,Orange,true);
            Pic(title,L,mid-83,514,79,White);
            Text("Defend Red Basin outpost against four waves",L+3,mid+42,22,White);
            Text("of Ashen Combine armor.",L+3,mid+74,22,White);
            if(ActionButton(L+2,mid+127,304,"LAUNCH MISSION",true,"arrow",68)){Confirm();return;}
            Box(L,baseLine-47,W-2*L,1,A(White,.26f));
            string[] names={"Hangar","Leaderboard","Controls"};
            string[] icons={"plane","cup","controls"};
            float[] starts={0,179,409,598};
            for(int k=0;k<3;k++){
                float x=L+starts[k],w=starts[k+1]-starts[k]-34;
                if(k!=0)Box(x-32,baseLine-14,1,28,A(White,.31f));
                bool over=Hover(x-10,baseLine-31,w,62);
                Icon(icons[k],x+14,baseLine,26,over?Orange:White);
                Text(names[k],x+42,baseLine,20,over?Orange:White,true);
                if(Click(x-10,baseLine-31,w,62)){previous=ScreenId.Home;Show(k==0?ScreenId.Hangar:k==1?ScreenId.Board:ScreenId.Guide);return;}
            }
            Tech("ACTIVE CRAFT",right-145,baseLine,Gray,2,14);
            Box(right-123,baseLine-7,4,14,Paint(Fleet.Trim[Id]));
            Text(Fleet.Names[Id].ToUpperInvariant(),right,baseLine,18,White,true,2);
            if(Click(right-275,baseLine-30,275,60))Show(ScreenId.Hangar);
        }
        void Header(string section)
        {
            Brand();
            Box(L+218,44,1,30,A(White,.32f));Tech(section,L+245,60,Gray);
            bool over=Hover(W-L-115,32,121,53);
            Text("BACK",W-L-43,59,16,over?Orange:White,true,2);
            Icon("cross",W-L-13,59,25,over?Orange:White);
            if(Click(W-L-115,32,121,53))Back();
        }
        void Hangar()
        {
            Pic(shade,0,0,W*.54f,H,Black(.91f));
            Pic(up,0,H*.67f,W,H*.33f,Black(.89f));
            Header("HANGAR");
            float y=H*.5f-227;
            Stripes(L+3,y);Tech("CRAFT   "+(preview+1).ToString("00")+" / 22",L+43,y,Orange);
            Text(Fleet.Names[preview].ToUpperInvariant(),L-2,y+62,54,White,true);
            Box(L,y+118,340,1,A(White,.24f));
            string[] labels={"Hull","Speed","Pulse damage","Recharge"};
            string[] values={Fleet.Health(preview).ToString(),RoundToInt(Fleet.Speed(preview)).ToString(),Fleet.Damage(preview).ToString(),Fleet.Cooldown(preview)+" s"};
            for(int k=0;k<4;k++){
                Text(labels[k],L,y+153+k*38,18,Gray);
                Tech(values[k],L+340,y+153+k*38,White,2,18);
            }
            Box(L,y+301,340,1,A(White,.24f));
            Text(Fleet.Power[preview%4],L,y+344,26,Paint(Fleet.Trim[preview]),true);
            Text(Fleet.Description[preview%4],L,y+385,17,White);
            if(ActionButton(L,y+440,338,Id==preview?"EQUIPPED":"EQUIP CRAFT"))Confirm();
            float c=W*.649f,b=H-113;
            if(ActionButton(c-151,b-28,57,"",false,"left",56))Select(-1);
            if(ActionButton(c+94,b-28,57,"",false,"right",56))Select(1);
            Tech((preview+1).ToString("00")+"  /  22",c,b,White,1,18);
            Tech("DRAG TO ROTATE",c,b+57,Gray,1,13);
        }
        void Panel(float w,float h,out float x,out float y)
        {
            Box(0,0,W,H,Black(.67f));x=(W-w)*.5f;y=(H-h)*.5f;
            Box(x,y,w,h,Black(.966f));Border(x,y,w,h,A(White,.23f));
            Box(x,y,75,4,Orange);
        }
        void Callsign()
        {
            Panel(570,407,out float x,out float y);
            if(Tool("cross",x+526,y+43)){Back();return;}
            Tech("PILOT PROFILE",x+43,y+53,Orange);
            Text("Enter callsign",x+40,y+113,42,White,true);
            Text("Use this name on the local leaderboard.",x+43,y+162,19,Gray);
            var r=new Rect(x+43,y+202,484,61);
            Box(r.x,r.y,r.width,r.height,A(White,.085f));Border(r.x,r.y,r.width,r.height,A(White,.42f));
            edit.fontSize=23;GUI.skin.settings.cursorColor=Orange;
            GUI.SetNextControlName("pilot");
            editName=Records.Clean(GUI.TextField(r,editName,14,edit));
            if(focus){GUI.FocusControl("pilot");if(Event.current.type==EventType.Repaint)focus=false;}
            if(editName.Length==0)Text("Callsign",r.x+17,r.y+30,21,A(Gray,.74f));
            if(ActionButton(r.x,y+305,r.width,startAfterName?"LAUNCH MISSION":"SAVE CALLSIGN")&&!string.IsNullOrWhiteSpace(editName))Confirm();
            if(string.IsNullOrWhiteSpace(editName))Box(r.x,y+305,r.width,62,Black(.48f));
        }
    }
}
