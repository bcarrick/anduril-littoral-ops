using System;
using System.IO;
using System.Linq;
using UnityEngine;
using static Dustfall.Geometry;

namespace Dustfall
{
    public partial class Game
    {
        bool qa;string qaDir;
        int qaStep,qaFrame;
        void SetupAutomation()
        {
            string[] args=Environment.GetCommandLineArgs();int n=Array.IndexOf(args,"-dustfallVerify");
            if(n<0||n+1>=args.Length)return;
            qa=true;filming=Array.IndexOf(args,"-film")>=0;qaDir=Path.GetFullPath(args[n+1]);Directory.CreateDirectory(qaDir);
            AudioListener.pause=true;Application.runInBackground=true;
        }
        void Capture(string label){
            ScreenCapture.CaptureScreenshot(Path.Combine(qaDir,label+".png"));
            Debug.Log("VERIFY screenshot "+label);qaStep++;qaFrame=0;
        }
        void Check(bool ok,string test)
        {
            if(!ok)throw new Exception("VERIFY FAILED "+test);
            Debug.Log("VERIFY OK "+test);
        }
        void Automation()
        {
            try{
                qaFrame++;
                if(qaFrame>1&&(qaStep==3||qaStep==4||qaStep==5)){
                    pointer=cam.WorldToScreenPoint(enemies.Count==0?V(0,0,43):enemies[0].Center);
                    pointer.y=Screen.height-pointer.y;
                    if(qaStep!=5) Tick(.016f,new Vector2(.15f,0),false,qaStep==3&&qaFrame>=15,false,false);
                }
                if(qaStep>=12){VerifyChapters();return;}
                if(qaFrame<21)return;
                switch(qaStep){
                    case 0: Capture("01-menu");break;
                    case 1:
                        if(qaFrame==21){AskName(true);editName="FINCH";return;}
                        Capture("02-pilot");break;
                    case 2:
                        if(qaFrame==21){
                            book=new Records{pilot="FINCH"};
                            for(int i=0;i<22;i++){field.Select(i);Check(field.frames[i].GetComponent<MeshFilter>().sharedMesh.vertexCount>900,"mesh "+i);}
                            Show(ScreenId.Hangar);return;
                        }
                        Capture("03-hangar");break;
                    case 3: Check(run.damage>0,"pointer hits"); Capture("04-flight");break;case 4:Capture("05-overhead");break;case 5:Capture("06-impact");break;
                    case 6:
                        if(qaFrame==21){Show(ScreenId.Pause);return;}
                        Capture("07-pause");break;
                    case 7:
                        if(qaFrame==21){Show(ScreenId.Guide);return;}
                        Capture("08-guide");break;
                    case 8:
                        if(qaFrame==21){Launch();Advance(false);Check(!run.win,"loss");return;}
                        Capture("09-loss");break;
                    case 9:
                        if(qaFrame==21){
                            book.pilot="EMBER";book.frame=7;Launch();Advance(true);
                            Check(run.win&&run.kills==waves.Sum(a=>a.Length)+47,"all four waves");
                            Check(run.damage==waves.Sum(a=>a.Sum(t=>MaxHp[t]))+47*45+16*25,"damage capped");
                            return;
                        }
                        Capture("10-win");break;
                    case 10:
                        if(qaFrame==21){
                            var saved=Records.Load(savePath);
                            Check(saved.results.Count==2&&saved.pilot=="EMBER","reload scores");
                            var a=new Records();
                            a.results.Add(new Run{name="A",kills=3,damage=10,score=600});
                            a.results.Add(new Run{name="a",kills=2,damage=92,score=2});
                            a.results.Add(new Run{name="B",kills=6,damage=47,score=4});
                            Check(a.Ranked(0).Length==2&&a.Ranked(0)[0].name=="A"&&a.Ranked(1)[0].name=="a"&&a.Ranked(2)[0].name=="B","sorting and deduplication");
                            Show(ScreenId.Board);return;
                        }
                        Capture("11-board");break;
                    case 11:
                        int score=run.score;
                        Overtime();
                        Check(!object.ReferenceEquals(book.results.Last(),run)&&run.overtime==1,"overtime checkpoint");
                        for(int j=0;j<120;j++)Tick(.05f,new Vector2(1,0),false,false,true,false);
                        Advance(false);
                        var extended=Records.Load(savePath);
                        Check(extended.results.Count==2&&extended.results.Last().score>score&&extended.results.Last().overtime>0,"overtime posted once");
                        for(int i=0;i<4;i++){
                            book.frame=i;Launch();hull=32;baseHp=42;Spawn(1,0);Special();
                            Check(cooldown>0&&(i==0?enemies[0].hp==155:i==2?hull==57&&baseHp==58:power>0),"ability "+i);
                        }
                        ClearUnits();qaStep++;qaFrame=0;break;
                }
            } catch(Exception e){Debug.LogException(e);Application.Quit(1);qa=false;}
        }

