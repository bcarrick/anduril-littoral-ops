using UnityEngine;
using System;
using static UnityEngine.Mathf;
using static Dustfall.Geometry;

namespace Dustfall
{
    public partial class Game
    {
        enum Lesson { Catalog, Explore, Challenge, Report, Photos }
        Lesson lesson;
        class Chapter
        {
            public string product,title,domain,idea,goal,guide;
            public int target;
            public float yaw,pitch,zoom;
            public string[] photos;
            public Chapter(string p,string t,string d,string a,string b,string c,int n,float y,float h,float z,string files)
            {product=p;title=t;domain=d;idea=a;goal=b;guide=c;target=n;yaw=y;pitch=h;zoom=z;photos=files.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);}
        }
        readonly Chapter[] syllabus={
            new Chapter("Ghost-X","Canyon Crossing","AIR  /  ROTORCRAFT",
                "A single main rotor gives this aircraft its distinctive silhouette. Follow the aircraft around the basin, then orbit to see how the landscape changes behind it.",
                "Capture all three landmarks as the aircraft passes over them.",
                "Press SPACE when the photo window opens. Each landmark counts once.",3,58,10,7.8f,
                "ghost_video_02_frame3 ghost_video_02_frame4 ghost_video_01_frame3"),
            new Chapter("Omen","Island Run","AIR  /  VERTICAL FLIGHT",
                "Omen combines vertical flight with forward cruise. Watch the change in the wing’s orientation. The three islands illustrate a route with no runway.",
                "Deliver a parcel to each of the three islands.",
                "Hold SPACE over a pad to hover for one second. Release to continue.",3,145,16,15,
                "omen_image_03 omen_image_07 omen_image_02"),
            new Chapter("Dive-LD","Blue Canyon","OCEAN  /  SEAFLOOR",
                "Anduril lists hydrographic surveys and cable inspection as commercial uses for Dive-LD. Explore a section of the seabed, then switch to a fictional cable route.",
                "Collect all six map strips by guiding the survey across the canyon.",
                "Steer with A and D through the cyan rings. Missed rings return on the next pass.",6,130,15,9.5f,
                "dive-ld_image_01 dive-ld_image_02 dive-ld_image_03 dive-ld_image_07"),
            new Chapter("Dive-XL","Harbor Shift","OCEAN  /  LOGISTICS",
                "The supplied harbor footage shows a large underwater vehicle, a crane and a surface vessel together. Orbit the suspended model to see the difference between its shape and the transport deck.",
                "Match three moving markers to complete a fictional crane puzzle.",
                "Press SPACE inside the cyan window. One match each for slide, lift and settle.",3,-109,18,23,
                "dive-xl_video_05_frame6 dive-xl_video_01_frame2 dive-xl_image_05"),
            new Chapter("Sentry","Power After Dark","LAND  /  SOLAR POWER",
                "The field photographs show a mast beside a tilted solar array. This chapter uses a fictional energy budget to explore how daylight and stored energy change over a full day.",
                "Earn 44 service points without running the battery flat.",
                "Select 1 ECO, 2 NORMAL or 3 HIGH. Sunlight recharges the battery. High load drains it faster.",44,133,20,24,
                "sentry_image_03 sentry_image_05 sentry_video_01_frame4"),
            new Chapter("Menace-X","Field Office","LAND  /  MOBILITY",
                "Menace-X combines a vehicle with mobile computing and communications. This exercise follows a mobile workspace traveling between temporary shelters or clinics.",
                "Deliver supplies at each fork before the road closes.",
                "Select 1 LEFT or 2 RIGHT for the open road before the crossing. Closures change at every fork.",4,134,16,10,
                "menace-x_image_01 menace-x_video_01_frame1 menace-x_video_01_frame3"),
            new Chapter("EagleEye","Rising Water","SPATIAL COMPUTING  /  TERRAIN",
                "A shared three-dimensional terrain table appears in the supplied footage. This relief map lets you look across the ridgelines from different angles as the flood plane rises.",
                "Choose a dry crossing for each of three evacuation groups.",
                "Compare the three routes. Select 1, 2 or 3 where the crossing is higher than the water.",3,-12,35,32,
                "eagleeye_video_06_frame1 eagleeye_video_06_frame3 eagleeye_video_08_frame2"),
            new Chapter("Lattice","Storm Response","SOFTWARE  /  COORDINATION",
                "A vehicle is an entity. Its assigned trip is a task. The Lattice SDK calls a stored file, such as a delivery photo, an object. Several deliveries can run at once.",
                "Coordinate three different vehicles to complete six relief requests.",
                "Select 1, 2 or 3 to dispatch the requested team. Busy vehicles return after their trip.",6,0,48,32,
                "lattice-sdk_image_01 lattice_image_03 lattice_video_02_frame1"),
            new Chapter("Wisp","Headland Light","COAST  /  MARINE EXTERIOR",
                "In the boat photograph, the pale curved housing sits above the wheelhouse. A second photograph shows a tripod. Compare the same curved outline against both backgrounds.",
                "Take a coastal portrait of each striped lighthouse from the boat.",
                "Drag or hold A and D to orbit. Frame each lighthouse beside the dome and press SPACE.",3,-39,4,5.7f,
                "wisp_image_03 wisp_image_02 wisp_video_01_frame3"),
            new Chapter("Seabed Sentry","Below the Surface","OCEAN  /  EXTERIOR STUDY",
                "The dock photographs show a long dark cylinder with contrasting metal bands. This invented reef places the shape among moving fish so you can see how distance changes its appearance.",
                "Make a three-shot study of the model. Compare a side profile, a raised view and an end view.",
                "Drag to orbit or use WASD. Scroll to zoom. Press SPACE to photograph the requested view.",3,-36,14,10.8f,
                "seabed-sentry_image_01 seabed-sentry_image_03 seabed-sentry_image_06"),
            new Chapter("Voyager","Weather Window","FIELD COMPUTING  /  CONCEPT",
                "Voyager includes rugged computing, networking and chassis options. The three displays are a fictional way to visualize independent and linked modules.",
                "Rebuild three mountain panoramas across the field computer.",
                "Press 1, 2 or 3 to flip each corresponding tile until the ridge follows the white guide.",3,22,17,5.7f,""),
            new Chapter("Arsenal-1","Night Dispatch","FACILITY  /  LOGISTICS",
                "Arsenal-1 is a manufacturing facility in Ohio. The supplied images show numbered bays and repeated work areas. This imaginary relief depot borrows that visual rhythm. Watch a parcel travel from the belt to its bay.",
                "Route six relief parcels into their matching bays.",
                "Use A and D to slide the carriage or 1–3 to choose a bay. Match the parcel stripe to the bay light.",6,-32,21,17,
                "lattice_image_03 lattice_video_02_frame1 lattice_video_02_frame2")
        };
        readonly ChapterWorld[] exhibits=new ChapterWorld[12];
        int chapter,marks,flags,choice,gate,round,photoIndex;
        float story,angle,elev,distance,rate,timeLeft,battery,holdFor,axis,progress,feedTime,service,played;
        bool stopped,freeLook,cleared,hideInfo,scrubbing;
        string feedback="";
        float[] busy=new float[3];
        int[] destination=new int[3];
        readonly int[] requests={0,2,1,1,0,2};
        readonly string[] relief={"Air courier","Ground team","Island crew"};
        Vector3 focusAt;
        Material liquid,ocean;
        Texture2D localFrame;

