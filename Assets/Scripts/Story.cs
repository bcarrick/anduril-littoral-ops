using UnityEngine;
using static UnityEngine.Mathf;
using static Dustfall.Geometry;
namespace Dustfall
{
    public partial class Game
    {
        readonly string[][] storyNotes={
            new[]{"Look down at the water tower. A steeper camera angle hides less of the ground behind the tank.",
                  "Watch the arch as the aircraft moves. The nearby supports appear to move faster than the distant mesa.",
                  "Pause at the reservoir. Orbit to compare the circular roof seen from above with its elliptical side view."},
            new[]{"Above the first pad, the aircraft stands upright. There is no runway on this island.",
                  "Follow the center island. The body turns through a broad arc between cruise and hover.",
                  "Look back from the third island. A crate marks each delivery completed in this illustration."},
            new[]{"The rings mark portions of an imaginary seabed model. The blue water fades toward the horizon.",
                  "Check the same ridge from a low angle and from overhead. Small height changes become easier to see from the side.",
                  "In the challenge, each visited ring fills a map strip. Open the brief with I to see the chart."},
            new[]{"The overhead trolley, suspended model and floating deck are three independent moving objects.",
                  "Freeze the scene from an end view. Compare the alignment of the deck and the long body.",
                  "Look at the deck rails and sea surface. The floating platform rises and falls relative to the fixed pier."},
            new[]{"Daylight increases the simulated supply. The blue cells are grouped on three tilted panels.",
                  "Demand can exceed the current supply. A battery carries unused energy from one part of the day to another.",
                  "With the sun down, each extra unit of service costs stored energy. The challenge uses fictional values."},
            new[]{"The open vehicle carries its field equipment behind the seats. The route links temporary shelters.",
                  "Look across the central road. Each pair of shelters forms a choice in the delivery challenge.",
                  "The last shelter illustrates a mobile team reaching a location without a permanent office."},
            new[]{"The tabletop turns elevation into visible relief. Each route crosses a different part of the valley.",
                  "During the high-water stage, submerged segments break the visible path. Try a lower camera angle.",
                  "As water recedes, previously hidden connections reappear. The route labels use fictional height units."},
            new[]{"Each moving vehicle represents a separate entity. The three destinations stay fixed while the team travels.",
                  "A trip temporarily occupies a vehicle. Different vehicles can carry separate parcels at the same time.",
                  "A returned vehicle becomes available again. The challenge asks you to coordinate overlapping journeys."},
            new[]{"The curved white housing sits just above the wheelhouse. Notice the taller arch rising behind it.",
                  "The boat rolls gently. The distant lighthouse provides a fixed vertical line for comparison.",
                  "Open the reference photos to compare the boat and tripod views. Look at the change in the support below the housing."},
            new[]{"The two pale bands stand out in the broadside view. The dock photos show how far apart they appear from above.",
                  "Orbit toward one end. Perspective makes the near band look wider while the far band becomes harder to see.",
                  "The display stand and coral belong to this scene. Open the photos to compare the model with the object on shore."},
            new[]{"The illustrated case holds three separate display tiles. Each carries a section of the same landscape.",
                  "Watch the tiles align. A continuous ridge is easier to read when adjacent panels use the same vertical scale.",
                  "The brief establishes the idea of modular field computing. This arrangement and its map puzzle are fictional."},
            new[]{"The parcel enters on a single conveyor. The stripe color and number of bars identify the receiving bay.",
                  "A carriage moves sideways to connect one incoming belt to three outgoing belts. Orbit above the line to see the layout.",
                  "Watch the empty carriage return to center. Repeated numbered bays come from the factory reference images."}
        };
        void StoryNote(float x)
        {
            int n=FloorToInt(Phase*3);
            float y=IsPhone?H-240:H-400;
            Tech("SCENE   /   0"+(n+1)+" OF 03",x,y,Blue,0,14);
            for(int j=0;j<3;j++){
                float left=x+177+j*53;
                Box(left,y-3,46,6,j==n?Blue:A(White,.42f));
                if(Click(left-2,y-14,50,28)){story=4+j*8;Pose(0);}
            }
            WrapText(alternate?ActivityGuide:storyNotes[chapter][n],x,y+34,IsPhone?Min(400f,W*.44f):337,IsPhone?15:17,White,IsPhone?21:23);
        }
        void StripChart(float x,float y){
            for(int k=0;k<6;k++){
                bool ok=(flags&(1<<k))!=0;
                Box(x+49*k,y,45,53,A(Blue,ok?.56f:.085f));
                if(ok)for(int j=0;j<9;j++){
                    float h=14+10*Sin((k*9+j)*.33f)+4*Cos(j*.5f);
                    Box(x+49*k+j*5,y+50-h,4,h,Blue);
                }
                Tech((k+1).ToString(),x+49*k+22,y+11,White,1);
            }
        }
    }
}