        void VerifyChapters(){
            int n=qaStep-12;
            if(n==25){
                if(qaFrame==1){Show(ScreenId.Home);Launch();intro=-1;elapsed=12;spawnTimer=8;SpawnSwarm(40);return;}
                if(qaFrame==18)Capture("37-swarm");
                return;
            }
            if(n==26){
                if(qaFrame==1){SkyPulse();Check(enemies.Count==0&&run.kills>0&&falling.Count==5,"swarm pulse");}
                Tick(.034f,Vector2.zero,false,false,false,false);
                if(qaFrame==16)Capture("38-pulse");
                return;
            }
            if(n==27){
                if(qaFrame==1){
                    for(int f=0;f<36;f++)Fall(.05f);
                    Check(falling.Count==0,"drones landed");
                    ClearUnits();
                    for(int i=0;i<syllabus.Length;i++){
                        Catalog(i,Lesson.Explore);
                        var p=cam.transform.position;
                        angle+=60;distance*=.73f;Pose(0);
                        Check(Vector3.Distance(p,cam.transform.position)>.37f,"camera orbit and zoom "+i);
                        freeLook=true;p=cam.transform.position;story=19;Pose(.2f);
                        Check(Vector3.Distance(p,cam.transform.position)<.01f,"independent camera "+i);
                        if(active.photos.Length>0&&Array.IndexOf(Environment.GetCommandLineArgs(),"-checkReferences")>=0){
                            for(int k=0;k<active.photos.Length;k++){
                                Photo(k==0?0:1);
                                Check(localFrame&&localFrame.width>0,"local image "+i+" / "+k);
                            }
                            PinReference();
                            Check(comparePhoto&&lesson==Lesson.Explore&&localFrame,"pinned reference "+i);
                            PinReference(1);
                            Check(comparePhoto&&photoIndex==0&&localFrame,"reference cycling "+i);
                            LessonBack();
                        }
                    }
                    Catalog(3,Lesson.Explore);
                }
                if(qaFrame==15)Capture("39-crane");
                return;
            }
            if(n==28){
                if(qaFrame==1){
                    if(Array.IndexOf(Environment.GetCommandLineArgs(),"-checkReferences")<0){qaStep++;qaFrame=0;return;}
                    Catalog(8,Lesson.Explore);
                    PinReference();angle=-28;elev=5;distance=4.5f;Pose(0);
                }
                if(qaFrame==16)Capture("40-compare");
                return;
            }
            if(n>=29&&n<41){
                int i=n-29;
                if(qaFrame==1){
                    Catalog(i,Lesson.Challenge);
                    if(!alternate)ChangeActivity();
                    for(int tick=0;tick<1400&&Trial;tick++)PlayPuzzle(i);
                    Check(lesson==Lesson.Report&&cleared,"second scenario "+i);
                    Catalog(i,Lesson.Challenge);
                    for(int t=0;t<49&&Trial;t++){PlayPuzzle(i);Pose(.06f);}
                }
                if(qaFrame==8)Capture((n+12)+"-second-"+i);
                return;
            }
            if(n==41){
                if(qaFrame==1){
                    StartTour();
                    Check(narrator.clip&&Mathf.Abs(narrator.clip.length-210)<.2f&&spoken.Length==26,"tour narration & captions");
                    for(int i=1;i<=12;i++){
                        JumpTour(i);
                        PlaceTour(CueTime(i)+7,.03f);
                        Check(chapter==i-1&&showing&&!alternate&&lesson==Lesson.Explore,"public tour segment "+i);
                        PlaceTour(CueTime(i)+12,.03f);
                        Check(chapter==i-1&&alternate&&showing,"second tour scene "+i);
                    }
                    JumpTour(3);PlaceTour(44,.01f);HoldTour();Check(tourHold,"pause tour");
                    EndTour(true);Check(!showing&&stopped&&chapter==2,"take over camera");
                    Catalog(2);indexOpen=true;sourceSelection=2;
                }
                if(qaFrame==15)Capture("53-portfolio");
                return;
            }
            if(n>41){
                Check(Records.Load(savePath).completed==(1<<(syllabus.Length*2))-1,"twelve chapters saved");
                Debug.Log("DUSTFALL VERIFICATION COMPLETE");Application.Quit(0);qa=false;return;
            }
            if(qaFrame==1){
                int id=n%syllabus.Length;
                if(n==24){Catalog(0,Lesson.Explore);notesOpen=true;axis=0;distance=6;angle=42;Pose(0);return;}
                Catalog(id,n<syllabus.Length?Lesson.Catalog:Lesson.Challenge);
                if(n<syllabus.Length)return;
                for(int tick=0;tick<900&&Trial;tick++)PlayPuzzle(id);
                Check(lesson==Lesson.Report&&cleared,"complete chapter "+id);
                if(id==0||id==8||id==9)Check(portraits.All(t=>t&&t.width==672),"captured photo triptych "+id);
                if(id>=8){
                    Catalog(id,Lesson.Challenge);
                    for(int t=0;t<1600&&Trial;t++)Challenge(.06f,false,false,0,-1);
                    Check(!cleared&&lesson==Lesson.Report,"idle challenge times out "+id);
                }
                Catalog(id,Lesson.Challenge);
                for(int tick=0;tick<60&&Trial;tick++){PlayPuzzle(id);if(id==11)Pose(.06f);}
                Pose(0);
            }
            if(qaFrame==12)Capture((12+n).ToString("00")+"-"+(n<syllabus.Length?"catalog":n==24?"demo":"challenge")+"-"+chapter);
        }
        void PlayPuzzle(int id,float dt=.06f){
            story+=dt;
            int pick=-1;bool press=false,held=false;float steer=0;
            if(id==0)press=(flags&(1<<(alternate?2-Mathf.FloorToInt(Phase*3):Mathf.FloorToInt(Phase*3))))==0&&Mathf.Abs((Phase*3)%1-.5f)<.026f;
            if(id==1)held=Mathf.Abs(progress-9-18*marks)<.6f;
            if(id==2)steer=Mathf.Clamp((alternate?-1:1)*ChapterWorld.Lane(Mathf.Min(5,marks))-axis,-1,1);
            if(id==3)press=Mathf.Abs(Trolley)<.15f;
            if(id==4)pick=1;
            if(id==5)pick=Road(marks);
            if(id==6&&story>2&&((int)(story*10))%39==0)pick=Dry(round);
            if(id==7&&marks<6&&busy[Request]<=0&&((int)(story*10))%14==0)pick=Request;
            if(id==8||id==9){
                angle=Mathf.MoveTowardsAngle(angle,PhotoYaw,dt*50);elev=Mathf.MoveTowards(elev,PhotoElev,dt*28);
                distance=Mathf.MoveTowards(distance,PhotoRange,dt*4);
                press=Framed&&feedTime<0&&story>1.63f;
            }
            if(id==10&&holdFor<=0&&feedTime<=0&&story>.7f&&((int)(story*10))%9==0){
                for(int k=0;k<3;k++)if(alternate?CurrentPattern==new[]{3,6,5}[k]:(CurrentPattern&(1<<k))!=0){pick=k;break;}
            }
            if(id==11&&progress>.23f)pick=Bay;
            Challenge(dt,press,held,steer,pick);
        }
        void LateUpdate(){
            ReflectSea();
            if(!qa||qaFrame!=1)return;
            if(qaStep==3){
                book.overhead=false;Launch();intro=-1;elapsed=12;spawnTimer=10;flights=1;
                Spawn(1,0,30,-6);Spawn(0,1,43,6);Spawn(3,2,54,-19);Spawn(2,3,58,18);Spawn(1,4,83,5);spawned=5;
            }
            if(qaStep==4){ChangeView();fx.Boom(enemies[2].Center,1);}
            if(qaStep==5){ChangeView();fx.Boom(enemies[1].Center,1.2f);}
        }
        void Advance(bool play)
        {
            for(int tick=0;tick<5400&&Playing;tick++){
                Vector2 movement=new Vector2(Mathf.Cos(tick*.05f),Mathf.Sin(tick*.05f));
                if(play&&enemies.Any(e=>e.type>=5))SkyPulse();
                Tick(.05f,play?movement:Vector2.zero,false,false,play,play&&enemies.Count>1&&cooldown<=0);
            }
            Check(page==ScreenId.Debrief,"round finished");
        }
    }
}
