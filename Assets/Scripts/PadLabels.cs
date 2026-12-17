using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Dustfall
{
    public partial class Game
    {
        // Controller family used to pick button labels. Uses the new Input System (activeInputHandler = Both).
        enum PadKind { PlayStation, Xbox, Remote }

        static PadKind KindOf(Gamepad g)
        {
            if (g == null || IsSiriOrMicroRemote(g)) return PadKind.Remote;
            if (g is UnityEngine.InputSystem.DualShock.DualShockGamepad) return PadKind.PlayStation;
            var d = g.description;
            string n = ((g.name ?? "") + " " + (g.displayName ?? "") + " " + (g.layout ?? "") + " " + (d.manufacturer ?? "") + " " + (d.product ?? "")).ToLowerInvariant();
            if (n.Contains("dualsense") || n.Contains("dualshock") || n.Contains("wireless controller") || n.Contains("playstation") || n.Contains("sony"))
                return PadKind.PlayStation;
            return PadKind.Xbox; // Xbox / XInput and generic MFi controllers use letter labels
        }

        PadKind Pad => KindOf(ActiveGamepad());
        bool PadIsRemote => PadUI && Pad == PadKind.Remote;

        // Face buttons by physical position
        string PadSouth { get { switch (Pad) { case PadKind.PlayStation: return "✕"; case PadKind.Xbox: return "A"; default: return "CLICK"; } } }
        string PadEast  { get { switch (Pad) { case PadKind.PlayStation: return "○"; case PadKind.Xbox: return "B"; default: return "MENU"; } } }
        string PadWest  { get { switch (Pad) { case PadKind.PlayStation: return "□"; case PadKind.Xbox: return "X"; default: return ""; } } }
        string PadNorth { get { switch (Pad) { case PadKind.PlayStation: return "△"; case PadKind.Xbox: return "Y"; default: return ""; } } }
        // Shoulders, triggers, stick clicks
        string PadL1 { get { return Pad == PadKind.PlayStation ? "L1" : Pad == PadKind.Xbox ? "LB" : ""; } }
        string PadR1 { get { return Pad == PadKind.PlayStation ? "R1" : Pad == PadKind.Xbox ? "RB" : ""; } }
        string PadL2 { get { return Pad == PadKind.PlayStation ? "L2" : Pad == PadKind.Xbox ? "LT" : ""; } }
        string PadR2 { get { return Pad == PadKind.PlayStation ? "R2" : Pad == PadKind.Xbox ? "RT" : ""; } }
        string PadL3 { get { return Pad == PadKind.PlayStation ? "L3" : Pad == PadKind.Xbox ? "LS" : ""; } }
        string PadR3 { get { return Pad == PadKind.PlayStation ? "R3" : Pad == PadKind.Xbox ? "RS" : ""; } }
        // Center buttons: DualSense Create / Options, Xbox View / Menu
        string PadSelect { get { return Pad == PadKind.PlayStation ? "CREATE" : Pad == PadKind.Xbox ? "VIEW" : ""; } }
        string PadStart  { get { return Pad == PadKind.PlayStation ? "OPTIONS" : Pad == PadKind.Xbox ? "MENU" : "PLAY/PAUSE"; } }
        string PadName   { get { return Pad == PadKind.PlayStation ? "PLAYSTATION CONTROLLER" : Pad == PadKind.Xbox ? "CONTROLLER" : "SIRI REMOTE"; } }

        // Challenge action (south face button or right trigger); Siri Remote click.
        string PadAction => PadIsRemote ? "CLICK" : PadSouth+" / "+PadR2;
        // Steering / orbiting left-right.
        string PadSteer => PadIsRemote ? "SWIPE LEFT / RIGHT" : "LEFT STICK / D-PAD";

        // Glyph followed by a separator; empty when the current controller has no such button label.
        static string PadTag(string glyph, string sep = "   ") => string.IsNullOrEmpty(glyph) ? "" : glyph + sep;

        // Menu focus highlight helpers (TV-visible).
        static float FocusPulse => 0.55f + 0.45f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4.5f));
        void FocusRing(float x, float y, float w, float h)
        {
            const float t = 5f, gap = 3f;
            Border(x - gap - t, y - gap - t, w + 2 * (gap + t), h + 2 * (gap + t), A(White, FocusPulse), t);
        }

        // Lesson / activity instructions, rewritten for the active input device.
        // Keyboard/mouse keeps the authored text; gamepad, Siri Remote and touch get matching wording.
        string InputGuide => PadUI || TouchUI ? GuideForInput(chapter, alternate, ActivityGuide) : ActivityGuide;

        string GuideForInput(int ch, bool alt, string original)
        {
            bool touch = TouchUI && !PadUI;
            bool remote = PadIsRemote;
            string act = remote ? "click the touch surface" : "press "+PadSouth+" or pull "+PadR2;
            string Act = remote ? "Click the touch surface" : "Press "+PadSouth+" or pull "+PadR2;
            string hold = remote ? "Hold the click on the touch surface" : "Hold "+PadSouth+" or "+PadR2;
            string steer = remote ? "Swipe left or right on the touch surface" : "Steer with the left stick or D-pad";
            string orbit = remote ? "Swipe on the touch surface to orbit" : "Use the right stick (or left stick / D-pad) to orbit";
            string three = PadWest+", "+PadSouth+" or "+PadNorth;
            string pick3 = remote ? "Use the on-screen choice buttons" : "Press "+three;
            string lr = remote ? "Swipe left or right" : "Press "+PadWest+" / "+PadL1+" for left or "+PadSouth+" / "+PadR1+" for right";
            string bays = remote ? "Swipe left or right, or use the on-screen bay buttons," : "Use the left stick, "+PadL1+" / "+PadR1+", or "+three+",";
            switch (ch + (alt ? 100 : 0))
            {
                case 0: return touch ? "Tap CAPTURE PHOTO when the photo window opens. Each landmark counts once."
                                     : Act+" when the photo window opens. Each landmark counts once.";
                case 100: return touch ? "Tap CAPTURE PHOTO as each landmark comes into view. The return pass runs in the opposite direction."
                                       : Act+" as each landmark comes into view. The return pass runs in the opposite direction.";
                case 1: return touch ? "Hold HOLD TO HOVER over a pad for one second. Release to continue."
                                     : hold+" over a pad to hover for one second. Release to continue.";
                case 101: return touch ? "Hold HOLD TO COLLECT above each case for 1.5 seconds. Release to continue down the island chain."
                                       : hold+" above each case for 1.5 seconds. Release to continue down the island chain.";
                case 2: return touch ? "Hold LEFT or RIGHT through the cyan rings. Missed rings return on the next pass."
                                     : steer+" through the cyan rings. Missed rings return on the next pass.";
                case 102: return touch ? "Hold LEFT or RIGHT to stay above the cable. Each blue ring marks a section of the survey."
                                       : steer+" to stay above the cable. Each blue ring marks a section of the survey.";
                case 3: return touch ? "Tap ALIGN CRANE inside the cyan window. One match each for slide, lift and settle."
                                     : Act+" inside the cyan window. One match each for slide, lift and settle.";
                case 103: return touch ? "Tap ALIGN CRANE when the white marker crosses the center band. Watch for a change of rhythm."
                                       : Act+" when the white marker crosses the center band. Watch for a change of rhythm.";
                case 4: case 104: case 6: case 106: case 7: case 107:
                    if (touch) return original.Replace("Select 1 ECO, 2 NORMAL or 3 HIGH", "Tap ECO, NORMAL or HIGH")
                                              .Replace("Choose 1 ECO, 2 NORMAL or 3 HIGH", "Tap ECO, NORMAL or HIGH")
                                              .Replace("Select 1, 2 or 3", "Tap 1, 2 or 3").Replace("Use 1, 2 or 3", "Tap 1, 2 or 3")
                                              .Replace("Press 1, 2 or 3", "Tap 1, 2 or 3");
                    return original.Replace("Select 1 ECO, 2 NORMAL or 3 HIGH", pick3+" for ECO, NORMAL or HIGH")
                                   .Replace("Choose 1 ECO, 2 NORMAL or 3 HIGH", pick3+" for ECO, NORMAL or HIGH")
                                   .Replace("Select 1, 2 or 3", pick3).Replace("Use 1, 2 or 3", pick3)
                                   .Replace("Press 1, 2 or 3", pick3);
                case 5: case 105:
                    if (touch) return original.Replace("Select 1 LEFT or 2 RIGHT", "Tap LEFT or RIGHT").Replace("Choose 1 LEFT or 2 RIGHT", "Tap LEFT or RIGHT");
                    return original.Replace("Select 1 LEFT or 2 RIGHT", lr.Substring(0,1).ToUpperInvariant()+lr.Substring(1)+" for LEFT or RIGHT")
                                   .Replace("Choose 1 LEFT or 2 RIGHT", lr.Substring(0,1).ToUpperInvariant()+lr.Substring(1)+" for LEFT or RIGHT");
                case 8: return touch ? "Drag to orbit. Frame each lighthouse beside the dome and tap CAPTURE PHOTO."
                                     : orbit+". Frame each lighthouse beside the dome and "+act+".";
                case 108: return touch ? "Drag to orbit and pinch out for a wider view. Tap CAPTURE PHOTO to capture each composition."
                                       : orbit+(remote ? "" : ", and pull "+PadL2+" to zoom back")+". "+Act+" to capture each composition.";
                case 9: return touch ? "Drag to orbit. Pinch to zoom. Tap CAPTURE PHOTO to photograph the requested view."
                                     : orbit+(remote ? "" : ". Pull "+PadL2+" / "+PadR2+" to zoom")+". "+Act+" to photograph the requested view.";
                case 109: return touch ? "Drag to orbit. Pinch for framing and tap CAPTURE PHOTO for each of the three new angles."
                                       : orbit+(remote ? "" : ". Pull "+PadL2+" / "+PadR2+" for framing")+". "+Act+" for each of the three new angles.";
                case 10: return touch ? "Tap PANEL 1, 2 or 3 to flip each corresponding tile until the ridge follows the white guide."
                                      : pick3+" to flip each corresponding tile until the ridge follows the white guide.";
                case 110: return touch ? "Tap left and middle, middle and right, or both ends. Follow the dotted ridge."
                                       : (remote ? "Tap" : "Press")+" "+(remote ? "the on-screen buttons" : three)+" for left and middle, middle and right, or both ends. Follow the dotted ridge.";
                case 11: return touch ? "Tap a bay, or slide with the on-screen controls, to choose a bay. Match the parcel stripe to the bay light."
                                      : bays+" to choose a bay. Match the parcel stripe to the bay light.";
                case 111: return touch ? "Ignore the old color stripe. Count the black bars, then tap the matching bay."
                                       : "Ignore the old color stripe. Count the black bars, then choose the matching bay: "+(remote ? "swipe left or right or tap a bay" : "left stick, "+PadL1+" / "+PadR1+", or "+three)+".";
            }
            return original;
        }
    }
}
