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
            if(Input.GetKeyDown(KeyCode.J))indexOpen=false;
            if(Input.GetKeyDown(KeyCode.DownArrow))sourceSelection=(sourceSelection+1)%portfolio.Length;
            if(Input.GetKeyDown(KeyCode.UpArrow))sourceSelection=(sourceSelection+portfolio.Length-1)%portfolio.Length;
            if(Input.GetKeyDown(KeyCode.Return))OpenSubject(false);
        }
        void OpenSubject(bool second){
            indexOpen=false;Catalog(Subject(sourceSelection),Lesson.Explore);
            if(alternate!=second)ChangeActivity();
        }
        void Sources(){
            Box(0,0,W,H,Black(.97f));
            float x=60;
            Text("Public references",x,66,34,White,true);
            Tech("REVIEWED   12 DEC 2026",W-127,64,Gray,2,16);
            if(Tool("cross",W-63,65)){indexOpen=false;return;}
            float dy=(H-240)/15f;
            for(int i=0;i<portfolio.Length;i++){
                float y=152+i*dy+(i>=12?50:0);
                if(i==0||i==12)Tech(i==0?"CHAPTER SOURCES":"ANNOUNCEMENTS & PLANS",x,y-22,Blue,0,14);
                bool on=sourceSelection==i;
                if(on||Hover(x-9,y,341,dy-2))Box(x-10,y,341,dy-2,A(on?Orange:White,.15f));
                Text(portfolio[i][0],x+9,y+dy*.5f,18,on?Orange:White,on);
                if(Click(x-9,y,341,dy-2))sourceSelection=i;
            }
            float left=459;
            Box(420,128,1,H-196,A(White,.15f));
            var row=portfolio[sourceSelection];
            Tech(row[1].ToUpperInvariant(),left,164,Orange,0,17);
            Text(row[0],left-2,224,47,White,true);
            WrapText(row[2],left,307,Min(876,W-left-70),23,White,33);
            Tech(sourceSelection<12?"ILLUSTRATIVE SCENARIOS":"RELATED CHAPTER",left,494,Blue,0,16);
            int n=Subject(sourceSelection);
            if(ActionButton(left,534,360,syllabus[n].title,true,"arrow")){OpenSubject(false);return;}
            if(sourceSelection<=12){
                if(ActionButton(left+376,534,360,portfolio[n][4],false,"arrow")){OpenSubject(true);return;}
            }
            if(ActionButton(left,H-161,327,"OPEN PUBLIC SOURCE",false,"arrow",52))Application.OpenURL(row[3]);
            Text("Selected public information. Announcements describe plans as of their publication dates.",left,H-67,17,Gray);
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
