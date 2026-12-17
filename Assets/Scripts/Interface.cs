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
            var uiNames=new[]{"SF Pro Display","SF Pro Text","Helvetica Neue","Avenir Next","Roboto","Noto Sans","Droid Sans","Arial"}.Where(installed.Contains).ToArray();
            var monoNames=new[]{"SF Mono","Menlo","Monaco","Courier New","Roboto Mono","Droid Sans Mono","DejaVu Sans Mono","Roboto"}.Where(installed.Contains).ToArray();
            menu=uiNames.Length>0?Font.CreateDynamicFontFromOSFont(uiNames,32):Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            mono=monoNames.Length>0?Font.CreateDynamicFontFromOSFont(monoNames,24):Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if(!menu)menu=Resources.GetBuiltinResource<Font>("Arial.ttf");
            if(!mono)mono=menu;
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
        // Chamfered display lettering, rasterized once at triple resolution.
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
        bool Hover(float x,float y,float w,float h){
            if(TouchUI&&Input.touchCount==0)return false;
            return new Rect(x,y,w,h).Contains(Event.current.mousePosition);
        }
        bool Click(float x,float y,float w,float h){
            var ev=Event.current;
            if(ev.type!=EventType.MouseDown||ev.button!=0||!new Rect(x,y,w,h).Contains(ev.mousePosition))return false;
            ev.Use();fx.Play(3,.27f);return true;
        }
        bool ActionButton(float x,float y,float w,string caption,bool primary=true,string icon="arrow",float h=62,bool focused=false)
        {
            bool over=Hover(x,y,w,h)||focused;
            bool dimPrimary=primary&&PadUI&&!focused;
            Color fg=focused?Ink:primary?(dimPrimary?White:Ink):White;
            if(focused)Box(x,y,w,h,Orange);
            else if(dimPrimary)Box(x,y,w,h,A(Orange,over?.34f:.16f));
            else Box(x,y,w,h,primary?(over?Paint(0xffa15c):Orange):(over?A(White,.2f):A(White,.072f)));
            if(focused){
                FocusRing(x,y,w,h);
                Box(x,y,6,h,White);
            }else if(dimPrimary){
                Border(x,y,w,h,A(Orange,over?.9f:.6f),2);
            }else if(!primary){
                Border(x,y,w,h,A(White,over?.81f:.3f));
            }
            Text(caption,x+23,y+h*.5f,IsPhone?16:18,fg,true);
            if(icon!="") Icon(icon,x+w-34,y+h*.5f,IsPhone?20:23,fg,2.1f);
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
        void ToggleWindow(){if(CanToggleWindow)Screen.fullScreenMode=Screen.fullScreen?FullScreenMode.Windowed:FullScreenMode.FullScreenWindow;}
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
        void AskName(bool start){
            editName=book.pilot;
            if(string.IsNullOrWhiteSpace(editName)&&(IsTV||IsPhone))editName=PresetCallsigns[0];
            startAfterName=start;focus=true;kbRow=0;kbCol=0;
            Show(ScreenId.Pilot);
        }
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
            if(!hero)return;
            UpdateLayout();
            var prevMat=GUI.matrix;
            GUI.matrix=Matrix4x4.TRS(new Vector3(uiSafeX,uiSafeTop,0f),Quaternion.identity,new Vector3(S,S,1f));
            try{
                if(Academy){DrawAcademy();return;}
                if(!InField&&page!=ScreenId.Hangar){
                    Pic(hero,uiFullX,uiFullY,uiFullW,uiFullH,Color.white,ScaleMode.ScaleAndCrop);
                    Pic(shade,uiFullX,uiFullY,uiFullW*.64f,uiFullH,Black(.84f));
                    Pic(down,uiFullX,uiFullY,uiFullW,uiFullH*.32f,Black(.68f));
                    Pic(up,uiFullX,uiFullY+uiFullH*.55f,uiFullW,uiFullH*.45f,Black(.98f));
                    Pic(vignette,uiFullX,uiFullY,uiFullW,uiFullH,Black(.52f));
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
            }finally{
                GUI.matrix=prevMat;
            }
        }
        void Brand()
        {
            Icon("brand",L+17,IsPhone?38:59,IsPhone?28:34,White,2.54f);
            Text("A N D U R I L",L+(IsPhone?44:52),IsPhone?39:60,IsPhone?18:21,White,true);
        }
        void MainMenu()
        {
            Brand();
            float topY=IsPhone?38f:59f;
            float expX=L+(IsPhone?190f:231f);
            bool expFocus=PadUI&&homeFocus==5;
            if(Flat(PadUI?PadTag(PadEast,"  ")+"PRODUCT EXPLORER":"PRODUCT EXPLORER",expX,topY,PadUI?236:211,expFocus)){Catalog(chapter);return;}

            float right=W-L,mid=H*(IsPhone?.42f:.439f),baseLine=H-(IsPhone?58f:78f);
            float toolRight=right-10f;
            if(CanQuit){if(Tool("power",toolRight,topY))Application.Quit();toolRight-=50f;}
            if(CanToggleWindow){if(Tool("expand",toolRight,topY))ToggleWindow();toolRight-=50f;}
            if(Tool(book.silent?"mute":"audio",toolRight,topY))Sound();
            float prof=toolRight-38f;
            Box(prof+12,topY-13,1,26,A(White,.39f));

            bool profFocus=PadUI&&homeFocus==4;
            if(profFocus){Box(prof-248,topY-22,252,44,Orange);FocusRing(prof-248,topY-22,252,44);}
            if(Click(prof-248,topY-22,252,44)){AskName(false);return;}
            var col=profFocus?Ink:Hover(prof-248,topY-22,252,44)?Orange:White;
            Icon("edit",prof-5,topY,16,col);
            Text(book.pilot.Length==0?"Set callsign":book.pilot,prof-25,topY,IsPhone?16:18,col,true,2);

            Stripes(L+4,mid-(IsPhone?96:121),IsPhone?.95f:1.12f);
            Text("O P E R A T I O N",L+47,mid-(IsPhone?96:121),IsPhone?14:16,Orange,true);
            Pic(title,L,mid-(IsPhone?68:83),IsPhone?390:514,IsPhone?60:79,White);
            Text("Defend Red Basin outpost against four waves",L+3,mid+(IsPhone?26:42),IsPhone?18:22,White);
            Text("of Ashen Combine armor.",L+3,mid+(IsPhone?52:74),IsPhone?18:22,White);
            if(ActionButton(L+2,mid+(IsPhone?88:127),IsPhone?280:320,PadUI?PadTag(PadSouth)+"LAUNCH MISSION":"LAUNCH MISSION",true,"arrow",IsPhone?56:68,PadUI&&homeFocus==0)){Confirm();return;}

            Box(L,baseLine-(IsPhone?36:47),W-2*L,1,A(White,.26f));
            string[] names=PadUI?new[]{PadTag(PadWest,"  ")+"Hangar",PadTag(PadNorth,"  ")+"Leaderboard",PadTag(PadStart,"  ")+"Controls"}:new[]{"Hangar","Leaderboard","Controls"};
            string[] icons={"plane","cup","controls"};
            float[] starts=IsPhone?new[]{0f,155f,355f,515f}:PadUI?new[]{0f,210f,465f,720f}:new[]{0f,179f,409f,598f};
            for(int k=0;k<3;k++){
                float x=L+starts[k],w=starts[k+1]-starts[k]-24;
                if(k!=0)Box(x-22,baseLine-14,1,28,A(White,.31f));
                bool focusedItem=PadUI&&homeFocus==k+1;
                bool over=Hover(x-10,baseLine-28,w,56)||focusedItem;
                if(focusedItem){Box(x-10,baseLine-26,w,52,Orange);FocusRing(x-10,baseLine-26,w,52);}
                Icon(icons[k],x+14,baseLine,IsPhone?22:26,focusedItem?Ink:over?Orange:White);
                Text(names[k],x+40,baseLine,IsPhone?18:20,focusedItem?Ink:over?Orange:White,true);
                if(Click(x-10,baseLine-28,w,56)){previous=ScreenId.Home;Show(k==0?ScreenId.Hangar:k==1?ScreenId.Board:ScreenId.Guide);return;}
            }
            Tech("ACTIVE CRAFT",right-145,baseLine,Gray,2,13);
            Box(right-123,baseLine-7,4,14,Paint(Fleet.Trim[Id]));
            Text(Fleet.Names[Id].ToUpperInvariant(),right,baseLine,IsPhone?16:18,White,true,2);
            if(Click(right-275,baseLine-28,275,56))Show(ScreenId.Hangar);
        }
        void Header(string section)
        {
            Brand();
            float topY=IsPhone?38f:59f;
            Box(L+(IsPhone?186:218),topY-15,1,30,A(White,.32f));Tech(section,L+(IsPhone?204:245),topY,Gray);
            bool over=Hover(W-L-135,topY-24,140,48);
            Text(PadUI?PadTag(PadEast,"  ")+"BACK":"BACK",W-L-43,topY,16,over?Orange:White,true,2);
            Icon("cross",W-L-13,topY,IsPhone?21:25,over?Orange:White);
            if(Click(W-L-135,topY-24,140,48))Back();
        }
        void Hangar()
        {
            Pic(shade,uiFullX,uiFullY,uiFullW*.54f,uiFullH,Black(.91f));
            Pic(up,uiFullX,uiFullY+uiFullH*.67f,uiFullW,uiFullH*.33f,Black(.89f));
            Header("HANGAR");
            float y=IsPhone?88f:H*.5f-227;
            float rowStep=IsPhone?30f:38f;
            Stripes(L+3,y);Tech("CRAFT   "+(preview+1).ToString("00")+" / 22",L+43,y,Orange);
            Text(Fleet.Names[preview].ToUpperInvariant(),L-2,y+(IsPhone?44:62),IsPhone?38:54,White,true);
            float div1=y+(IsPhone?82:118);
            Box(L,div1,340,1,A(White,.24f));
            string[] labels={"Hull","Speed","Pulse damage","Recharge"};
            string[] values={Fleet.Health(preview).ToString(),RoundToInt(Fleet.Speed(preview)).ToString(),Fleet.Damage(preview).ToString(),Fleet.Cooldown(preview)+" s"};
            for(int k=0;k<4;k++){
                Text(labels[k],L,div1+26+k*rowStep,IsPhone?16:18,Gray);
                Tech(values[k],L+340,div1+26+k*rowStep,White,2,IsPhone?16:18);
            }
            float div2=div1+34+4*rowStep;
            Box(L,div2,340,1,A(White,.24f));
            Text(Fleet.Power[preview%4],L,div2+(IsPhone?30:43),IsPhone?22:26,Paint(Fleet.Trim[preview]),true);
            WrapText(Fleet.Description[preview%4],L,div2+(IsPhone?60:84),345,IsPhone?15:17,White,22);
            float eqY=IsPhone?H-74:y+440;
            if(ActionButton(L,eqY,338,Id==preview?(PadUI?PadTag(PadSouth)+"EQUIPPED":"EQUIPPED"):(PadUI?PadTag(PadSouth)+"EQUIP CRAFT":"EQUIP CRAFT"),true,"arrow",IsPhone?54:62,PadUI))Confirm();

            float c=W*(IsPhone?.69f:.649f),b=H-(IsPhone?68:113);
            if(ActionButton(c-151,b-28,57,"",false,"left",56))Select(-1);
            if(ActionButton(c+94,b-28,57,"",false,"right",56))Select(1);
            Tech((preview+1).ToString("00")+"  /  22",c,b,White,1,18);
            Tech(PadUI?(PadIsRemote?"SWIPE: ROTATE":PadL1+" / "+PadR1+": BROWSE   ·   R-STICK: ROTATE"):"DRAG TO ROTATE",c,b+(IsPhone?44:57),Gray,1,13);
        }
        void Panel(float w,float h,out float x,out float y)
        {
            FullBox(Black(.67f));x=(W-w)*.5f;y=(H-h)*.5f;
            Box(x,y,w,h,Black(.966f));Border(x,y,w,h,A(White,.23f));
            Box(x,y,75,4,Orange);
        }
        void Callsign()
        {
            if(PadUI||IsTV){CallsignConsole();return;}
            if(IsPhone&&!qa&&!filming){CallsignPhone();return;}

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
        void CallsignConsole()
        {
            float pw=700f,ph=560f;
            Panel(pw,ph,out float x,out float y);
            Tech("PILOT PROFILE  ·  "+PadName,x+36,y+38,Orange,0,14);
            Text("Enter callsign",x+36,y+78,34,White,true);

            var fieldR=new Rect(x+36,y+112,pw-72,56);
            Box(fieldR.x,fieldR.y,fieldR.width,fieldR.height,A(White,.09f));
            Border(fieldR.x,fieldR.y,fieldR.width,fieldR.height,Orange,2);
            Text(editName.Length==0?"SELECT LETTERS BELOW":editName+(Time.unscaledTime%1f<.5f?"_":""),fieldR.x+18,fieldR.y+28,26,White,true);

            float gx=x+36,gy=y+186,cellW=74f,cellH=48f,gap=6f;
            for(int r=0;r<KbRows.Length;r++){
                string row=KbRows[r];
                for(int c=0;c<row.Length;c++){
                    float cx=gx+c*(cellW+gap),cy=gy+r*(cellH+gap);
                    bool sel=kbRow==r&&kbCol==c;
                    Box(cx,cy,cellW,cellH,sel?Orange:A(White,.08f));
                    Border(cx,cy,cellW,cellH,sel?White:A(White,.2f),sel?2:1);
                    string ch=row[c]==' '?"SPC":row[c].ToString();
                    Tech(ch,cx+cellW*.5f,cy+cellH*.5f,sel?Ink:White,1,18);
                    if(Click(cx,cy,cellW,cellH)){
                        kbRow=r;kbCol=c;
                        if(editName.Length<14)editName=Records.Clean(editName+row[c]);
                    }
                }
            }

            float actY=gy+5*(cellH+gap)+8;
            float bw=(pw-72-20)/3f;
            if(ActionButton(gx,actY,bw,PadTag(PadNorth,"  ")+"PRESET",false,"",52,kbRow==5&&kbCol==0))editName=PresetCallsigns[presetIndex++%PresetCallsigns.Length];
            if(ActionButton(gx+bw+10,actY,bw,PadTag(PadWest,"  ")+"DELETE",false,"",52,kbRow==5&&kbCol==1)&&editName.Length>0)editName=editName.Substring(0,editName.Length-1);
            if(ActionButton(gx+2*(bw+10),actY,bw,PadTag(PadSouth,"  ")+(startAfterName?"LAUNCH":"SAVE"),true,"arrow",52,kbRow==5&&kbCol==2)&&!string.IsNullOrWhiteSpace(editName))Confirm();

            Tech((PadIsRemote?"SWIPE: MOVE   ·   CLICK: TYPE   ·   PLAY/PAUSE: DONE   ·   MENU: CANCEL":"D-PAD: MOVE   ·   "+PadSouth+": TYPE   ·   "+PadWest+": DELETE   ·   "+PadNorth+": PRESET   ·   "+PadStart+": DONE   ·   "+PadEast+": CANCEL"),x+pw*.5f,y+ph-18,Gray,1,12);
        }
        void CallsignPhone()
        {
            float pw=Min(660f,W-48f),ph=Min(430f,H-44f);
            Panel(pw,ph,out float x,out float y);
            if(Tool("cross",x+pw-36,y+34)){Back();return;}
            Tech("PILOT PROFILE",x+32,y+36,Orange,0,14);
            Text("Enter callsign",x+32,y+76,32,White,true);

            var r=new Rect(x+32,y+114,pw-64,56);
            Box(r.x,r.y,r.width,r.height,A(White,.10f));Border(r.x,r.y,r.width,r.height,Orange,2);
            Text(editName.Length==0?"Tap to type callsign...":editName,r.x+16,r.y+28,22,editName.Length==0?Gray:White,true);
            Tech("TAP TO EDIT",r.xMax-14,r.y+28,Blue,2,12);
            if(Click(r.x,r.y,r.width,r.height))
                mobileKeyboard=TouchScreenKeyboard.Open(editName,TouchScreenKeyboardType.ASCIICapable,false,false,false,false,"Callsign",14);

            Tech("QUICK CALLSIGNS",x+32,y+194,Gray,0,13);
            float chipW=(pw-64-20)/3f;
            for(int i=0;i<PresetCallsigns.Length;i++){
                float cx=x+32+(i%3)*(chipW+10),cy=y+212+(i/3)*48;
                if(Flat(PresetCallsigns[i],cx,cy+21,chipW,string.Equals(editName,PresetCallsigns[i],StringComparison.OrdinalIgnoreCase)))
                    editName=PresetCallsigns[i];
            }

            if(ActionButton(x+32,y+ph-74,pw-64,startAfterName?"LAUNCH MISSION":"SAVE CALLSIGN",true,"arrow",54)&&!string.IsNullOrWhiteSpace(editName))Confirm();
        }
    }
}
