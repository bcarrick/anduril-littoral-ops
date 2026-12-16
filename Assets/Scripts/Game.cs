using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static UnityEngine.Mathf;
using static Dustfall.Geometry;
using Random=UnityEngine.Random;

namespace Dustfall
{
    public partial class Game : MonoBehaviour
    {
        enum ScreenId { Chapters, Home, Hangar, Pilot, Board, Guide, Flight, Pause, Debrief }
        ScreenId page,previous;
        Basin field;
        Effects fx;
        Camera cam;
        Transform ship;
        Records book;
        string savePath,editName,notice="";
        bool saveError,startAfterName,focus,boost;
        int precision;
        Run run;
        int preview,hull,baseHp,chain,peak,side,spawned,rankBy,boardPage;
        float intro,spawnTimer,elapsed,cooldown,power,chainTime,hurt,fireDelay,impact,shock,burst,turn,noticeTime,warning;
        Vector3 pos,velocity,origin;
        Vector2 pointer;
        Foe aim;
        int Id=>book.frame;
        bool Playing=>page==ScreenId.Flight;
        bool InField=>Playing||page==ScreenId.Pause||page==ScreenId.Debrief;
        readonly List<Foe> enemies=new List<Foe>();
        readonly List<Hazard> hazards=new List<Hazard>();
        readonly List<Popup> popups=new List<Popup>();
        readonly int[][] waves={
            new[]{0,0,3,0,0,1,0,3,1},
            new[]{1,0,2,3,0,1,0,2,1,3,1,0,2},
            new[]{2,3,0,0,1,1,3,2,0,1,0,3,2,1,1,0,2},
            new[]{1,2,0,1,3,0,2,1,1,3,2,1,0,3,1,4,0,0,1,2,0}
        };
        static readonly string[] WaveName={"First contact","Heavy traffic","Dust storm","The colossus"};
        static readonly int[] MaxHp={95,300,205,168,1750,45,70};
        static readonly int[] Penalty={12,24,18,16,100,4,6};
        static readonly float[] Pace={8.7f,4.9f,4.1f,6.55f,3.6f,6.16f,7.84f};
        sealed class Foe
        {
            public Transform tr;
            public int type,hp;
            public float lane,time,next,phase;
            public Vector3 Center=>tr.position+Vector3.up*(type>=5?0:type==4?2:1.27f);
        }
        sealed class Hazard {public Vector3 pos;public float left;public float radius; }
        sealed class Popup {public Vector3 pos;public string text;public float left; }

        // Per-frame touch HUD latches for Android Arcade Flight
        bool touchFlightFire,touchFlightBoost,touchFlightSpecial,touchFlightPulse;