        // Per-frame touch latches populated from TrialHud / phone controls
        bool touchActionPress,touchActionHold;
        float touchSteerAxis,touchZoomAxis;
        int touchChoicePick=-1;
        float androidBackPrompt;

        ChapterWorld model=>exhibits[chapter];
        Chapter active=>syllabus[chapter];
        bool Underwater=>chapter==2||chapter==9;
        bool Academy=>page==ScreenId.Chapters;
        bool Trial=>lesson==Lesson.Challenge;
        float Phase=>Repeat(story,24)/24f;
        float Trolley=>Sin(story*(1.52f+.29f*marks)+(alternate?.61f*Sin(3.12f*story):0));
        float Sunlight=>Max(0,Sin(PI*Phase*1.58f))*(chapter==4&&alternate?1-.85f*Pow(Max(0,Sin(Phase*PI*6.8f-.79f)),4):1);
        int Road(int n)=>new[]{1,0,0,1}[n%4]^(alternate?1:0);
        int Dry(int n)=>new[]{2,0,1}[(n+(alternate?1:0))%3];
        int Request=>requests[alternate?Max(0,5-marks):Min(requests.Length-1,marks)];
        int High(int i)=>i==Dry(round)?6+round:1+((i+round)%2);
        void Catalog(int next,Lesson view=Lesson.Catalog)
        {
            if(next!=chapter)alternate=false;
            if(comparePhoto||localFrame)CloseReference();
            if(Academy&&model!=null)model.root.gameObject.SetActive(false);
            page=ScreenId.Chapters;
            chapter=(next+syllabus.Length)%syllabus.Length;lesson=view;
            if(liquid==null){
                liquid=new Material(Resources.Load<Shader>("Water"));
                ocean=new Material(liquid);ocean.SetFloat("_Sub",1);
            }
            BindWater();
            if(ship)ship.gameObject.SetActive(false);
            bool desert=chapter==0||chapter==4||chapter==5;
            field.scene.gameObject.SetActive(desert);
            field.studio.gameObject.SetActive(false);
            if(model==null)exhibits[chapter]=new ChapterWorld(chapter,field,liquid,ocean);
            model.root.gameObject.SetActive(true);
            model.sky.gameObject.SetActive(chapter==1||chapter==3||chapter==8||chapter==10);
            foreach(Transform t in model.sites)t.gameObject.SetActive(true);
            cam.backgroundColor=Underwater?new Color(.011f,.166f,.224f):new Color(.038f,.052f,.068f);
            cam.orthographic=false;cam.fieldOfView=44;
            field.sun.transform.rotation=Quaternion.LookRotation(V(-.7f,-.86f,-.48f));
            Shader.SetGlobalFloat("_Submerged",Underwater?1:0);
            Shader.SetGlobalFloat("_Maritime",chapter==8||chapter==3||chapter==1?1:0);
            Cursor.visible=!IsTV;
            ResetView();
            stopped=hideInfo=scrubbing=false;rate=1;story=Trial?0: (chapter==4?6:chapter==1?4.6f:chapter==0?1.23f:2);
            marks=flags=gate=round=0;choice=chapter==4?1:-1;
            axis=holdFor=progress=feedTime=service=played=0;
            timeLeft=new[]{48f,55f,48f,30f,24f,50f,32f,36f,81f,80f,76f,49f}[chapter];
            battery=66;Array.Clear(busy,0,3);
            challengePauseFocus=0;
            touchActionPress=touchActionHold=false;touchSteerAxis=touchZoomAxis=0;touchChoicePick=-1;
            EnsureCatalogVisible();
            fx.Running(false,true);fx.Ambience(chapter);
            ResetAtlas();ConfigureActivity();
            Pose(0);
            SyncTvOSRemote();
        }
        void EnsureCatalogVisible()
        {
            if(!IsPhone)return;
            float rowH=56f;
            float viewH=Max(160f,H-168f);
            float maxScroll=Max(0f,syllabus.Length*rowH-viewH);
            float itemTop=chapter*rowH,itemBot=itemTop+rowH;
            if(itemTop<catalogScroll)catalogScroll=itemTop;
            else if(itemBot>catalogScroll+viewH)catalogScroll=itemBot-viewH;
            catalogScroll=Clamp(catalogScroll,0f,maxScroll);
        }
        void ExitAcademy(){
            model.root.gameObject.SetActive(false);fx.Ambience(-1);
            Shader.SetGlobalFloat("_Maritime",0);Shader.SetGlobalFloat("_Submerged",0);Shader.SetGlobalFloat("_Dusk",0);
            if(localFrame){Destroy(localFrame);localFrame=null;}
        }
        void ResetView(){
            freeLook=false;angle=active.yaw;elev=active.pitch;distance=active.zoom;
            if(alternate&&chapter==8){distance=11.8f;angle=9;}
            if(alternate&&chapter==9)angle=149;
            if(alternate&&chapter==2){angle=29;elev=31;distance=10;}
            if(Trial&&chapter==2){angle=0;elev=28;distance=12;}
            if(Trial&&chapter==5){angle=0;elev=26;distance=11;}
            if(Trial&&chapter==1){angle=alternate?180:0;elev=26;distance=17;}
            if(Trial&&chapter==0){if(alternate)angle=-58;elev=37;distance=17;}
            if(Trial&&chapter==8){angle=-48;elev=4;distance=alternate?11:6.3f;}
            if(Trial&&chapter==9){angle=alternate?149:-37;elev=21;distance=10;}
            if(Trial&&chapter==10){angle=0;elev=8;distance=4.6f;}
            if(Trial&&chapter==11){angle=0;elev=26;distance=14;}
        }
        void LessonBack(){
            if(lesson==Lesson.Photos){lesson=Lesson.Explore;stopped=photoPaused;CloseReference();return;}
            if(comparePhoto){CloseReference();return;}
            if(notesOpen){notesOpen=false;return;}
            if(lesson==Lesson.Challenge){
                if(!stopped&&(PadUI||TouchUI)){
                    stopped=true;challengePauseFocus=0;fx.Play(3,.24f);return;
                }
                Catalog(chapter);return;
            }
            if(lesson==Lesson.Catalog){
                if(IsTV)return; // tvOS exits cleanly to Apple TV Home via Remote.allowExitToHome
                if(IsPhone){
                    if(androidBackPrompt>0){Application.Quit();return;}
                    androidBackPrompt=2.2f;return;
                }
                Show(ScreenId.Home);return;
            }
            Catalog(chapter);
        }
        void Study(float dt)
        {
            androidBackPrompt=Max(0,androidBackPrompt-dt);

            if(lesson==Lesson.Photos){
                if(Input.GetKeyDown(KeyCode.B)||gpConfirm||gpSquare){PinReference();return;}
                if(Input.GetKeyDown(KeyCode.LeftArrow)||navX<0||gpL1)Photo(-1);
                if(Input.GetKeyDown(KeyCode.RightArrow)||navX>0||gpR1)Photo(1);
                return;
            }
            if(lesson==Lesson.Catalog||lesson==Lesson.Explore){
                if(Input.GetKeyDown(KeyCode.Tab)){ChangeActivity();return;}
                if(Input.GetKeyDown(KeyCode.T)||(lesson==Lesson.Catalog&&gpStart)){StartTour(lesson==Lesson.Catalog?0:chapter+1);return;}
                if(Input.GetKeyDown(KeyCode.J)||gpSelect||(lesson==Lesson.Catalog&&gpL3)){indexOpen=true;sourceSelection=chapter;return;}
            }
            if(lesson==Lesson.Catalog){
                if(Input.GetKeyDown(KeyCode.UpArrow)||navY<0){Catalog(chapter-1);fx.Play(3,.18f);return;}
                if(Input.GetKeyDown(KeyCode.DownArrow)||navY>0){Catalog(chapter+1);fx.Play(3,.18f);return;}
                if(navX!=0||gpL1||gpR1){ChangeActivity();fx.Play(3,.2f);return;}
                if(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter)||gpConfirm){Catalog(chapter,Lesson.Explore);fx.Play(3,.27f);return;}
                if(gpSquare){Catalog(chapter,Lesson.Challenge);fx.Play(3,.27f);return;}
                if(gpTriangle){Show(ScreenId.Home);fx.Play(3,.27f);return;}
                if(gpR3)Sound();

                // Live 3D preview orbit right from the Catalog using PS5 Right Stick / L2-R2 or phone touch drag!
                if(gpRightStick.sqrMagnitude>.01f){
                    angle+=gpRightStick.x*88f*dt;
                    elev=Clamp(elev-gpRightStick.y*58f*dt,-45,82);
                }
                if(Abs(gpL2-gpR2)>.08f)
                    distance=Clamp(distance*Exp((gpL2-gpR2)*1.1f*dt),.9f,65f);

                if(IsPhone){
                    float railW=Clamp(W*.38f,350f,430f);
                    Rect listRect=new Rect(0,92,railW,H-168);
                    float maxScroll=Max(0f,syllabus.Length*56f-listRect.height);
                    StepTouchListScroll(listRect,ref catalogScroll,maxScroll);
                    StepTouchOrbit(true,ui=>ui.x>railW&&ui.y>68&&ui.y<H-162,out Vector2 td,out float zf,out _);
                    if(td.sqrMagnitude>0){angle+=td.x*.34f;elev=Clamp(elev-td.y*.28f,-55,84);}
                    if(Abs(zf-1f)>.001f)distance=Clamp(distance*zf,.9f,65f);
                }
            }
            if(lesson==Lesson.Report){
                if(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter)||gpConfirm){
                    Catalog(cleared?chapter+1:chapter,cleared?Lesson.Explore:Lesson.Challenge);return;
                }
                if(gpSquare){Catalog(chapter,Lesson.Challenge);return;}
                return;
            }
            if(lesson==Lesson.Explore||Trial){
                introFade=Max(0,introFade-dt);
                if(padAnyAction)introFade=Max(introFade,3.2f);
                if(Input.touchCount==0&&((pointer-lastPointer).sqrMagnitude>2||Input.GetMouseButtonDown(0))){
                    lastPointer=pointer;
                    Vector2 pUi=ScreenTopLeftToUi(pointer);
                    if(pUi.y<72||pUi.y>H-98)introFade=Max(introFade,2.75f);
                }
                if(!Trial&&hasLocalRefPack&&Input.GetKeyDown(KeyCode.B)&&active.photos.Length>0){
                    if(comparePhoto)CloseReference();else PinReference();
                    return;
                }
                if(!Trial&&(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter)||gpConfirm)){Catalog(chapter,Lesson.Challenge);return;}
                if(Input.GetKeyDown(KeyCode.I)||(!Trial&&gpTriangle)||(Trial&&!stopped&&(gpSelect||gpL3))){
                    if(comparePhoto)CloseReference();notesOpen=!notesOpen;hideInfo=false;introFade=3;
                }
                if(!Trial&&hasLocalRefPack&&Input.GetKeyDown(KeyCode.V)&&active.photos.Length>0){Photo(0);return;}

                if(Trial&&stopped){
                    if(Input.GetKeyDown(KeyCode.P)||gpStart){stopped=false;return;}
                    if(Input.GetKeyDown(KeyCode.UpArrow)||navY<0){challengePauseFocus=(challengePauseFocus+2)%3;fx.Play(3,.18f);}
                    if(Input.GetKeyDown(KeyCode.DownArrow)||navY>0){challengePauseFocus=(challengePauseFocus+1)%3;fx.Play(3,.18f);}
                    if(gpSquare){Catalog(chapter,Lesson.Challenge);return;}
                    if(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter)||gpConfirm){
                        if(challengePauseFocus==0)stopped=false;
                        else if(challengePauseFocus==1)Catalog(chapter,Lesson.Challenge);
                        else Catalog(chapter);
                    }
                    Pose(0);
                    return;
                }

                Vector2 ptrUi=ScreenTopLeftToUi(pointer);
                bool overScene=hideInfo||ptrUi.y>82&&ptrUi.y<H-(Trial?(IsPhone?118:100):108)&&(!(notesOpen||comparePhoto)||ptrUi.x>480);
                if(!Trial&&(Input.GetKeyDown(KeyCode.F)||gpL3)){freeLook=!freeLook;introFade=4;}
                if(Input.GetKeyDown(KeyCode.R)||gpR3)ResetView();
                if(Input.GetKeyDown(KeyCode.H)||(!Trial&&gpStart)){hideInfo=!hideInfo;notesOpen=false;introFade=4;}
                if(Input.GetKeyDown(KeyCode.P)||(!Trial&&(Input.GetKeyDown(KeyCode.Space)||gpSquare))||(Trial&&gpStart)){
                    stopped=!stopped;
                    if(Trial&&stopped)challengePauseFocus=0;
                }

                // Touch orbit + pinch zoom on Android phone
                if(Input.touchCount>0){
                    bool allowTouchCam=!scrubbing&&!(Trial&&(chapter==1||chapter==2||chapter==4||chapter==5||chapter==7||chapter==10||chapter==11));
                    StepTouchOrbit(allowTouchCam,
                        ui=>hideInfo||(ui.y>72&&ui.y<H-(Trial?126:116)&&(!(notesOpen||comparePhoto)||ui.x>(IsPhone?W*.52f:480f))),
                        out Vector2 td,out float zf,out bool tapped);
                    if(tapped&&!Trial)introFade=introFade>0?0:4f;
                    if(td.sqrMagnitude>0){
                        angle+=td.x*.34f;
                        elev=Clamp(elev-td.y*.28f,-61,86);
                    }
                    if(Abs(zf-1f)>.001f&&!freeLook)distance=Clamp(distance*zf,.68f,76f);
                }else if((Input.GetMouseButton(1)||Input.GetMouseButton(0)&&overScene)&&!scrubbing){
                    angle+=Input.GetAxisRaw("Mouse X")*2.68f;
                    elev=Clamp(elev-Input.GetAxisRaw("Mouse Y")*2.51f,-61,86);
                }

                // PS5 DualSense sticks & triggers camera control in Explore and Challenges
                if(hasGamepad){
                    if(!Trial){
                        if(freeLook){
                            if(gpRightStick.sqrMagnitude>.01f){
                                angle+=gpRightStick.x*115f*dt;
                                elev=Clamp(elev-gpRightStick.y*80f*dt,-61,86);
                            }
                            Vector3 travel=cam.transform.forward*gpLeftStick.y+cam.transform.right*gpLeftStick.x+Vector3.up*(gpR2-gpL2);
                            float spd=gpBoostHeld?21f:7.5f;
                            var fly=cam.transform.position+travel*dt*spd;
                            if(Underwater)fly.y=Clamp(fly.y,DepthLimit(fly),13.6f);
                            else if(chapter==0||chapter==4||chapter==5)fly.y=Max(fly.y,Basin.Floor(fly.x,fly.z)+.38f);
                            else fly.y=Max(.29f,fly.y);
                            cam.transform.position=fly;
                        }else{
                            Vector2 orb=gpRightStick.sqrMagnitude>.01f?gpRightStick:gpLeftStick;
                            if(orb.sqrMagnitude>.01f){
                                angle+=orb.x*105f*dt;
                                elev=Clamp(elev-orb.y*72f*dt,-61,86);
                            }
                            if(Abs(gpL2-gpR2)>.05f)
                                distance=Clamp(distance*Exp((gpL2-gpR2)*1.35f*dt),.68f,76f);
                        }
                        if(navX!=0){
                            int stage=FloorToInt(Phase*3);
                            int targetStage=(stage+(navX>0?1:2))%3;
                            story=4+targetStage*8;
                            introFade=Max(introFade,3f);
                        }
                        if(navY<0){ChangeActivity();return;}
                        if(navY>0){rate=rate==1?.25f:rate==.25f?.5f:rate==.5f?2:1;introFade=Max(introFade,3f);}
                    }else{
                        // In Challenges: Right Stick always orbits; in photo & tabletop chapters L2/R2 also zoom smoothly.
                        if(gpRightStick.sqrMagnitude>.01f&&!freeLook){
                            angle+=gpRightStick.x*95f*dt;
                            elev=Clamp(elev-gpRightStick.y*65f*dt,-45,84);
                        }
                        if(Abs(gpL2-gpR2)>.05f&&(chapter==6||chapter==8||chapter==9)&&!freeLook){
                            distance=Clamp(distance*Exp((gpL2-gpR2)*1.35f*dt),.68f,76f);
                        }
                    }
                }

                float wheel=Input.mouseScrollDelta.y;
                if(Abs(touchZoomAxis)>.01f&&!freeLook)distance=Clamp(distance*Exp(touchZoomAxis*1.2f*dt),.68f,76f);
                if(freeLook){
                    Vector3 travel=cam.transform.forward*((Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0));
                    if(!Trial||chapter!=2&&chapter!=8&&chapter!=9&&chapter!=11)travel+=cam.transform.right*((Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0));
                    travel+=Vector3.up*((Input.GetKey(KeyCode.E)?1:0)-(Input.GetKey(KeyCode.Q)?1:0));
                    var fly=cam.transform.position+travel*dt*(Input.GetKey(KeyCode.LeftShift)?21:6)+cam.transform.forward*wheel*.55f;
                    if(Underwater)fly.y=Clamp(fly.y,DepthLimit(fly),13.6f);
                    else if(chapter==0||chapter==4||chapter==5)fly.y=Max(fly.y,Basin.Floor(fly.x,fly.z)+.38f);
                    else fly.y=Max(.29f,fly.y);
                    cam.transform.position=fly;
                }else if(Abs(wheel)>.001f)distance=Clamp(distance*Exp(-wheel*.096f),.68f,76);
                if(!Trial){
                    if(Input.GetKeyDown(KeyCode.LeftArrow)||gpL1){if(comparePhoto)PinReference(-1);else Catalog(chapter-1,Lesson.Explore);}
                    if(Input.GetKeyDown(KeyCode.RightArrow)||gpR1){if(comparePhoto)PinReference(1);else Catalog(chapter+1,Lesson.Explore);}
                }
            }
            float step=stopped||scrubbing?0:dt*rate;
            story+=step;
            if(Trial&&!stopped){
                int pick=Input.GetKeyDown(KeyCode.Alpha1)?0:Input.GetKeyDown(KeyCode.Alpha2)?1:Input.GetKeyDown(KeyCode.Alpha3)?2:-1;
                if(pick<0&&touchChoicePick>=0)pick=touchChoicePick;
                if(pick<0&&hasGamepad){
                    if(chapter==5){
                        if(gpSquare||gpL1||navX<0)pick=0;
                        else if(gpConfirm||gpR1||navX>0)pick=1;
                    }else if(chapter==4||chapter==6||chapter==7||chapter==10||chapter==11){
                        if(gpSquare)pick=0;
                        else if(gpConfirm)pick=1;
                        else if(gpTriangle)pick=2;
                        else if(chapter==4&&(gpL1||gpR1||navX!=0))pick=Clamp((choice<0?1:choice)+(gpR1||navX>0?1:-1),0,2);
                        else if(chapter==11&&(gpL1||gpR1))pick=Clamp(choice+(gpR1?1:-1),0,2);
                    }
                }
                bool actionPress=Input.GetKeyDown(KeyCode.Space)||gpConfirm||gpR2Down||touchActionPress;
                bool actionHold=Input.GetKey(KeyCode.Space)||gpConfirmHeld||gpR2>.45f||touchActionHold;
                float steer=ReadSteerAxis(touchSteerAxis);
                Challenge(step,actionPress,actionHold,steer,pick);
            }
            touchActionPress=false;touchActionHold=false;touchSteerAxis=0;touchZoomAxis=0;touchChoicePick=-1;
            Pose(step);
            if(!Trial&&lesson==Lesson.Explore&&Input.GetMouseButtonDown(2))ResetView();
        }
        void Say(string msg,bool good=true){
            feedback=msg;feedTime=1.36f;fx.Play(good?3:2,.28f);
            Rumble(good?.12f:.34f,good?.32f:.14f,good?.09f:.15f);
        }
        void Earn(int index)
        {
            if((flags&(1<<index))!=0)return;
            flags|=1<<index;marks++;Say(chapter==0?"Photograph saved":chapter==1?"Parcel delivered":chapter==9?"Photograph saved":"Map strip added");
            if(index<model.sites.Count)model.sites[index].gameObject.SetActive(false);
            if(chapter==0)SavePortrait(index);
        }
        void Challenge(float dt,bool press,bool held,float steer,int pick)
        {
            timeLeft-=dt;played+=dt;feedTime-=dt;
            for(int k=0;k<3;k++)busy[k]=Max(0,busy[k]-dt);
            switch(chapter){
                case 0:
                    gate=FloorToInt(Phase*3);
                    if(press){
                        if(Abs(Phase*3-gate-.5f)<.165f){if((flags&(1<<LandmarkIndex))!=0)Say("Already captured",false);else Earn(LandmarkIndex);}
                        else Say("WAIT FOR THE NEXT WINDOW",false);
                    }
                    break;
                case 1:
                    if(!held)progress=Repeat(progress+dt*2.98f,54);
                    gate=Clamp(RoundToInt((progress-9)/18),0,2);
                    if(held&&Abs(progress-9-18*gate)<3.15f){
                        holdFor+=dt;if(holdFor>=(alternate?1.5f:1))Earn(alternate?2-gate:gate);
                    }else holdFor=0;
                    break;
                case 2:
                    axis=Clamp(axis+steer*dt*6,-7,7);
                    progress=Repeat(progress+dt*2.41f,39);
                    for(int i=0;i<6;i++)if(Abs(progress-(4.5f+6*i))<1.26f&&Abs(axis-(alternate?-1:1)*ChapterWorld.Lane(i))<1.74f)Earn(i);
                    break;
                case 3:
                    if(press&&feedTime<=0){
                        if(Abs(Trolley)<.29f){marks++;story=.91f;Say("ALIGNED");}
                        else{timeLeft-=1;Say("OUTSIDE THE WINDOW",false);}
                    }break;
                case 4:
                    if(pick>=0)choice=pick;
                    battery=Min(100,battery+dt*(Sunlight*9-new[]{1.3f,4.15f,8.25f}[choice]));
                    service+=dt*(1+choice);marks=FloorToInt(service+.0001f);
                    break;
                case 5:
                    if(pick==0||pick==1)choice=pick;
                    progress+=dt;
                    if(progress>=5){
                        if(choice==Road(marks)){marks++;Say("SUPPLIES DELIVERED");}
                        else Say("ROAD CLOSED  /  TRY AGAIN",false);
                        progress=0;choice=-1;
                    }break;
                case 6:
                    if(pick>=0&&feedTime<=0){
                        choice=pick;
                        if(pick==Dry(round)){marks++;round=marks;Say("GROUP ACROSS");}
                        else {timeLeft-=3;Say("CROSSING FLOODED",false);}
                    }break;
                case 7:
                    if(pick>=0&&marks<6){
                        if(busy[pick]>0)Say("TEAM STILL IN TRANSIT",false);
                        else if(pick!=Request){timeLeft-=2;Say("CHECK THE REQUEST",false);}
                        else{destination[pick]=(marks+1)%3;busy[pick]=VisitTime(pick);marks++;Say("TEAM DISPATCHED");}
                    }
                    break;
                default: AtlasPlay(dt,press,held,steer,pick);break;
            }
            bool pass=marks>=active.target&&battery>0;
            if((pass&&chapter!=4&&(chapter!=7||Array.TrueForAll(busy,n=>n<=0)))||timeLeft<=0||battery<=0){
                cleared=pass&&(chapter!=7||Array.TrueForAll(busy,n=>n<=0));lesson=Lesson.Report;
                if(cleared){book.completed|=1<<(chapter+(alternate?12:0));Save();}
                fx.Play(cleared?4:2);
                Rumble(cleared?.24f:.45f,cleared?.48f:.2f,.22f);
            }
        }
        void Pose(float dt)
        {
            bool trial=Trial||lesson==Lesson.Report;
            var m=model;var obj=m.hero;
            float a=Phase*PI*2;
            if(chapter==0&&alternate)a=-a;
            float dusk=0;
            foreach(var p in m.spin)p.Rotate(0,dt*1667,0,Space.Self);
            if(chapter==0||chapter==4||chapter==5)foreach(var b in field.blades)b.Rotate(0,0,-dt*27);
            Shader.SetGlobalFloat("_StoryTime",story);
            switch(chapter){
                case 0:
                    obj.position=V(17*Sin(a),8.2f+Sin(2*a),37+17*Cos(a));
                    obj.rotation=Quaternion.Euler(3,(alternate?-1:1)*(90+Phase*360),alternate?5:-5);
                    if((Trial||lesson==Lesson.Catalog)&&dt>0&&!freeLook)angle+=(alternate?-1:1)*dt*15;
                    break;
                case 1:{
                    float z=trial?progress-27:Phase*54-27;
                    if(alternate)z=-z;
                    float pad=Abs(Repeat(z+9,18)-9);
                    float q=SmoothStep(0,1,(pad-1)/4);
                    obj.position=V(0,4.05f+q*2.31f+.16f*Sin(story*2),z);
                    obj.rotation=Quaternion.Euler(-88+88*q,alternate?180:0,0);
                    for(int k=0;k<3;k++)m.parcels[k].gameObject.SetActive(trial?((flags&(1<<k))!=0)!=alternate:z>=18*k-18);
                    break;}
                case 2:{
                    float z=trial?progress-19.5f:Phase*39-19.5f;
                    obj.position=V(trial?axis:alternate?SurveyPath(z):4*Sin(a),-.68f+.15f*Sin(a*4),z);
                    obj.rotation=Quaternion.Euler(1,trial?0:alternate?Atan2(SurveyPath(z+.24f)-SurveyPath(z-.24f),.48f)*Rad2Deg:32*Cos(a),3*Sin(a));
                    m.glints[0].position=V(.8f*Sin(a),.63f*Cos(a),0);break;}
                case 3:{
                    float x=trial?(marks==0?Trolley*4:0):3.48f*Cos(a);
                    float height=trial?(marks==0?5:marks==1?5+Trolley*2:2.67f+.57f*Trolley):4.47f+1.86f*Sin(a);
                    m.trolley.position=V(x,9.54f,0);m.rope.position=m.trolley.position;
                    m.rope.localScale=V(1,8.63f-height,1);
                    obj.position=V(x,height,0);
                    m.barge.position=V(trial?0:2*Cos(a),.173f+(alternate?.29f:.068f)*Sin(story*1.78f),0);break;}
                case 4:
                    dusk=1-Sunlight;field.sun.transform.rotation=Quaternion.LookRotation(V(-Cos(a*.82f),-.24f-.8f*Sunlight,-.61f));break;
                case 5:{
                    float j=trial?Min(3,marks):Floor(Phase*4);
                    float f=trial?progress/5:Repeat(Phase*4,1);
                    float sign=trial?choice<0?0:choice*2-1:Road((int)j)*2-1;
                    float kphase=Sin(PI*f);
                    float x=sign*2.94f*kphase*kphase,z=j*12+1+12*f;
                    float ground=Basin.Floor(x,z+37);
                    float pitch=Atan2(Basin.Floor(x,z+35.35f)-Basin.Floor(x,z+38.65f),3.3f)*Rad2Deg;
                    obj.position=V(x,ground-.027f,z+37);obj.rotation=Quaternion.Euler(pitch,sign*37*Sin(2*PI*f),0);break;}
                case 6:case 7:{
                    if(chapter==6)m.water.position=YUp(trial?.19f*WaterLevel+.024f*Sin(story):.47f+(alternate?.38f:-.38f)*Cos(a));
                    for(int k=0;k<3;k++){
                        m.crossings[k].gameObject.SetActive(chapter==6);
                        m.crossings[k].position=YUp((trial?High(k):k+2)*.19f);
                    }
                    for(int i=0;i<3;i++){
                        float f=trial&&chapter==7?1-busy[i]/VisitTime(i):Repeat(Phase*(alternate?8.5f/VisitTime(i):1.8f)+i/3f,1);
                        var start=V((i-1)*1.74f,1.75f,-.48f);
                        var stop=ChapterWorld.Station(trial&&chapter==7?destination[i]:i);
                        m.team[i].position=Vector3.Lerp(start,stop,Sin(PI*f))+YUp(i==1?0:.57f+Sin(PI*f));
                        m.team[i].rotation=Quaternion.LookRotation((stop-start).normalized)*Quaternion.Euler(0,f>.5f?180:0,0);
                    }break;}
                default: AtlasPose(trial,dt);break;
            }
            Shader.SetGlobalFloat("_Dusk",dusk);
            focusAt=obj.position+YUp(chapter==4?4.1f:chapter==5?1:chapter==3?-.4f:chapter==6||chapter==7?1:0);
            if(trial&&chapter==2)focusAt.z+=3;
            if(chapter>=8)AtlasFocus(trial);
            var qcam=Quaternion.Euler(elev,angle+(lesson==Lesson.Catalog?Sin(story*.23f)*8:0),0);
            if(!freeLook){
                float range=distance*(lesson==Lesson.Catalog?Max(1,1.48f/cam.aspect):1);
                float sideOffset=lesson==Lesson.Catalog?.172f:lesson==Lesson.Explore&&!hideInfo&&(notesOpen||comparePhoto)?.143f:0;
                var p=focusAt-qcam*Vector3.forward*range-qcam*Vector3.right*range*sideOffset*cam.aspect*.808f;
                if(!Underwater&&p.y<.53f){p.y=.53f;qcam=Quaternion.Euler(Atan2(p.y-focusAt.y,Max(.2f,distance*Cos(elev*Deg2Rad)))*Rad2Deg,angle,0);}
                if(Underwater){
                    float prevY=p.y;p.y=Clamp(p.y,DepthLimit(p),13.6f);
                    if(p.y!=prevY)qcam=Quaternion.Euler(Atan2(p.y-focusAt.y,Max(.2f,distance*Cos(elev*Deg2Rad)))*Rad2Deg,angle,0);
                }
                cam.transform.position=p;
            }
            cam.transform.rotation=qcam;
            m.sky.position=field.sky.position=cam.transform.position;
        }
        float DepthLimit(Vector3 p)=>ChapterWorld.Depth(p.x,p.z)+.25f;
    }
}
