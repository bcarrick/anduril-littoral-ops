using System;
using System.Collections;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Dustfall
{
    public partial class Game
    {
        bool filming;
        const int fps=24;
        void StartFilm(){
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=-1;
            Time.captureFramerate=fps;
            StartCoroutine(Array.IndexOf(Environment.GetCommandLineArgs(),"-briefing")>=0?RecordBriefing():RecordTour());
        }
        IEnumerator RecordBriefing(){
            var end=new WaitForEndOfFrame();
            StartTour();
            for(int wait=0;wait<8;wait++)yield return end;
            bool proof=Array.IndexOf(Environment.GetCommandLineArgs(),"-proof")>=0;
            for(int frame=0;frame<fps*(int)TourLength;frame++){
                if(proof&&frame%48!=24)continue;
                PlaceTour(frame/(float)fps,1f/fps);
                if((frame%96)==0)Debug.Log("BRIEFING frame "+frame);
                yield return end;
                try{
                    var img=ScreenCapture.CaptureScreenshotAsTexture();
                    File.WriteAllBytes(Path.Combine(qaDir,"frame"+frame.ToString("D5")+".jpg"),img.EncodeToJPG(94));
                    Destroy(img);
                }catch(Exception e){Debug.LogException(e);Application.Quit(1);yield break;}
            }
            Debug.Log("BRIEFING complete");
            Application.Quit(0);
        }
        IEnumerator RecordTour(){
            var end=new WaitForEndOfFrame();
            int frame=0;
            const float dt=1f/fps;
            pointer=new Vector2(Screen.width*.5f,Screen.height*.5f);
            Catalog(0);
            for(int wait=0;wait<8;wait++)yield return end;
            int[] ids={0,0,0,3,8,9,9,10,11,11};
            int[] lengths={2,27,22,24,8,7,10,8,7,8};
            for(int shot=0;shot<ids.Length;shot++){
                int id=ids[shot];
                bool play=shot==2||shot==6||shot==9;
                Catalog(id,shot==0?Lesson.Catalog:play?Lesson.Challenge:Lesson.Explore);
                story=0;
                Debug.Log("TOUR shot "+shot+" frame "+frame);
                for(int j=0;j<lengths[shot]*fps;j++){
                    float t=j*dt;
                    introFade=Max(0,(play?4:2.6f)-t);
                    if(play){
                        if(Trial){PlayPuzzle(id,dt);Pose(dt);}
                    }else{
                        story=t;
                        if(shot==1){
                            stopped=t>=7&&t<10;
                            story=t-Clamp(t-7,0,3);
                            angle=57+story*15+37*Sin(.265f*t);
                            distance=7.72f+2.1f*Sin(.5f*t)+3.8f*SmoothStep(0,1,(t-6)/4f);
                            elev=14+9*Sin(t*.33f)+16*SmoothStep(0,1,(t-7)/3);
                            notesOpen=t>=15&&t<21;
                        }else if(id==3){
                            angle=-109+24*Sin(.26f*t);
                            elev=18+9*Sin(.45f*t);distance=22-7*Sin(.3f*t);
                        }else if(id==8){
                            angle=-29+6*t;elev=9+5*Cos(.56f*t);distance=4.1f+2.8f*Sin(t*.38f);
                        }else if(id==9){
                            angle=-53+14*t;elev=14+7*Cos(.8f*t);distance=9-2*Sin(.92f*t);
                        }else if(id==10){
                            angle=27-5*t;elev=14+6*Sin(.45f*t);distance=5.9f-1.28f*Sin(.38f*t);
                        }else if(id==11){angle=-32+6*t;distance=17-3*Sin(.43f*t);elev=22+11*Sin(.6f*t);}
                        Pose(stopped?0:dt);
                    }
                    yield return end;
                    try{
                        var img=ScreenCapture.CaptureScreenshotAsTexture();
                        File.WriteAllBytes(Path.Combine(qaDir,"frame"+frame.ToString("D5")+".jpg"),img.EncodeToJPG(92));
                        Destroy(img);frame++;
                    }catch(Exception e){Debug.LogException(e);Application.Quit(1);yield break;}
                }
            }
            Debug.Log("TOUR complete frames "+frame);
            Application.Quit();
        }
    }
}