        void Start()
        {
            QualitySettings.antiAliasing=Application.isMobilePlatform&&Application.platform!=RuntimePlatform.tvOS?2:4;
            Application.runInBackground=false;
            Application.focusChanged+=FocusChanged;
            SetupAutomation();
            savePath=qa?System.IO.Path.Combine(qaDir,"scores-test.json"):Records.PathName;
            book=qa?new Records():Records.Load(savePath);
            AudioListener.volume=book.silent?0:.82f;
            field=new Basin();cam=field.camera;
            fx=new Effects(field);
            InitPlatformAndControls();
            SetupGui();
            if(filming)StartFilm();else if(qa)Show(ScreenId.Home);else Catalog(8);
        }
        void OnDestroy(){StopRumble();ReleaseWater();Application.focusChanged-=FocusChanged;Cursor.visible=true;}
        void FocusChanged(bool active){
            if(!active)StopRumble();
            if(!active&&showing&&!tourHold&&!qa)HoldTour();
            else if(!active&&Playing&&!qa)Show(ScreenId.Pause);
            else if(!active&&Academy&&Trial&&!qa){stopped=true;challengePauseFocus=0;}
        }
        void Save(){saveError=!book.Save(savePath);}
        void Show(ScreenId dest)
        {
            if(Academy&&model!=null)ExitAcademy();
            if(dest!=ScreenId.Flight)StopRumble();
            if(dest!=ScreenId.Pilot&&mobileKeyboard!=null){mobileKeyboard.active=false;mobileKeyboard=null;}
            page=dest;
            homeFocus=pauseFocus=debriefFocus=0;
            Cursor.visible=!Playing&&!IsTV;
            field.scene.gameObject.SetActive(InField);
            field.studio.gameObject.SetActive(dest==ScreenId.Hangar);
            if(ship)ship.gameObject.SetActive(InField||dest==ScreenId.Hangar);
            fx.Running(Playing,!InField);
            if(dest==ScreenId.Hangar){
                preview=Id;
                cam.orthographic=false;cam.fieldOfView=33;
                cam.transform.SetPositionAndRotation(V(0,5.3f,-12.6f),Quaternion.Euler(22,0,0));
                field.sun.transform.rotation=Quaternion.LookRotation(V(-.7f,-1,.08f));
                Select(0);
            }
            if(dest==ScreenId.Board){rankBy=0;boardPage=0;RefreshBoard();}
            if(dest==ScreenId.Flight&&!flightPointerInitialized){
                pointer=new Vector2(Screen.width*.5f,Screen.height*.42f);
                flightPointerInitialized=true;
            }
            SyncTvOSRemote();
        }
        void Select(int delta)
        {
            preview=(preview+Fleet.Names.Length+delta)%Fleet.Names.Length;
            ship=field.Select(preview).transform;
            ship.position=Vector3.zero;turn=211;
            RotateModel(0);
        }
        void RotateModel(float dt)
        {
            turn+=dt*9;
            ship.position=cam.ViewportToWorldPoint(V(IsPhone?.69f:.649f,.519f,Max(16,33.2f/cam.aspect)));
            field.studio.position=ship.position;
            ship.rotation=Quaternion.Euler(0,turn,-3);
        }
        void Launch()
        {
            ship=field.Select(Id).transform;
            field.sun.transform.rotation=Quaternion.LookRotation(V(-.71f,-.66f,-.74f));
            ClearUnits();fx.Running(false,true);
            run=new Run{name=book.pilot,frame=Id,wave=1};
            pos=V(0,4.6f,8);velocity=Vector3.zero;ship.position=pos;ship.rotation=Quaternion.identity;
            elapsed=power=cooldown=shock=hurt=warning=burst=chainTime=impact=noticeTime=fireDelay=0;
            precision=peak=chain=side=0;
            baseHp=100;hull=Fleet.Health(Id);
            flightPointerInitialized=false;
            BeginWave();Show(ScreenId.Flight);FlyCamera();fx.Play(4);
        }
        void BeginWave(){pulseTimer=flare=0;flights=0;intro=3;spawned=0;spawnTimer=1.03f;noticeTime=0;}
        void ClearUnits()
        {
            ClearFalling();
            foreach(var e in enemies)if(e.tr)Destroy(e.tr.gameObject);
            enemies.Clear();hazards.Clear();popups.Clear();aim=null;
        }
        void Overtime()
        {
            // Keep the secured score if the extra round is abandoned.
            run=run.Copy();
            run.overtime=1;
            NextBonus();
            Show(ScreenId.Flight);FlyCamera();
        }
        void NextBonus()
        {
            ClearUnits();fx.Running(true,true);
            chain=precision=0;chainTime=0;
            power=shock=warning=0;
            cooldown=0;hull=Min(Fleet.Health(Id),hull+14);
            pos=V(0,4.6f,8);ship.position=pos;velocity=Vector3.zero;
            BeginWave();fx.Play(4);
        }
        void End(bool win)
        {
            run.win=win||run.overtime>0;
            if(win)run.score+=baseHp*20+hull*5;
            run.utc=DateTime.UtcNow.Ticks;
            if(run.overtime>0)book.results[book.results.Count-1]=run;
            else book.results.Add(run);
            Save();
            Rumble(win?.25f:.65f,win?.5f:.25f,.28f);
            fx.Play(win?4:2,.8f);Show(ScreenId.Debrief);
        }
        void Update()
        {
            float dt=Min(Time.unscaledDeltaTime,.06f);
            if(qa){UpdateLayout();if(!filming)Automation();return;}
            PollInput(dt);
            if(!Playing||!PadUI)
                if(Input.touchCount==0&&!PadUI)pointer=new Vector2(Input.mousePosition.x,Screen.height-Input.mousePosition.y);

            if(inBack){Back();return;}
            if(CanToggleWindow&&Input.GetKeyDown(KeyCode.F11)){ToggleWindow();return;}
            if(Input.GetKeyDown(KeyCode.M)&&page!=ScreenId.Pilot)Sound();
            if(showing){StepTour(dt);return;}
            if(indexOpen){SourceKeys();return;}
            if(Academy){Study(dt);return;}

            if(page==ScreenId.Home){
                if(navY!=0||navX!=0){homeFocus=(homeFocus+(navY!=0?navY:navX)+6)%6;fx.Play(3,.16f);}
                if(gpSquare){previous=ScreenId.Home;Show(ScreenId.Hangar);return;}
                if(gpTriangle){previous=ScreenId.Home;Show(ScreenId.Board);return;}
                if(gpStart){previous=ScreenId.Home;Show(ScreenId.Guide);return;}
                if(gpSelect){AskName(false);return;}
                if(gpR3)Sound();
                if(inConfirm){ActivateHomeFocus();return;}
                return;
            }
            if(page==ScreenId.Hangar){
                if(Input.GetKeyDown(KeyCode.LeftArrow)||navX<0||gpL1){Select(-1);fx.Play(3,.18f);}
                if(Input.GetKeyDown(KeyCode.RightArrow)||navX>0||gpR1){Select(1);fx.Play(3,.18f);}
                if(gpRightStick.sqrMagnitude>.01f)turn-=gpRightStick.x*160f*dt;
                if(Input.touchCount==1){
                    var t=Input.GetTouch(0);
                    if(t.phase==TouchPhase.Moved&&TouchPosToUi(t.position).x>W*.42f)turn-=t.deltaPosition.x*.42f;
                }else if(Input.GetMouseButton(0)&&pointer.x>Screen.width*.37f)turn-=Input.GetAxisRaw("Mouse X")*3;
                RotateModel(dt);
                if(inConfirm){Confirm();return;}
                return;
            }
            if(page==ScreenId.Pilot){
                UpdateConsoleKeyboardInput();
                if(!PadUI&&(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter))){Confirm();return;}
                return;
            }
            if(page==ScreenId.Board){
                if(Input.GetKeyDown(KeyCode.LeftArrow)||navX<0||gpL1){rankBy=(rankBy+2)%3;boardPage=0;RefreshBoard();fx.Play(3,.18f);}
                if(Input.GetKeyDown(KeyCode.RightArrow)||navX>0||gpR1){rankBy=(rankBy+1)%3;boardPage=0;RefreshBoard();fx.Play(3,.18f);}
                if(leaders!=null&&leaders.Length>7){
                    if((Input.GetKeyDown(KeyCode.UpArrow)||navY<0)&&boardPage>0){boardPage--;fx.Play(3,.18f);}
                    if((Input.GetKeyDown(KeyCode.DownArrow)||navY>0)&&(boardPage+1)*7<leaders.Length){boardPage++;fx.Play(3,.18f);}
                }
                if(inConfirm){Back();return;}
                return;
            }
            if(page==ScreenId.Guide){
                if(inConfirm){Back();return;}
                return;
            }
            if(page==ScreenId.Pause){
                if(gpStart){Show(ScreenId.Flight);return;}
                if(Input.GetKeyDown(KeyCode.UpArrow)||navY<0){pauseFocus=(pauseFocus+4)%5;fx.Play(3,.16f);}
                if(Input.GetKeyDown(KeyCode.DownArrow)||navY>0){pauseFocus=(pauseFocus+1)%5;fx.Play(3,.16f);}
                if(inConfirm){ActivatePauseFocus();return;}
                return;
            }
            if(page==ScreenId.Debrief){
                if(navX!=0||navY!=0){debriefFocus=(debriefFocus+(navY!=0?navY:navX)+3)%3;fx.Play(3,.16f);}
                if(gpSquare){previous=page;Show(ScreenId.Board);return;}
                if(inConfirm){ActivateDebriefFocus();return;}
                return;
            }
            if(!Playing)return;

