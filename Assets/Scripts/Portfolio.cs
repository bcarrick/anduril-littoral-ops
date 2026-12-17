using UnityEngine;
using static UnityEngine.Mathf;
namespace Dustfall
{
    public partial class Game
    {
        bool alternate,indexOpen;
        int sourceSelection;
        readonly string[][] portfolio={
            new[]{"Ghost-X","Anduril Armory · Product listing","Ghost-X is a modular uncrewed aircraft. The canyon scene explores the changing viewpoint during a flight. The landmark photographs are a creative exercise.","https://armory.anduril.com/products/ghost-x","Return Flight","Make the three landmark photographs on the reverse circuit.","Press Space as each landmark comes into view. The return pass runs in the opposite direction."},
            new[]{"Omen","EDGE · Product listing","EDGE and Anduril describe a runway-independent aircraft that transitions between vertical and forward flight. The parcel exercise and island route are fictional.","https://edgegroup.ae/solutions/omen","Island Collection","Collect three sample cases on a flight back along the island chain.","Hold Space above each case for 1.5 seconds. Release to continue down the island chain."},
            new[]{"Dive-LD","Anduril · Product page","Anduril lists hydrographic surveys and subsea cable inspection among commercial uses. The two scenes let you explore a ridge and follow a visible underwater cable.","https://www.anduril.com/dive-ld","Cable Survey","Follow the orange seabed cable and visit six survey points along it.","Use A and D to stay above the cable. Each blue ring marks a section of the survey."},
            new[]{"Dive-XL","Anduril · Product page","Anduril presents an extra-large autonomous underwater vehicle. Public images show harbor handling and transport. The timing exercise uses invented motion and clearances.","https://www.anduril.com/dive-xl","Tidal Window","Match the animated marks while a larger swell passes under the deck.","Press Space when the white marker crosses the center band. Watch for a change of rhythm."},
            new[]{"Sentry","Anduril Armory · Product listing","Sentry is a family of towers. The supplied photographs show a mast and a tilted solar array. The two energy exercises use invented power budgets.","https://armory.anduril.com/products/standard-range-sentry","Passing Clouds","Maintain service through two short periods of cloud cover.","Choose 1 ECO, 2 NORMAL or 3 HIGH. Reduce demand during cloud cover to keep energy in reserve."},
            new[]{"Menace-X","Anduril · Public demonstration","Anduril describes vehicle-based computing and communications. The chapter imagines a mobile field office visiting shelters and a medical team reaching temporary clinics.","https://www.anduril.com/news/anduril-industries-demonstrates-globally-distributed-command-and-control-capabilities-during","Clinic Circuit","Bring the mobile workspace to four clinics on a different road network.","Choose 1 LEFT or 2 RIGHT before each junction. Watch for the open road to the next clinic."},
            new[]{"EagleEye","Anduril · 13 Oct 2025","Anduril describes a shared 3D terrain table as one feature of EagleEye. The flood model illustrates a group comparing elevation. It does not reproduce the headset interface.","https://www.anduril.com/news/anduril-s-eagleeye-puts-mission-command-and-ai-directly-into-the-warfighter-s-helmet","Reopening Roads","As the flood recedes, choose a dry route for each returning group.","Use 1, 2 or 3 for the crossing above the current water level. Recheck the routes after each group."},
            new[]{"Lattice","Anduril Developers · Lattice SDK","The Lattice SDK distinguishes entities, tasks and objects. In this example, a vehicle is an entity, its trip is a task and the delivery photograph is a file stored as an object.","https://developer.anduril.com/guides/concepts/overview","Sample Relay","Coordinate the return of six field samples. Teams have different travel times.","Press 1, 2 or 3 for the team requested. Begin another trip while the other teams are returning."},
            new[]{"Wisp","Anduril Armory · Product listing","The supplied photographs show Wisp on a vessel and a tripod. The coastal scenes compare exterior form and camera perspective. Both compositions are simulated.","https://armory.anduril.com/products/wisp","Wide Horizon","Frame the same wheelhouse from a wider viewpoint, with each shore in the background.","Orbit with A and D and scroll back for a wider view. Press Space to capture each composition."},
            new[]{"Seabed Sentry","Anduril · Product page","Anduril describes a seabed platform. The supplied dock images show the form used for this visual study. The reef and stand are fictional display scenery.","https://www.anduril.com/seabed-sentry","Reverse Angles","Move to the other side of the display to make three new views of the exterior.","Use WASD or drag to orbit. Scroll for framing and use Space for each of the three new angles."},
            new[]{"Voyager","Anduril · Product page","Voyager includes rugged computing, networking and chassis options. The animated displays are a fictional visualization of modular computing. They are not a Voyager enclosure.","https://www.anduril.com/voyager","Linked Displays","Restore continuity across the panels when each control changes a pair of tiles.","Press 1 for left and middle, 2 for middle and right, or 3 for both ends. Follow the dotted ridge."},
            new[]{"Arsenal-1","Anduril · Ohio facility announcement","Anduril describes Arsenal-1 as a manufacturing facility in Ohio. The supplied artwork inspired these repeated bays. The parcel line and its timing are illustrative.","https://www.anduril.com/news/anduril-building-arsenal-1-hyperscale-manufacturing-facility-in-ohio","Returns Desk","Sort returned cases using the number of bars on the package instead of its color.","Ignore the old color stripe. Count the black bars, then select the matching bay with 1, 2 or 3."},
            new[]{"Cable inspection","Project announced · 26 Mar 2023","Anduril announced a Dive-LD project to inspect an existing subsea power cable off Rhode Island. The simulated survey uses invented terrain. This announcement establishes intent, not the result of that project.","https://www.anduril.com/news/anduril-announces-autonomous-undersea-cable-inspection-project"},
            new[]{"ArsenalOS","Software announcement · 17 Jun 2026","Anduril describes manufacturing software connecting design, production and inventory. The factory chapter illustrates the concept of material flow. It does not reproduce the software or its interface.","https://www.anduril.com/news/introducing-arsenalos-tm-anduril-s-digital-manufacturing-backbone"},
            new[]{"BlueChip","Prototype and plan · 27 Oct 2026","Anduril and Qualcomm announced a laptop initiative. Anduril reported working prototypes and a plan to start taking orders in 2027. Product availability is unconfirmed. BlueChip is separate from Voyager.","https://www.anduril.com/news/anduril-and-qualcomm-unveil-bluechip-to-rebuild-american-computer-manufacturing"}
        };
        int WaterLevel=>alternate?5-Min(round,2):3+round;
        float VisitTime(int i)=>alternate?new[]{6.7f,3.5f,4.5f}[i]:5;
        int LandmarkIndex=>alternate?2-gate:gate;
        float SurveyPath(float z){
            float v=Clamp((z+15)/6,0,5);
            int i=Min(4,FloorToInt(v));
            return -SmoothStep(ChapterWorld.Lane(i),ChapterWorld.Lane(i+1),v-i);
        }
        string DisplayTitle=>alternate?portfolio[chapter][4]:active.title;
        string ActivityGoal=>alternate?portfolio[chapter][5]:active.goal;
        string ActivityGuide=>alternate?portfolio[chapter][6]:active.guide;
        int Subject(int row)=>row<12?row:row==12?2:11;
        void SourceKeys(){
            if(Input.GetKeyDown(KeyCode.J)||gpSelect){indexOpen=false;return;}
            if(Input.GetKeyDown(KeyCode.DownArrow)||navY>0){sourceSelection=(sourceSelection+1)%portfolio.Length;fx.Play(3,.16f);}
            if(Input.GetKeyDown(KeyCode.UpArrow)||navY<0){sourceSelection=(sourceSelection+portfolio.Length-1)%portfolio.Length;fx.Play(3,.16f);}
            if(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter)||gpConfirm){OpenSubject(false);return;}
            if(gpSquare&&sourceSelection<=12){OpenSubject(true);return;}
            if(IsPhone){
                float railW=Clamp(W*.34f,270f,340f);
                Rect lr=new Rect(14,82,railW,H-96);
                StepTouchListScroll(lr,ref sourceScroll,Max(0f,portfolio.Length*48f-lr.height));
            }
        }
        void OpenSubject(bool second){
            indexOpen=false;Catalog(Subject(sourceSelection),Lesson.Explore);
            if(alternate!=second)ChangeActivity();
        }
        void Sources(){
            FullBox(Black(.97f));
            if(IsPhone&&!qa&&!filming){
                float railW=Clamp(W*.34f,270f,340f);
                Text("Public references",18,34,26,White,true);
                if(Tool("cross",W-28,34)){indexOpen=false;return;}
                Rect lr=new Rect(14,76,railW,H-90);
                float rowH=48f;
                GUI.BeginGroup(lr);
                for(int i=0;i<portfolio.Length;i++){
                    float iy=i*rowH-sourceScroll;
                    if(iy+rowH<0||iy>lr.height)continue;
                    bool on=sourceSelection==i;
                    if(on)Box(0,iy,railW,rowH-3,A(Orange,.20f));
                    if(on)Box(0,iy,4,rowH-3,Orange);
                    Text(portfolio[i][0],14,iy+rowH*.5f,17,on?Orange:White,on);
                    if(!listSuppressClick&&Click(0,iy,railW,rowH-3))sourceSelection=i;
                }
                GUI.EndGroup();
                float left=railW+36f,rw=W-left-20f;
                Box(railW+20,76,1,H-90,A(White,.16f));
                var row=portfolio[sourceSelection];
                Tech(row[1].ToUpperInvariant(),left,94,Orange,0,14);
                Text(row[0],left,136,34,White,true);
                WrapText(row[2],left,186,rw,18,White,25);
                int n=Subject(sourceSelection);
                float bw=sourceSelection<=12?(rw-12f)*.5f:Min(340f,rw);
                if(ActionButton(left,H-148,bw,syllabus[n].title,true,"arrow",52)){OpenSubject(false);return;}
                if(sourceSelection<=12&&ActionButton(left+bw+12,H-148,bw,portfolio[n][4],false,"arrow",52)){OpenSubject(true);return;}
                if(CanOpenUrls&&ActionButton(left,H-78,Min(300f,rw),"OPEN PUBLIC SOURCE",false,"arrow",48))Application.OpenURL(row[3]);
                return;
            }
            float x=60;
            Text("Public references",x,60,34,White,true);
            Tech("REVIEWED   12 DEC 2026",W-127,58,Gray,2,16);
            if(Tool("cross",W-63,59)){indexOpen=false;return;}
            float dy=(H-240)/15f;
            for(int i=0;i<portfolio.Length;i++){
                float y=148+i*dy+(i>=12?44:0);
                if(i==0||i==12)Tech(i==0?"CHAPTER SOURCES":"ANNOUNCEMENTS & PLANS",x,y-20,Blue,0,14);
                bool on=sourceSelection==i;
                if(on||Hover(x-9,y,341,dy-2))Box(x-10,y,341,dy-2,A(on?Orange:White,.16f));
                if(on)Box(x-10,y,4,dy-2,Orange);
                Text(portfolio[i][0],x+9,y+dy*.5f,17,on?Orange:White,on);
                if(Click(x-9,y,341,dy-2))sourceSelection=i;
            }
            float leftD=459;
            Box(420,124,1,H-190,A(White,.15f));
            var r=portfolio[sourceSelection];
            Tech(r[1].ToUpperInvariant(),leftD,158,Orange,0,16);
            Text(r[0],leftD-2,216,44,White,true);
            WrapText(r[2],leftD,292,Min(876,W-leftD-60),21,White,31);
            Tech(sourceSelection<12?"ILLUSTRATIVE SCENARIOS":"RELATED CHAPTER",leftD,H-296,Blue,0,15);
            int subj=Subject(sourceSelection);
            float cardW=Min(360f,(W-leftD-76f)*.5f);
            if(ActionButton(leftD,H-262,cardW,(PadUI?PadTag(PadSouth):"")+syllabus[subj].title,true,"arrow",58,PadUI)){OpenSubject(false);return;}
            if(sourceSelection<=12){
                if(ActionButton(leftD+cardW+16,H-262,cardW,(PadUI?PadTag(PadWest):"")+portfolio[subj][4],false,"arrow",58)){OpenSubject(true);return;}
            }
            if(CanOpenUrls){
                if(ActionButton(leftD,H-161,327,"OPEN PUBLIC SOURCE",false,"arrow",52))Application.OpenURL(r[3]);
            }else{
                Tech(r[3],leftD,H-138,Gray,0,14);
            }
            Text(PadUI?(PadIsRemote?"SWIPE: SELECT   ·   CLICK: OPEN 3D SCENE   ·   MENU: BACK":"D-PAD: SELECT   ·   "+PadSouth+" / "+PadWest+": OPEN 3D SCENE   ·   "+PadEast+": BACK"):"Selected public information. Announcements describe plans as of their publication dates.",leftD,H-64,16,Gray);
        }
        void ChangeActivity(){
            alternate=!alternate;Catalog(chapter,lesson);
        }
        void ConfigureActivity(){
            BindWater();
            if(chapter==2)model.ShowCable(alternate);
            if(chapter==5&&model.clinics)model.clinics.gameObject.SetActive(alternate);
            if(chapter==11)for(int k=0;k<3;k++)model.returns[k].gameObject.SetActive(alternate);
            if(Trial&&chapter==4&&alternate)battery=85;
        }
    }
}
