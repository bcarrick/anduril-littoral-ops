using UnityEngine;
using System;
using static UnityEngine.Mathf;
using static Dustfall.Geometry;
namespace Dustfall
{
    public partial class Game
    {
        const float TourLength=210f;
        bool showing,captioned,tourHold;
        AudioSource narrator;
        float tourTime,tipTimer;
        int sequence=-1;
        string[] spoken;
        static float CueTime(int index)=>index==0?0:9+(index-1)*16;
        static int CueIndex(float time)=>time<9?0:Min(13,1+FloorToInt((time-9)/16));
        static float CueLength(int index)=>index==0||index==13?9:16;
        readonly string[] anglesOfStudy={
            "A change of perspective","Vertical flight and cruise","Reading the seabed","Motion relative to the pier",
            "A day of solar power","A mobile workspace","Elevation and rising water","Coordinating relief teams",
            "A moving viewpoint","Three views of one form","Modular computing concept","A fictional sorting line"
        };
        void StartTour(int at=0){
            alternate=false;indexOpen=false;
            if(narrator==null){
                narrator=gameObject.AddComponent<AudioSource>();
                narrator.playOnAwake=false;narrator.loop=false;narrator.spatialBlend=0;
                narrator.clip=Resources.Load<AudioClip>("AtlasNarration");
                spoken=Resources.Load<TextAsset>("TourLines").text.Trim().Split('\n');
            }
            showing=true;tourHold=false;sequence=-1;tipTimer=3.5f;
            JumpTour(at);
            SyncTvOSRemote();
        }
        void JumpTour(int index){
            tourTime=CueTime(Clamp(index,0,13));sequence=-1;
            PlaceTour(tourTime,0);
            if(!qa&&narrator.clip){
                narrator.Stop();narrator.time=tourTime;
                narrator.Play();if(tourHold)narrator.Pause();
            }
        }
        void EndTour(bool explore){
            showing=tourHold=false;
            if(narrator)narrator.Stop();
            Cursor.visible=!IsTV;
            SyncTvOSRemote();
            if(!explore){Catalog(sequence==13?0:chapter);return;}
            lesson=Lesson.Explore;stopped=true;introFade=4;hideInfo=false;
            fx.Ambience(chapter);Pose(0);
        }
        void HoldTour(){
            tourHold=!tourHold;
            if(!qa){if(tourHold)narrator.Pause();else narrator.UnPause();}
        }
        void StepTour(float dt){
            if(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter)||gpConfirm){EndTour(true);return;}
            if(Input.GetKeyDown(KeyCode.P)||Input.GetKeyDown(KeyCode.Space)||gpSquare){HoldTour();tipTimer=3.2f;}
            if(Input.GetKeyDown(KeyCode.K)||gpTriangle){captioned=!captioned;tipTimer=3.2f;}
            if(Input.GetKeyDown(KeyCode.RightArrow)||gpR1||navX>0){tipTimer=3.2f;if(sequence>=13)EndTour(false);else JumpTour(sequence+1);return;}
            if(Input.GetKeyDown(KeyCode.LeftArrow)||gpL1||navX<0){tipTimer=3.2f;JumpTour(sequence-1);return;}
            tipTimer=Max(0,tipTimer-dt);
            if(padAnyAction)tipTimer=Max(tipTimer,3f);
            if(Input.touchCount==1&&Input.GetTouch(0).phase==TouchPhase.Began){
                if(TouchPosToUi(Input.GetTouch(0).position).y>84)tipTimer=tipTimer>0?0:3.5f;
            }
            if(Input.touchCount==0&&(pointer-lastPointer).sqrMagnitude>4){tipTimer=3;lastPointer=pointer;}
            Cursor.visible=!IsTV&&(tourHold||tipTimer>0);
            if(tourHold)return;
            float now=narrator.isPlaying?narrator.time:tourTime+dt;
            if(now>=TourLength-.008f){EndTour(false);return;}
            PlaceTour(now,Max(0,now-tourTime));
        }
        void PlaceTour(float time,float dt){
            tourTime=time;int section=CueIndex(time);
            float t=time-CueTime(section),u=t/CueLength(section);
            bool alternateShot=section>=1&&section<=12&&t>=8;
            if(section!=sequence||alternateShot!=alternate){
                sequence=section;
                Catalog(section==0?0:section==13?7:section-1,Lesson.Explore);
                if(alternateShot!=alternate)ChangeActivity();
                fx.Ambience(-1);Cursor.visible=false;
                introFade=0;hideInfo=true;
            }
            float ease=SmoothStep(0,1,u);
            float swell=Sin(PI*u);
            story=1+u*21.8f;
            if(section==0){story=1+.62f*t;angle=story*15+5+t*2;distance=9.8f-2.15f*ease;elev=10+7*ease;}
            else if(section==13){story=4+t;angle=15-t*3;elev=39+23*ease;distance=27+8*ease;}
            else switch(chapter){
                case 0:story=.35f+t*.98f;angle=(alternate?-1:1)*(story*15+22+27*swell);distance=8.2f+17*ease;elev=12+55*ease;break;
                case 1:story=1.6f+(t%8)*1.42f;angle=(alternate?180:0)+56-32*Sin(.32f*t);elev=13+14*ease;distance=16.3f+1.3f*swell;break;
                case 2:angle=alternate?31-2.9f*(t-8):81-4.3f*t;elev=9+47*ease;distance=9.6f+3*ease;break;
                case 3:angle=-137+64*ease;elev=12+10*swell;distance=24-4*swell;break;
                case 4:story=alternate?6.8f+1.59f*(t-8):1.6f+t*.93f;angle=103+69*ease;elev=16+11*swell;distance=22-3*swell;break;
                case 5:story=.4f+t*.87f;angle=alternate?10+15*Cos(t*.41f):148+4*t;elev=16+12*ease;distance=11.35f-1.31f*swell;break;
                case 6:story=.25f+(t%8)*1.43f;angle=-38+58*ease;elev=56-31*ease;distance=32-2*swell;break;
                case 7:story=.6f+t;angle=16-34*ease;elev=34+30*ease;distance=32-2.2f*swell;break;
                case 8:story=2+t;angle=-40+42*ease;elev=7-2*swell;distance=alternate?8.9f+(t-8)*.43f:4.51f+2.75f*ease;break;
                case 9:angle=alternate?139+(t-8)*9.3f:-7-4.5f*t;elev=11+7*swell;distance=9.2f-1.86f*ease;break;
                case 10:story=t;angle=34-45*ease;elev=20-10*ease;distance=6.59f-1.58f*swell;break;
                case 11:story=alternate?6+(t-8)*.743f:.38f+t*.69f;angle=-36+49*ease;elev=18+13*ease;distance=18-3.63f*swell;break;
            }
            Pose(dt);
        }
        void DrawTour(){
            float t=tourTime-CueTime(sequence);
            float remaining=CueLength(sequence)-t;
            float fade=Min(SmoothStep(0,1,t/.52f),SmoothStep(0,1,remaining/.54f));
            bool titleCard=sequence==0||sequence==13;
            if(!titleCard)fade=Min(fade,SmoothStep(0,1,Abs(t-8)/.31f));
            float a=titleCard?1:1-SmoothStep(0,1,(t-5.1f)/1.25f);
            Pic(vignette,uiFullX,uiFullY,uiFullW,uiFullH,Black(.37f));
            if(a>0){
                float x=L,y=H*(titleCard?.715f:.769f)-8*SmoothStep(0,1,t/2);
                Pic(up,uiFullX,H*.47f,uiFullW,uiFullY+uiFullH-H*.47f,Black(.94f*a));
                Box(x,y-48,48,3,A(Orange,a));
                string kicker=titleCard?"ANDURIL     /     INTERNAL PREVIEW":sequence.ToString("00")+"     /     "+active.domain;
                Tech(kicker,x+66,y-47,A(White,a),0,IsPhone?14:17);
                Text(sequence==0?"Dustfall Atlas":sequence==13?"Explore in 3D":active.product,x-3,y+9,titleCard?(IsPhone?44:61):(IsPhone?38:51),A(White,a),true);
                Text(sequence==0?"A guided tour of twelve interactive scenes":sequence==13?"Orbit, pause and compare with the reference collection.":anglesOfStudy[chapter],x,y+(IsPhone?52:65),IsPhone?19:23,A(White,a));
            }
            if(!titleCard&&alternate){
                float strength=1-SmoothStep(0,1,(t-12.85f)/1.2f);
                Pic(up,uiFullX,H*.69f,uiFullW,uiFullY+uiFullH-H*.69f,Black(.84f*strength));
                float y=H-(captioned?(IsPhone?144:172):106);
                Text(DisplayTitle,L,y,IsPhone?26:31,A(White,strength),true);
                Tech("02   /   "+active.product.ToUpperInvariant(),L,y+36,A(White,strength),0,15);
            }
            if(captioned){
                int line=sequence==0?0:sequence==13?25:1+(sequence-1)*2+(t>=8.25f?1:0);
                var s=spoken[Clamp(line,0,spoken.Length-1)];
                if(t>.9f&&remaining>.8f){
                    float capW=Min(1270f,W-48f);
                    int maxChars=IsPhone?72:107;
                    int split=s.Length>maxChars?s.LastIndexOf(' ',Min(s.Length-1,s.Length/2)):-1;
                    bool two=split>0;
                    Box(W*.5f-capW*.5f,H-(two?91:71),capW,two?73:53,Black(.86f));
                    Text(two?s.Substring(0,split):s,W*.5f,H-(two?68:45),IsPhone?17:19,White,false,1);
                    if(two)Text(s.Substring(split+1),W*.5f,H-42,IsPhone?17:19,White,false,1);
                }
            }
            if(!qa&&(tourHold||tipTimer>0)){
                Pic(down,uiFullX,uiFullY,uiFullW,(IsPhone?96:132)-uiFullY,Black(.87f));
                float y=IsPhone?34f:49f;
                if(Flat(PadUI?(tourHold?PadTag(PadWest,"  ")+"RESUME":PadTag(PadWest,"  ")+"PAUSE"):(tourHold?"RESUME":"PAUSE"),IsPhone?18:48,y,IsPhone?104:128))HoldTour();
                if(Tool("left",IsPhone?148:211,y))JumpTour(sequence-1);
                if(Tool("right",IsPhone?196:263,y)){if(sequence==13){EndTour(false);return;}JumpTour(sequence+1);}
                if(IsPhone){
                    if(Flat(captioned?"CC ON":"CC",232,y,80,captioned))captioned=!captioned;
                    if(Flat("TAKE CONTROL",W-226,y,166,true)){EndTour(true);return;}
                    if(Tool("cross",W-32,y)){EndTour(false);return;}
                }else{
                    string hint=PadUI?(PadIsRemote?"PLAY/PAUSE PAUSE   ◀/▶ CHAPTERS   CLICK EXPLORE   MENU EXIT":PadWest+" PAUSE   "+PadL1+"/"+PadR1+" CHAPTERS   "+PadNorth+" CAPTIONS   "+PadSouth+" EXPLORE   "+PadEast+" EXIT"):"SPACE   PAUSE     ARROWS   CHAPTERS     K   CAPTIONS";
                    Tech(hint,317,y,White,0,15);
                    if(Flat(PadUI?PadTag(PadSouth)+"TAKE CONTROL":"TAKE CONTROL",W-321,y,218,PadUI)){EndTour(true);return;}
                    if(Tool("cross",W-54,y)){EndTour(false);return;}
                }
            }
            if(fade<1)FullBox(Black(1-fade));
        }
    }
}