            if(gpStart){Show(ScreenId.Pause);return;}
            if(Input.GetKeyDown(KeyCode.H)||gpSelect)detailHud=!detailHud;
            if(Input.GetKeyDown(KeyCode.C)||Input.GetKeyDown(KeyCode.Tab)||gpR3)ChangeView();

            StepTouchFlight(out Vector2 touchMove,out bool touchManual);

            // PS5 DualSense Right-Stick smooth aiming reticle with gentle target magnetism
            if(hasGamepad&&gpRightStick.sqrMagnitude>.01f){
                float assist=aim!=null?.62f:1f;
                pointer.x=Clamp(pointer.x+gpRightStick.x*Screen.height*.92f*assist*dt,uiSafeX+16f,Screen.width-uiSafeX-16f);
                pointer.y=Clamp(pointer.y-gpRightStick.y*Screen.height*.92f*assist*dt,uiSafeTop+16f,Screen.height-uiSafeTop-16f);
            }else if(!TouchUI&&!PadUI){
                pointer=new Vector2(Input.mousePosition.x,Screen.height-Input.mousePosition.y);
            }

            Vector2 move=ReadFlightMove(touchMove);
            bool fast=Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift)||gpBoostHeld||touchFlightBoost;
            bool manualFire=(!TouchUI&&!PadUI&&Input.GetMouseButton(0))||gpR2>.35f||touchManual;
            bool autoFire=Input.GetKey(KeyCode.Space)||gpConfirmHeld||touchFlightFire;
            bool special=Input.GetMouseButtonDown(1)||Input.GetKeyDown(KeyCode.E)||gpSquare||gpR1||touchFlightSpecial;
            bool triggerPulse=Input.GetKeyDown(KeyCode.Q)||gpTriangle||gpL1||touchFlightPulse;
            touchFlightFire=touchFlightBoost=touchFlightSpecial=touchFlightPulse=false;

