using UnityEngine;
using static UnityEngine.Mathf;
using static Dustfall.Geometry;

namespace Dustfall
{
    public partial class Game
    {
        bool notesOpen,photoPaused,detailHud;
        float introFade;
        readonly int[] panelPattern={5,3,6};
        readonly int[] loads={2,0,1,2,1,0,2,0,1,0,2,1};
        readonly string[] bands={"orange","blue","gold"};
        readonly string[] framesWanted={"Side profile","Raised view","End view"};
        readonly Texture2D[] portraits=new Texture2D[3];
        int Bay=>(loads[round%loads.Length]+(alternate?1:0))%3;
        float TravelTime=>Max(3.4f,5.6f-.38f*marks);
        int CurrentPattern=>panelPattern[Min(2,marks)]^flags;
        float PhotoYaw=>chapter==8?ChapterWorld.Beacon(marks)+(alternate?-15f:14f):alternate?(marks==0?180:marks==1?143:264):marks==0?0:marks==1?-33:83;
        float PhotoElev=>chapter==8?4:marks==0?6:marks==1?43:10;
        float PhotoRange=>chapter==8?(alternate?11.8f:5.7f):marks==0?10:marks==1?8.7f:4.37f;
        bool Framed=>!freeLook&&Abs(DeltaAngle(angle,PhotoYaw))<9&&Abs(elev-PhotoElev)<9&&Abs(distance-PhotoRange)<(chapter==8?2.85f:1.95f);
        string FrameHelp(){
            if(freeLook)return PadUI?(PadIsRemote?"Return to orbit for photograph":PadL3+"   Return to orbit for photograph"):"F   Return to orbit for the photograph";
            float dx=DeltaAngle(angle,PhotoYaw);
            if(Abs(dx)>=9){
                if(PadUI)return (PadIsRemote?"Swipe   Orbit ":"L-Stick   Orbit ")+(dx<0?"left":"right");
                if(TouchUI)return dx<0?"Drag left to orbit":"Drag right to orbit";
                return dx<0?"A   Orbit left":"D   Orbit right";
            }
            if(Abs(elev-PhotoElev)>=9){
                if(PadUI)return (PadIsRemote?"Swipe   ":"L-Stick ")+(elev<PhotoElev?"Up   Raise viewpoint":"Down   Lower viewpoint");
                if(TouchUI)return elev<PhotoElev?"Drag down to raise view":"Drag up to lower view";
                return elev<PhotoElev?"W   Raise your viewpoint":"S   Lower your viewpoint";
            }
            if(!Framed){
                if(PadUI)return PadIsRemote?(distance>PhotoRange?"Zoom closer (controller)":"Zoom back (controller)"):distance>PhotoRange?PadR2+"   Zoom closer":PadL2+"   Zoom back";
                if(TouchUI)return distance>PhotoRange?"Pinch in or tap + to zoom closer":"Pinch out or tap - to zoom back";
                return distance>PhotoRange?"Scroll up to move closer":"Scroll down to move back";
            }
            if(PadUI)return PadAction+"   Take photograph";
            if(TouchUI)return "Tap CAPTURE to take photograph";
            return "SPACE   Take photograph";
        }
        void ResetAtlas(){
            notesOpen=false;introFade=5.8f;
            foreach(var t in portraits)if(t)Destroy(t);
            if(chapter==11)choice=1;
            if(chapter==0||chapter==1||chapter==2||chapter==5)
                foreach(var mark in model.sites)mark.gameObject.SetActive(Trial);
        }
        void SavePortrait(int index){
            // A small clean view rendered by the same camera as the player (URP Metal/Vulkan safe).
            var previous=RenderTexture.active;
            var target=RenderTexture.GetTemporary(672,420,24,RenderTextureFormat.ARGB32);
            var original=cam.targetTexture;
            try{
                var req=new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest{destination=target};
                if(UnityEngine.Rendering.RenderPipeline.SupportsRenderRequest(cam,req))
                    UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam,req);
                else{
                    cam.targetTexture=target;cam.Render();
                }
                RenderTexture.active=target;
                var shot=new Texture2D(672,420,TextureFormat.RGBA32,false);
                shot.ReadPixels(new Rect(0,0,672,420),0,0);shot.Apply(false,true);portraits[index]=shot;
            }finally{
                cam.targetTexture=original;RenderTexture.active=previous;RenderTexture.ReleaseTemporary(target);
            }
        }
        void AtlasPlay(float dt,bool press,bool held,float steer,int pick){
            switch(chapter){
                case 8:case 9:
                    if(!freeLook){
                        angle+=steer*dt*62;
                        if(!qa)elev=Clamp(elev+ReadVerticalAxis()*44*dt,-22,82);
                    }
                    if(press){
                        if(Framed){Pose(0);SavePortrait(marks);marks++;Say("Photograph taken");}
                        else Say(FrameHelp(),false);
                    }
                    break;
                case 10:
                    if(holdFor>0){holdFor-=dt;if(holdFor<=0){flags=0;marks++;}break;}
                    if(pick<0||pick>2)break;
                    flags^=alternate?new[]{3,6,5}[pick]:1<<pick;
                    fx.Play(3,.23f);
                    Rumble(.08f,.25f,.06f);
                    if(CurrentPattern==0){holdFor=1.18f;Say("Ridge aligned");}
                    break;
                case 11:
                    progress+=dt/TravelTime;
                    if(progress<.61f){
                        if(pick>=0)choice=pick;
                        else if(Abs(steer)>.5f&&Abs(holdFor)<.5f)choice=Clamp(choice+(steer>0?1:-1),0,2);
                        holdFor=steer;
                    }
                    if(progress>=1){
                        if(choice==Bay){marks++;Say("Delivered");}
                        else Say("Parcel returned to the line",false);
                        progress=0;round++;choice=1;
                    }
                    break;
            }
        }
        void AtlasFocus(bool trial){
            if(chapter==8)focusAt=model.boat.TransformPoint(V(0,3.16f,0));
            if(chapter==9&&trial&&marks>=2)focusAt.x=(alternate?2f:-2f)*SmoothStep(0,1,(1.36f-feedTime)/.72f);
            if(chapter==11&&trial)focusAt=V(axis*.33f,1.64f,2.12f);
        }
        void AtlasPose(bool trial,float dt){
            var m=model;
            float t=story,a=Phase*PI*2;
            if(chapter==8){
                m.boat.SetPositionAndRotation(YUp(.069f*Sin(a*6)),Quaternion.Euler(.88f*Sin(a*4),1.51f*Sin(a*2),1.41f*Cos(a*5)));
                for(int i=0;i<m.swimmers.Length;i++){
                    float u=a+.18f*i,r=14+i*.48f;
                    m.swimmers[i].SetPositionAndRotation(V(r*Sin(u),6.58f+i*.472f+.39f*Sin(u*4),r*Cos(u)),Quaternion.Euler(4*Cos(5*u),90+u*Rad2Deg,15+11*Sin(3*u)));
                }
            }else if(chapter==9){
                m.glints[0].position=V(.67f*Sin(a),.71f*Cos(a),0);
                for(int i=0;i<m.swimmers.Length;i++){
                    float u=a+.07f*i+1.65f*(i/13),r=5.52f+.51f*Sin(1.25f*i)+i%4*.28f;
                    m.swimmers[i].SetPositionAndRotation(V(1.36f*r*Sin(u),1.07f+.51f*Cos(u*3)+.16f*(i%8),6.24f+r*.47f*Cos(u)),Quaternion.Euler(4*Cos(u*3),90+u*Rad2Deg+9*Sin(32*u+i),-6));
                }
            }else if(chapter==10){
                int stage=trial?Min(2,marks):FloorToInt(Phase*3);
                for(int row=0;row<3;row++)m.team[row].gameObject.SetActive(row==stage);
                for(int row=0;row<3;row++)for(int i=0;i<3;i++){
                    var tile=m.tiles[row,i];tile.gameObject.SetActive(stage==row);
                    if(row!=stage)continue;
                    float off=trial?0:.10f*(1-SmoothStep(0,1,(Repeat(t,8)-i*1.49f)/2));
                    float flip=trial?(CurrentPattern&(1<<i))!=0?-1:1:alternate&&Repeat(t,8)<2+i?-1:1;
                    tile.position=V((i-1)*1.034f,2.26f,.19f-off);
                    tile.localScale=V(1,flip,1);
                    tile.rotation=Quaternion.identity;
                }
            }else if(chapter==11){
                float f=trial?progress:Repeat(t,6)/6f;
                int batch=trial?loads[round%loads.Length]:new[]{2,0,1,0}[FloorToInt(Phase*4)];
                int to=trial?choice:(batch+(alternate?1:0))%3;
                float dest=3.4f*(to-1);
                float travel=SmoothStep(0,1,(f-.29f)/.28f)*(1-SmoothStep(0,1,(f-.88f)/.12f));
                float x=dest*travel;
                if(trial)axis=MoveTowards(axis,x,dt*18);else axis=x;
                m.shuttle.position=V(axis,0,0);
                for(int k=0;k<3;k++){
                    var parcel=m.parcels[k];parcel.gameObject.SetActive(k==batch);
                    float z=f<.29f?-7.35f*(1-f/.29f):8.06f*Clamp01((f-.72f)/.28f);
                    parcel.position=V(f>.72f?dest:axis,1.1f,z);
                }
                for(int k=0;k<6;k++)m.arms[k].rotation=Quaternion.Euler(7+10*Sin(4*a+k),90*(k%2==0?1:-1)+31*Sin(a*3+k),0);
            }
        }
    }
}