            if(triggerPulse)SkyPulse();
            Tick(dt,move,fast,manualFire,autoFire,special);
        }
        void ActivateHomeFocus()
        {
            if(!PadUI){Confirm();return;}
            switch(homeFocus){
                case 0:Confirm();break;
                case 1:previous=ScreenId.Home;Show(ScreenId.Hangar);break;
                case 2:previous=ScreenId.Home;Show(ScreenId.Board);break;
                case 3:previous=ScreenId.Home;Show(ScreenId.Guide);break;
                case 4:AskName(false);break;
                case 5:Catalog(chapter);break;
            }
        }
        void ActivatePauseFocus()
        {
            if(!PadUI){Confirm();return;}
            switch(pauseFocus){
                case 0:Show(ScreenId.Flight);break;
                case 1:previous=page;Show(ScreenId.Guide);break;
                case 2:ChangeView();Save();break;
                case 3:book.reducedMotion=!book.reducedMotion;Save();break;
                case 4:Save();Home();break;
            }
        }
        void ActivateDebriefFocus()
        {
            if(!PadUI){Confirm();return;}
            switch(debriefFocus){
                case 0:Confirm();break;
                case 1:previous=page;Show(ScreenId.Board);break;
                case 2:Home();break;
            }
        }
        void ChangeView(){book.overhead=!book.overhead;FlyCamera();fx.Play(3);}
        void FlyCamera()
        {
            if(book.overhead){
                cam.orthographic=true;
                cam.orthographicSize=Max(74,53/cam.aspect);
                cam.transform.SetPositionAndRotation(V(0,100,49),Quaternion.Euler(86,0,0));
            }else{
                cam.orthographic=false;cam.fieldOfView=58;
                float sep=Max(12.5f,14/cam.aspect);
                var at=pos+V(-pos.x*.12f,sep*.646f,-sep);
                if(!book.reducedMotion)at+=Random.insideUnitSphere*hurt*.35f;
                cam.transform.SetPositionAndRotation(at,Quaternion.Euler(17.6f,0,book.reducedMotion?0:-velocity.x*.046f));
            }
            field.sky.position=cam.transform.position;
        }
        void Spawn(int type,int index,float z=112,float? forced=null)
        {
            var go=Instantiate(field.foes[type],field.scene);
            var e=new Foe{type=type,tr=go.transform,hp=MaxHp[type],next=1.4f+(index*7%6)*.68f,phase=index*4.27f};
            e.lane=forced??(type==4?0:((index*5+run.wave*3)%7-3)*8.45f);
            e.tr.position=V(e.lane,Basin.Floor(e.lane,z),z);
            e.tr.rotation=Quaternion.Euler(0,180,0);
            if(type==4)e.tr.localScale=Vector3.one*1.69f;
            go.SetActive(true);enemies.Add(e);
        }
        void Tick(float dt,Vector2 axes,bool fast,bool fire,bool auto,bool special)
        {
            if(!Playing)return;
            elapsed+=dt;intro-=dt;noticeTime-=dt;warning-=dt;boost=fast&&axes.sqrMagnitude>.1f;
            power=Max(0,power-dt);cooldown=Max(0,cooldown-dt);
            shock=Max(0,shock-dt);hurt=Max(0,hurt-dt*2.4f);impact-=dt;
            if((chainTime-=dt)<=0)chain=0;
            if(special&&cooldown<=0)Special();
            float step=dt*(Id%4==1&&power>0?.31f:1f);
            foreach(var b in field.blades)b.Rotate(0,0,-step*32);
            velocity=Vector3.Lerp(velocity,V(axes.x,0,axes.y)*Fleet.Speed(Id)*(boost?1.63f:1),1-Exp(-dt*7.5f));
            pos+=velocity*dt;pos.x=Clamp(pos.x,-32,32);pos.z=Clamp(pos.z,1,45);pos.y=4.6f+.15f*Sin(elapsed*2.1f);
            ship.position=pos;ship.rotation=Quaternion.Euler(velocity.z*.136f,velocity.x*.35f,-velocity.x*.57f);
            FlyCamera();
            fx.Step(dt,velocity.magnitude);
            burst-=dt;
            bool spawnDust=burst<=0;
            if(spawnDust){
                burst=.021f;
                for(int s=-1;s<=1;s+=2){
                    var p=ship.TransformPoint(V(s*1.58f,.37f,-2.21f));
                    fx.Emit(fx.glow,p,V(0,0,-10),boost?2.5f:1.85f,boost?.31f:.14f,Fleet.Trim[Id],.91f);
                    fx.Emit(fx.glow,p,V(0,0,-11),1,.112f,0xffffee);
                    if(boost)fx.Emit(fx.glow,ship.TransformPoint(V(s*4.5f,.43f,-2)),V(0,0,-20),.4f,.44f,Fleet.Trim[Id]);
                }
                if(velocity.magnitude>5)fx.Emit(fx.dust,V(pos.x,.32f,pos.z),V(2,1,-1),3,.93f,0xc59563,.29f);
            }
            var wave=waves[run.wave-1];
            if(spawned<wave.Length&&(spawnTimer-=step)<=0){
                int batch=Min(wave.Length-spawned,spawned==0?3:(spawned+run.wave)%4==0?2:1);
                for(int j=0;j<batch;j++){
                    Spawn(wave[spawned],spawned,(spawned==0?58:77)+((spawned+run.wave*3)*11%25));
                    spawned++;
                }
                spawnTimer=(2.73f-.363f*run.wave)*batch/Min(3.5f,1+run.overtime*.21f);
            }
            SwarmTick(step,dt);
            if(shock>0)fx.Ring(origin,1+138*(1-shock/.85f),Fleet.Trim[Id],shock*.67f);
            for(int j=enemies.Count-1;j>=0;j--){
                Foe e=enemies[j];e.time+=step;
                Vector3 p=e.tr.position;float z=p.z-step*Pace[e.type]*(.92f+run.wave*.055f+Min(10,run.overtime)*.11f);
                float x=e.lane+Sin(e.phase+e.time*.59f)*(e.type==0?4:2);
                var to=V(x,Basin.Floor(x,z)+.045f,z);
                e.tr.rotation=Quaternion.Euler(0,180-Cos(e.phase+e.time*.59f)*12,0);
                if(e.type>=5){
                    to=V(e.lane+Sin(e.phase+e.time*1.66f)*2.4f,7.4f+2*Sin(e.phase+e.time*1.22f),z);
                    e.tr.rotation=Quaternion.Euler(5,180,18*Cos(e.phase+e.time*1.66f));
                    if(spawnDust)fx.Emit(fx.glow,to+V(0,0,-.73f),Vector3.up,.91f,.23f,0xff4324);
                }
                e.tr.position=to;
                if(spawnDust&&e.type<5){
                    fx.Emit(fx.dust,to+V(Random.Range(-1,1),.39f,2),V(.83f,1,2),2.2f,2.16f,0xc49464,.24f);
                    if(e.hp<MaxHp[e.type]*.5f)fx.Emit(fx.smoke,e.Center+Vector3.up,V(1.6f,3,1.2f),1.24f,1.8f,0x353439,.62f);
                }
                if(z<=0){
                    baseHp=Max(0,baseHp-Penalty[e.type]);chain=0;fx.Boom(e.Center,1);
                    Rumble(.55f,.22f,.2f);
                    Remove(e);warning=1.5f;continue;
                }
                if((e.next-=step)<=0&&z<94){
                    e.next=e.type==4?2.9f:e.type==2?5.4f:10.3f;
                    hazards.Add(new Hazard{pos=V(pos.x,.48f,pos.z),left=1.75f,radius=e.type==4?10:e.type==2?8:5.8f});
                    fx.Play(3,.32f);
                }
            }
            for(int j=hazards.Count-1;j>=0;j--){
                var a=hazards[j];a.left-=step;
                if(a.left>0){
                    fx.Ring(a.pos,a.radius,0xff2410,.2f);fx.Ring(a.pos,a.radius*a.left/1.75f,0xff7020,.12f);
                    continue;
                }
                hazards.RemoveAt(j);fx.Boom(a.pos+Vector3.up*2,.78f);
                if(Inside(a)){hull=Max(0,hull-14);hurt=1;chain=0;fx.Play(2);Rumble(.7f,.3f,.25f);}
            }
            aim=Pick(auto&&!fire);
            fireDelay=Max(-dt,fireDelay-dt);
            if((fire||auto&&aim!=null)&&fireDelay<=0&&intro<2){
                fireDelay+=Fleet.Delay(Id)*(auto&&!fire?1.32f:1f)*(power>0&&Id%4==3?.33f:1);
                Fire(fire);
            }
            for(int j=popups.Count-1;j>=0;j--)if((popups[j].left-=dt)<=0)popups.RemoveAt(j);
            if(hull<=0||baseHp<=0){End(false);return;}
            if(spawned==wave.Length&&enemies.Count==0&&falling.Count==0){
                if(run.overtime>0){run.overtime++;NextBonus();return;}
                if(run.wave==waves.Length){End(true);return;}
                run.wave++;hull=Min(Fleet.Health(Id),hull+14);hazards.Clear();
                BeginWave();fx.Play(4);
            }
        }
        bool Inside(Hazard a)=>new Vector2(a.pos.x-pos.x,a.pos.z-pos.z).sqrMagnitude<a.radius*a.radius;
        Vector3 Project(Vector3 p){var v=cam.WorldToScreenPoint(p);v.y=Screen.height-v.y;return v;}
        Foe Pick(bool auto)
        {
            Foe best=null;float closest=float.MaxValue;
            float hitPad=PadUI?1.35f:TouchUI?1.45f:1f;
            foreach(var e in enemies){
                Vector3 s=Project(e.Center);
                float dist=auto?e.tr.position.z:Vector2.Distance(pointer,s);
                if(!auto&&(s.z<=0||dist>(Screen.height*(book.overhead?.066f:.067f)+Screen.height*(book.overhead?.012f:2.2f/Max(1,s.z)))*hitPad))continue;
                if(dist<closest){best=e;closest=dist;}
            }
            return best;
        }
        void Fire(bool manual)
        {
            var ray=cam.ScreenPointToRay(new Vector2(pointer.x,Screen.height-pointer.y));
            Vector3 end=aim==null?ray.GetPoint(Clamp(-ray.origin.y/Min(-.01f,ray.direction.y),3,160)):aim.Center;
            Vector3 start=ship.TransformPoint(V((side++%2==0?1:-1)*1.5f,.39f,1.3f));
            int color=Fleet.Trim[Id];
            fx.Ray(start,end,color,.237f);fx.Ray(start,end,0xfff7d3,.082f);
            fx.Emit(fx.glow,end,Vector3.up,5,.21f,color);
            fx.Play(0,.29f);
            Rumble(.04f,.14f,.04f);
            if(aim==null){precision=0;return;}
            if(manual){
                precision=Min(precision+1,24);
                run.score+=precision;
            }else precision=0;
            for(int i=0;i<10;i++)fx.Emit(fx.sparks,end+Vector3.up*.83f,Random.insideUnitSphere*8+Vector3.up*5,.45f,.49f,0xffcb6d);
            impact=.12f;Damage(aim,Fleet.Damage(Id));
        }
        void Damage(Foe e,int value,bool tumble=false)
        {
            int hp=Min(e.hp,value);e.hp-=hp;run.damage+=hp;run.score+=hp;
            if(e.hp>0)return;
            chain=Min(5,chain+1);chainTime=4.2f;peak=Max(peak,chain);
            int pts=(e.type==4?1000:100)*chain;
            run.score+=pts;run.kills++;
            if(!tumble)fx.Boom(e.Center,e.type==4?2f:1);
            Rumble(e.type==4?.85f:.26f,e.type==4?.65f:.32f,e.type==4?.35f:.11f);
            popups.Add(new Popup{pos=e.Center,text="+"+pts,left=1.26f});
            if(tumble){
                falling.Add(new Falling{body=e.tr,velocity=V(Sin(e.phase)*3,1.4f,-4.4f),spin=V(210+Cos(e.phase)*71,183,Sin(e.phase)*292+75)});
                if(aim==e)aim=null;
                enemies.Remove(e);
            }else Remove(e);
        }
        void Remove(Foe e){if(aim==e)aim=null;Destroy(e.tr.gameObject);enemies.Remove(e);}
        void Special()
        {
            cooldown=Fleet.Cooldown(Id);notice=Fleet.Power[Id%4].ToUpperInvariant();noticeTime=1.14f;fx.Play(5);
            Rumble(.42f,.52f,.22f);
            origin=pos;shock=.85f;
            switch(Id%4){
                case 0:foreach(var e in enemies.ToArray())Damage(e,145);break;
                case 1:power=6;break;
                case 2:hull=Min(Fleet.Health(Id),hull+25);baseHp=Min(100,baseHp+16);break;
                case 3:power=5;break;
            }
        }
    }
}
