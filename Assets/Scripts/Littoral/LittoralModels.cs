using UnityEngine;
using static UnityEngine.Mathf;

namespace Dustfall.Littoral
{
    /// <summary>
    /// High-detail mechanical military hardware & naval craft models built with compound-curved
    /// Albacore spline hulls, NACA hydrofoil sails/planes/propellers, recessed ballast vents,
    /// sonar arrays, raked armored wheelhouses, interior illuminated consoles, and underwater spotlights.
    /// </summary>
    public static class LittoralModels
    {
        static readonly Color AnechoicBlack = new Color(0.11f, 0.12f, 0.14f, 1f);
        static readonly Color Gunmetal      = new Color(0.20f, 0.22f, 0.25f, 1f);
        static readonly Color HullSlate     = new Color(0.24f, 0.27f, 0.30f, 1f);
        static readonly Color MarineGrey    = new Color(0.56f, 0.59f, 0.61f, 1f);
        static readonly Color MarineWhite   = new Color(0.76f, 0.78f, 0.77f, 1f);
        static readonly Color DesertTan     = new Color(0.48f, 0.43f, 0.35f, 1f);
        static readonly Color Alloy         = new Color(0.48f, 0.51f, 0.54f, 1f);
        static readonly Color BronzeProp    = new Color(0.46f, 0.36f, 0.20f, 1f);
        static readonly Color VentShadow    = new Color(0.04f, 0.045f, 0.055f, 1f);
        static readonly Color DarkGlass     = new Color(0.05f, 0.08f, 0.11f, 1f);
        static readonly Color AccentNeon    = new Color(0.74f, 0.85f, 0.16f, 1f);
        static readonly Color DiveCrimson   = new Color(0.46f, 0.13f, 0.11f, 1f);
        static readonly Color PortRed       = new Color(1.00f, 0.18f, 0.12f, 0.0f);
        static readonly Color StbdGreen     = new Color(0.16f, 0.96f, 0.46f, 0.0f);
        static readonly Color StrobeAmber   = new Color(1.00f, 0.68f, 0.18f, 0.0f);
        static readonly Color ConsoleCyan   = new Color(0.22f, 0.86f, 0.78f, 0.0f);
        static readonly Color HeadlightLED  = new Color(0.88f, 0.96f, 1.00f, 0.0f);
        static readonly Color ExhaustGlow   = new Color(1.00f, 0.54f, 0.18f, 0.0f);

        /// <summary>
        /// HERO ASSET: High-detail 20m Dive-XL Extra-Large Autonomous Submarine.
        /// Compound Albacore spline hull, recessed ballast flood vents, conformal flank sonar arrays,
        /// NACA hydrofoil conning sail with fairwater planes, EO/SATCOM masts, shrouded 7-blade skewed propeller,
        /// dorsal recovery hatches, lifting padeyes, and live dual underwater LED spotlights.
        /// </summary>
        public static GameObject CreateDiveXL(Material mat, Transform parent)
        {
            var g = new SmoothMesh();

            // 1. Compound-curved Albacore teardrop submarine pressure hull (18 stations x 48 radial segments)
            float[] z = { -9.4f, -8.8f, -7.8f, -6.4f, -4.8f, -3.0f, -1.0f, 1.0f, 3.0f, 4.8f, 6.2f, 7.2f, 8.0f, 8.6f, 9.05f, 9.35f, 9.52f };
            float[] r = {  0.14f, 0.34f, 0.62f, 0.94f, 1.18f, 1.30f, 1.34f, 1.34f, 1.34f, 1.31f, 1.24f, 1.12f, 0.94f, 0.70f, 0.44f, 0.20f, 0.02f };
            var cols = new Color[z.Length];
            for (int i = 0; i < z.Length; i++)
                cols[i] = (i == 13 || i == 14) ? Gunmetal : (i % 4 == 0 ? new Color(0.09f, 0.10f, 0.12f, 1f) : AnechoicBlack);
            g.SmoothLatheZ(z, r, cols, 48, 1.06f, 0.32f);

            // 2. Raised flat dorsal casing deck running along the spine (gives authentic modern submarine silhouette!)
            g.Box(new Vector3(0, 1.22f, 0.4f), new Vector3(1.12f, 0.34f, 11.4f), Gunmetal);
            // Tapered forward & aft casing fairings
            g.Box(new Vector3(0, 1.16f, 6.55f), new Vector3(0.92f, 0.24f, 1.6f), Gunmetal, Quaternion.Euler(14f, 0, 0));
            g.Box(new Vector3(0, 1.14f, -5.65f), new Vector3(0.84f, 0.24f, 1.5f), Gunmetal, Quaternion.Euler(-15f, 0, 0));

            // 3. Recessed hull free-flood ballast vent louvers & conformal flank sonar array bars (port & starboard)
            for (int s = -1; s <= 1; s += 2)
            {
                // Conformal flank passive sonar array fairing along lower mid-hull
                g.Box(new Vector3(s * 1.28f, -0.32f, 0.6f), new Vector3(0.16f, 0.36f, 7.6f), HullSlate);
                g.Box(new Vector3(s * 1.35f, -0.32f, 0.6f), new Vector3(0.05f, 0.22f, 7.2f), VentShadow);

                // Row of 14 recessed ballast flood-port vents along upper casing flank
                for (int k = 0; k < 14; k++)
                {
                    float vz = -4.2f + k * 0.72f;
                    g.Box(new Vector3(s * 0.60f, 1.22f, vz), new Vector3(0.06f, 0.14f, 0.42f), VentShadow);
                }
                // Lower hull hydro-trim vents & sacrificial zinc anodes
                for (int k = 0; k < 5; k++)
                {
                    float vz = -3.4f + k * 1.95f;
                    g.Box(new Vector3(s * 1.24f, 0.48f, vz), new Vector3(0.09f, 0.16f, 0.56f), VentShadow);
                    g.Box(new Vector3(s * 1.33f, 0.18f, vz + 0.5f), new Vector3(0.06f, 0.08f, 0.24f), Alloy);
                }
                // Hull weld rib bands & heavy lifting padeyes (for harbor crane handling!)
                g.SmoothTube(new Vector3(s * 0.42f, 1.40f, 4.4f), new Vector3(s * 0.42f, 1.56f, 4.4f), 0.08f, 0.08f, Alloy, 12);
                g.SmoothTube(new Vector3(s * 0.42f, 1.40f, -3.2f), new Vector3(s * 0.42f, 1.56f, -3.2f), 0.08f, 0.08f, Alloy, 12);
                // Recessed bow acoustic windows & LED illuminators
                g.Box(new Vector3(s * 0.44f, 0.12f, 8.65f), new Vector3(0.18f, 0.18f, 0.12f), HeadlightLED, Quaternion.Euler(0, s * 28f, 0));
            }

            // 4. Dorsal escape/payload hatches with bolted coaming rings & handwheels
            float[] hatchZ = { 5.0f, -1.8f, -4.0f };
            foreach (float hz in hatchZ)
            {
                g.SmoothTube(new Vector3(0, 1.36f, hz), new Vector3(0, 1.54f, hz), 0.44f, 0.42f, HullSlate, 24);
                g.SmoothTube(new Vector3(0, 1.54f, hz), new Vector3(0, 1.59f, hz), 0.38f, 0.34f, Gunmetal, 24);
                g.SmoothTube(new Vector3(0, 1.59f, hz), new Vector3(0, 1.65f, hz), 0.16f, 0.16f, Alloy, 16);
            }

            // 5. Sculpted NACA Hydrofoil Conning Sail / Fairwater (NOT a rectangle!)
            g.Hydrofoil(new Vector3(0, 1.30f, 2.2f), new Vector3(0, 3.05f, 2.0f), Vector3.forward, 3.25f, 2.55f, 0.24f, Gunmetal, 20);
            // Sail bridge recess collar & navigation lights
            g.Box(new Vector3(0, 3.04f, 2.55f), new Vector3(0.46f, 0.14f, 0.62f), VentShadow);
            g.Box(new Vector3(-0.34f, 2.78f, 2.85f), new Vector3(0.08f, 0.12f, 0.14f), PortRed);
            g.Box(new Vector3( 0.34f, 2.78f, 2.85f), new Vector3(0.08f, 0.12f, 0.14f), StbdGreen);

            // Retractable masts rising from sail: optical EO/IR periscope, SATCOM radome, snorkel intake, whip antenna
            g.SmoothTube(new Vector3(0, 3.02f, 2.45f), new Vector3(0, 4.45f, 2.45f), 0.085f, 0.068f, Alloy, 16);
            g.Box(new Vector3(0, 4.48f, 2.52f), new Vector3(0.18f, 0.24f, 0.28f), Gunmetal);
            g.Box(new Vector3(0, 4.48f, 2.66f), new Vector3(0.12f, 0.14f, 0.04f), DarkGlass);
            g.SmoothTube(new Vector3(-0.14f, 3.02f, 1.85f), new Vector3(-0.14f, 3.95f, 1.85f), 0.065f, 0.055f, Gunmetal, 14);
            g.SmoothDome(new Vector3(-0.14f, 3.95f, 1.85f), 0.14f, 1.1f, MarineGrey, 16, 8);
            g.SmoothTube(new Vector3(0.14f, 3.02f, 1.45f), new Vector3(0.14f, 4.85f, 1.45f), 0.025f, 0.012f, Alloy, 8);
            g.SmoothDome(new Vector3(0.14f, 4.86f, 1.45f), 0.07f, 1.0f, StrobeAmber, 10, 6);

            // Fairwater hydrofoil diving planes on both sides of the sail
            g.Hydrofoil(new Vector3(-0.26f, 2.35f, 2.4f), new Vector3(-1.45f, 2.35f, 2.25f), Vector3.forward, 0.92f, 0.56f, 0.16f, HullSlate, 14);
            g.Hydrofoil(new Vector3( 0.26f, 2.35f, 2.4f), new Vector3( 1.45f, 2.35f, 2.25f), Vector3.forward, 0.92f, 0.56f, 0.16f, HullSlate, 14);

            // 6. Cruciform tapered NACA hydrofoil stern stabilizers & rudder
            g.Hydrofoil(new Vector3(0,  0.42f, -7.7f), new Vector3(0,  1.88f, -8.05f), Vector3.forward, 1.42f, 0.88f, 0.15f, Gunmetal, 16);
            g.Hydrofoil(new Vector3(0, -0.42f, -7.7f), new Vector3(0, -1.78f, -8.05f), Vector3.forward, 1.42f, 0.88f, 0.15f, Gunmetal, 16);
            g.Hydrofoil(new Vector3(-0.42f, 0, -7.7f), new Vector3(-1.88f, 0, -8.05f), Vector3.forward, 1.42f, 0.88f, 0.15f, Gunmetal, 16);
            g.Hydrofoil(new Vector3( 0.42f, 0, -7.7f), new Vector3( 1.88f, 0, -8.05f), Vector3.forward, 1.42f, 0.88f, 0.15f, Gunmetal, 16);

            // 7. Hydrodynamic Kort shroud pump-jet ring nozzle + 7-blade skewed marine propeller
            g.ShroudRing(new Vector3(0, 0, -9.15f), 0.58f, 0.72f, 0.92f, Gunmetal, 36);
            g.SmoothTube(new Vector3(0, 0, -9.72f), new Vector3(0, 0, -8.85f), 0.12f, 0.24f, BronzeProp, 20);
            for (int b = 0; b < 7; b++)
            {
                float a = b * (PI * 2f / 7f);
                Vector3 radial = new Vector3(Cos(a), Sin(a), 0f);
                Vector3 tangent = new Vector3(-Sin(a), Cos(a), 0.48f).normalized;
                g.Hydrofoil(new Vector3(0, 0, -9.25f) + radial * 0.14f, new Vector3(0, 0, -9.32f) + radial * 0.55f, tangent, 0.28f, 0.16f, 0.14f, BronzeProp, 10);
            }

            var go = g.CreateObject("DiveXL", mat, parent, true, false);
            AttachUnderwaterSpotlight(go.transform, new Vector3(0f, 0.15f, 9.4f), new Color(0.62f, 0.92f, 1.0f), 42f, 18f);
            return go;
        }

        /// <summary>
        /// HERO ASSET: High-detail Dive-LD Deep-Sea Survey & Recon AUV with recessed side-scan sonar,
        /// bow optical camera + live LED spotlight, dorsal recovery bail, NACA cruciform fins & shrouded 5-blade prop.
        /// </summary>
        public static GameObject CreateDiveLD(Material mat, Transform parent)
        {
            var g = new SmoothMesh();
            float[] z = { -3.35f, -3.0f, -2.4f, -1.6f, -0.5f, 0.8f, 1.8f, 2.45f, 2.88f, 3.12f, 3.24f };
            float[] r = {  0.08f,  0.22f, 0.38f, 0.50f, 0.54f, 0.54f, 0.52f, 0.44f, 0.30f, 0.14f, 0.02f };
            var cols = new Color[z.Length];
            for (int i = 0; i < z.Length; i++)
                cols[i] = i >= 7 ? DiveCrimson : (i <= 2 ? Gunmetal : AnechoicBlack);
            g.SmoothLatheZ(z, r, cols, 40, 0.94f, 0.45f);

            // Dorsal hydro-casing, acoustic modem mast & recovery lifting bail
            g.Box(new Vector3(0, 0.46f, 0.25f), new Vector3(0.42f, 0.14f, 3.2f), Gunmetal);
            g.SmoothTube(new Vector3(0, 0.52f, 0.65f), new Vector3(0, 0.82f, 0.65f), 0.045f, 0.04f, Alloy, 14);
            g.SmoothDome(new Vector3(0, 0.82f, 0.65f), 0.08f, 1.0f, StrobeAmber, 14, 8);
            g.Beam(new Vector3(0, 0.52f, -0.35f), new Vector3(0, 0.72f, -0.55f), 0.04f, Alloy);
            g.Beam(new Vector3(0, 0.72f, -0.55f), new Vector3(0, 0.52f, -0.95f), 0.04f, Alloy);

            // Recessed side-scan sonar panels & forward optical/LED survey window
            for (int s = -1; s <= 1; s += 2)
            {
                g.Box(new Vector3(s * 0.51f, -0.14f, 0.35f), new Vector3(0.08f, 0.18f, 2.2f), HullSlate);
                g.Box(new Vector3(s * 0.54f, -0.14f, 0.35f), new Vector3(0.03f, 0.11f, 2.0f), VentShadow);
                g.Box(new Vector3(s * 0.22f, -0.18f, 2.86f), new Vector3(0.11f, 0.11f, 0.08f), HeadlightLED);
            }
            g.SmoothDome(new Vector3(0, -0.44f, 1.45f), 0.15f, -0.8f, DarkGlass, 18, 8);

            // Cruciform NACA hydrofoil stern control fins + shrouded 5-blade propulsor
            g.Hydrofoil(new Vector3(0,  0.18f, -2.55f), new Vector3(0,  0.88f, -2.75f), Vector3.forward, 0.58f, 0.34f, 0.15f, DiveCrimson, 14);
            g.Hydrofoil(new Vector3(0, -0.18f, -2.55f), new Vector3(0, -0.88f, -2.75f), Vector3.forward, 0.58f, 0.34f, 0.15f, DiveCrimson, 14);
            g.Hydrofoil(new Vector3(-0.18f, 0, -2.55f), new Vector3(-0.88f, 0, -2.75f), Vector3.forward, 0.58f, 0.34f, 0.15f, DiveCrimson, 14);
            g.Hydrofoil(new Vector3( 0.18f, 0, -2.55f), new Vector3( 0.88f, 0, -2.75f), Vector3.forward, 0.58f, 0.34f, 0.15f, DiveCrimson, 14);
            g.ShroudRing(new Vector3(0, 0, -3.22f), 0.28f, 0.35f, 0.44f, Gunmetal, 28);
            for (int b = 0; b < 5; b++)
            {
                float a = b * (PI * 2f / 5f);
                Vector3 rad = new Vector3(Cos(a), Sin(a), 0f);
                Vector3 tan = new Vector3(-Sin(a), Cos(a), 0.45f).normalized;
                g.Hydrofoil(new Vector3(0, 0, -3.24f) + rad * 0.07f, new Vector3(0, 0, -3.28f) + rad * 0.26f, tan, 0.14f, 0.09f, 0.14f, BronzeProp, 8);
            }

            var go = g.CreateObject("DiveLD", mat, parent, true, false);
            AttachUnderwaterSpotlight(go.transform, new Vector3(0f, -0.1f, 3.25f), new Color(0.68f, 0.94f, 1.0f), 46f, 28f);
            return go;
        }

        /// <summary>
        /// HERO ASSET: 14m Naval Interceptor Patrol Boat with RIB sponson collar, raked armored wheelhouse,
        /// glowing interior radar screens, sculpted twin 350HP outboards, roof searchlight, open-array radar,
        /// and multi-tiered smooth Wisp 360° Passive IR turret.
        /// </summary>
        public static GameObject CreateWispPatrolBoat(Material mat, Transform parent, out Transform deckCamAnchor)
        {
            var g = new SmoothMesh();

            // 1. Deep-V flared naval hull with heavy spray chines
            Vector3[][] hull =
            {
                new[]{ new Vector3(-1.88f, 1.05f, -6.2f), new Vector3(-1.74f, 0.04f, -6.2f), new Vector3(0, -0.76f, -6.2f), new Vector3(1.74f, 0.04f, -6.2f), new Vector3(1.88f, 1.05f, -6.2f) },
                new[]{ new Vector3(-2.08f, 1.12f, -3.0f), new Vector3(-1.92f, -0.02f, -3.0f), new Vector3(0, -0.88f, -3.0f), new Vector3(1.92f, -0.02f, -3.0f), new Vector3(2.08f, 1.12f, -3.0f) },
                new[]{ new Vector3(-2.08f, 1.24f,  0.5f), new Vector3(-1.86f, -0.06f,  0.5f), new Vector3(0, -0.94f,  0.5f), new Vector3(1.86f, -0.06f,  0.5f), new Vector3(2.08f, 1.24f,  0.5f) },
                new[]{ new Vector3(-1.66f, 1.50f,  3.8f), new Vector3(-1.34f,  0.08f,  3.8f), new Vector3(0, -0.78f,  3.8f), new Vector3(1.34f,  0.08f,  3.8f), new Vector3(1.66f, 1.50f,  3.8f) },
                new[]{ new Vector3(-0.36f, 1.82f,  6.9f), new Vector3(-0.24f,  0.46f,  6.9f), new Vector3(0, -0.20f,  6.9f), new Vector3(0.24f,  0.46f,  6.9f), new Vector3(0.36f, 1.82f,  6.9f) },
                new[]{ new Vector3(0f, 1.92f, 7.7f), new Vector3(0f, 0.84f, 7.7f), new Vector3(0f, 0.16f, 7.7f), new Vector3(0f, 0.84f, 7.7f), new Vector3(0f, 1.92f, 7.7f) }
            };
            g.LoftSection(hull, HullSlate);

            // Closed armored stern transom, deck plates, raised deck hatches, aft towing bitt & cleats
            g.Box(new Vector3(0, 1.08f, -0.3f), new Vector3(3.68f, 0.22f, 11.4f), Gunmetal);
            g.Box(new Vector3(0, 0.42f, -6.12f), new Vector3(3.60f, 1.48f, 0.28f), HullSlate);
            g.Box(new Vector3(0, 1.38f, -5.82f), new Vector3(3.56f, 0.48f, 0.36f), MarineGrey);
            g.Box(new Vector3(0, 1.24f, -3.8f), new Vector3(1.65f, 0.12f, 1.45f), HullSlate); // Engine inspection hatch
            g.SmoothTube(new Vector3(0, 1.18f, -5.1f), new Vector3(0, 1.88f, -5.1f), 0.11f, 0.11f, Alloy, 14); // Heavy tow bitt
            g.SmoothTube(new Vector3(-0.32f, 1.66f, -5.1f), new Vector3(0.32f, 1.66f, -5.1f), 0.06f, 0.06f, Alloy, 12);

            // Segmented heavy-duty black RIB sponson tubes, chafe bands, grab-ropes & twin sculpted 350HP outboards
            for (int s = -1; s <= 1; s += 2)
            {
                g.SmoothTube(new Vector3(s * 2.02f, 1.16f, -6.1f), new Vector3(s * 2.02f, 1.28f, 0.6f), 0.28f, 0.28f, AnechoicBlack, 20);
                g.SmoothTube(new Vector3(s * 2.02f, 1.28f, 0.6f), new Vector3(s * 0.28f, 1.84f, 7.15f), 0.28f, 0.20f, AnechoicBlack, 20);
                // Sponson rub-strake reinforcement bands
                for (int k = -5; k <= 3; k += 2)
                    g.SmoothTube(new Vector3(s * 2.02f, 1.22f, k), new Vector3(s * 2.02f, 1.22f, k + 0.16f), 0.295f, 0.295f, Gunmetal, 18);

                // Sculpted 350HP twin marine outboards (tapered aerodynamic cowling + mid-leg + torpedo gearcase + skeg + prop!)
                float ox = s * 0.72f;
                g.Box(new Vector3(ox, 1.48f, -6.58f), new Vector3(0.46f, 0.76f, 0.72f), AnechoicBlack);
                g.Box(new Vector3(ox, 1.86f, -6.52f), new Vector3(0.42f, 0.16f, 0.62f), Gunmetal, Quaternion.Euler(10f, 0, 0));
                g.Box(new Vector3(ox, 1.54f, -6.96f), new Vector3(0.32f, 0.28f, 0.08f), HullSlate); // Cowling air intake louver
                g.Hydrofoil(new Vector3(ox, 1.12f, -6.58f), new Vector3(ox, 0.18f, -6.62f), Vector3.forward, 0.44f, 0.28f, 0.35f, Gunmetal, 12);
                g.SmoothTube(new Vector3(ox, 0.12f, -6.98f), new Vector3(ox, 0.12f, -6.28f), 0.11f, 0.13f, Gunmetal, 16);
                g.Box(new Vector3(ox, -0.05f, -6.62f), new Vector3(0.05f, 0.26f, 0.32f), Gunmetal); // Skeg
                // Mounting bracket + hydraulic trim pistons
                g.Beam(new Vector3(ox, 1.15f, -6.12f), new Vector3(ox, 1.15f, -6.48f), 0.18f, Alloy);

                // Stainless safety rails & deck cleats
                for (int j = -5; j <= 3; j += 2)
                    g.SmoothTube(new Vector3(s * 1.78f, 1.16f, j), new Vector3(s * 1.78f, 2.02f, j), 0.024f, 0.024f, Alloy, 10);
                g.SmoothTube(new Vector3(s * 1.78f, 2.02f, -5.2f), new Vector3(s * 1.78f, 2.02f, 3.4f), 0.028f, 0.028f, Alloy, 12);
                g.SmoothTube(new Vector3(s * 1.78f, 2.02f, 3.4f), new Vector3(0, 2.34f, 7.2f), 0.026f, 0.026f, Alloy, 12);
            }

            // 2. Raked Armored Marine Wheelhouse (angled cabin walls + sloped reverse-raked tactical windshield!)
            g.Box(new Vector3(0, 1.62f, 0.0f), new Vector3(2.96f, 1.05f, 4.35f), MarineGrey);
            g.Box(new Vector3(0, 2.58f, -0.08f), new Vector3(2.74f, 0.96f, 3.85f), MarineGrey);
            // Reverse-raked tactical bridge brow & sloped visor roof (classic special-ops patrol boat profile!)
            g.Box(new Vector3(0, 3.16f, 0.08f), new Vector3(3.10f, 0.18f, 4.55f), MarineWhite);
            g.Box(new Vector3(0, 3.06f, 2.28f), new Vector3(2.96f, 0.18f, 0.32f), Gunmetal, Quaternion.Euler(22f, 0, 0));

            // Recessed armored bridge windows with frames, wiper blades & glowing interior radar MFD screens!
            for (int i = -1; i <= 1; i++)
            {
                g.Box(new Vector3(i * 0.84f, 2.54f, 1.98f), new Vector3(0.74f, 0.72f, 0.10f), AnechoicBlack, Quaternion.Euler(-14f, 0, 0));
                g.Box(new Vector3(i * 0.84f, 2.54f, 2.03f), new Vector3(0.64f, 0.62f, 0.03f), DarkGlass, Quaternion.Euler(-14f, 0, 0));
                // Wiper blade
                g.Beam(new Vector3(i * 0.84f, 2.84f, 2.04f), new Vector3(i * 0.84f + 0.18f, 2.32f, 2.12f), 0.018f, AnechoicBlack);
            }
            // Subtle glowing interior console MFD screens visible at dusk/night
            g.Box(new Vector3(-0.35f, 2.24f, 1.68f), new Vector3(0.36f, 0.22f, 0.04f), ConsoleCyan);
            g.Box(new Vector3( 0.35f, 2.24f, 1.68f), new Vector3(0.36f, 0.22f, 0.04f), ConsoleCyan);

            // Aft bulkhead watertight door with porthole window & side windows
            g.Box(new Vector3(0f, 2.02f, -2.18f), new Vector3(0.84f, 1.64f, 0.08f), HullSlate);
            g.Box(new Vector3(0f, 2.42f, -2.23f), new Vector3(0.42f, 0.42f, 0.04f), DarkGlass);
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = -1; i <= 1; i++)
                {
                    g.Box(new Vector3(s * 1.40f, 2.54f, -0.05f + i * 1.12f), new Vector3(0.08f, 0.66f, 0.92f), AnechoicBlack);
                    g.Box(new Vector3(s * 1.44f, 2.54f, -0.05f + i * 1.12f), new Vector3(0.03f, 0.56f, 0.82f), DarkGlass);
                }
                // Roof grab handrails
                g.SmoothTube(new Vector3(s * 1.38f, 3.34f, -1.75f), new Vector3(s * 1.38f, 3.34f, 1.85f), 0.026f, 0.026f, Alloy, 10);
            }

            // 3. Angled Black A-Frame Radar Mast, Open-Array Marine Radar, GPS, Whip Antennas & Searchlight
            for (int s = -1; s <= 1; s += 2)
            {
                g.SmoothTube(new Vector3(s * 1.24f, 3.22f, -0.95f), new Vector3(s * 0.58f, 5.45f, -1.22f), 0.06f, 0.052f, AnechoicBlack, 14);
                g.Box(new Vector3(s * 0.80f, 4.65f, -1.10f), new Vector3(0.11f, 0.20f, 0.14f), s < 0 ? PortRed : StbdGreen);
            }
            g.SmoothTube(new Vector3(-0.64f, 5.45f, -1.22f), new Vector3(0.64f, 5.45f, -1.22f), 0.052f, 0.052f, AnechoicBlack, 14);
            g.SmoothTube(new Vector3(-0.96f, 4.30f, -1.08f), new Vector3(0.96f, 4.30f, -1.08f), 0.045f, 0.045f, AnechoicBlack, 14);
            // Open-array marine radar pedestal & scanner bar
            g.Box(new Vector3(0, 5.62f, -1.22f), new Vector3(0.32f, 0.24f, 0.32f), MarineWhite);
            g.Box(new Vector3(0, 5.82f, -1.22f), new Vector3(1.36f, 0.14f, 0.18f), MarineWhite);
            // Twin VHF whip antennas + SATCOM dome + mast strobe
            g.SmoothTube(new Vector3( 0.50f, 5.45f, -1.22f), new Vector3( 0.50f, 7.65f, -1.22f), 0.016f, 0.007f, Gunmetal, 8);
            g.SmoothTube(new Vector3(-0.50f, 5.45f, -1.22f), new Vector3(-0.50f, 7.25f, -1.22f), 0.016f, 0.007f, Gunmetal, 8);
            g.SmoothDome(new Vector3(0, 6.02f, -1.22f), 0.09f, 1.0f, StrobeAmber, 12, 6);
            // Bow roof searchlight pod
            g.SmoothTube(new Vector3(-0.88f, 3.38f, 1.72f), new Vector3(-0.88f, 3.38f, 2.02f), 0.14f, 0.16f, AnechoicBlack, 18);
            g.SmoothTube(new Vector3(-0.88f, 3.38f, 2.02f), new Vector3(-0.88f, 3.38f, 2.06f), 0.14f, 0.14f, HeadlightLED, 18);

            // 4. Precision Multi-Tiered Wisp 360° Passive IR Turret (high-poly compound curve, bolted flange, cooling ribs, sapphire aperture)
            Vector3 wb = new Vector3(0f, 3.24f, 0.55f);
            g.SmoothTube(wb, wb + Vector3.up * 0.12f, 0.44f, 0.42f, AnechoicBlack, 40);
            g.SmoothTube(wb + Vector3.up * 0.12f, wb + Vector3.up * 0.20f, 0.47f, 0.46f, Gunmetal, 40);
            g.SmoothTube(wb + Vector3.up * 0.20f, wb + Vector3.up * 0.64f, 0.44f, 0.44f, MarineWhite, 44);
            g.SmoothTube(wb + Vector3.up * 0.34f, wb + Vector3.up * 0.37f, 0.452f, 0.452f, Gunmetal, 44);
            g.SmoothDome(wb + Vector3.up * 0.64f, 0.44f, 0.94f, MarineWhite, 44, 20);
            // Bolted flange studs around base
            for (int j = 0; j < 16; j++)
            {
                float a = j * PI * 2f / 16f;
                g.Box(wb + new Vector3(Cos(a) * 0.45f, 0.16f, Sin(a) * 0.45f), Vector3.one * 0.032f, Alloy);
            }
            // Recessed dual-band optical aperture bezel
            g.Box(wb + new Vector3(0f, 0.64f, 0.42f), new Vector3(0.34f, 0.44f, 0.09f), AnechoicBlack, Quaternion.Euler(10f, 0, 0));
            g.Box(wb + new Vector3(0f, 0.64f, 0.47f), new Vector3(0.26f, 0.36f, 0.03f), DarkGlass, Quaternion.Euler(10f, 0, 0));

            var go = g.CreateObject("WispPatrolVessel", mat, parent, true, true);
            AttachUnderwaterSpotlight(go.transform, new Vector3(-0.88f, 3.38f, 2.15f), new Color(0.95f, 0.94f, 0.88f), 32f, 65f);
            var anchor = new GameObject("DeckCamAnchor").transform;
            anchor.SetParent(go.transform, false);
            anchor.localPosition = new Vector3(0.68f, 3.72f, 1.95f);
            deckCamAnchor = anchor;
            return go;
        }

        static void AttachUnderwaterSpotlight(Transform parent, Vector3 localPos, Color col, float spotAngle, float intensity)
        {
            var lgo = new GameObject("VesselSpotlight");
            lgo.transform.SetParent(parent, false);
            lgo.transform.localPosition = localPos;
            lgo.transform.localRotation = Quaternion.Euler(6f, 0f, 0f);
            var l = lgo.AddComponent<Light>();
            l.type = LightType.Spot;
            l.color = col;
            l.spotAngle = spotAngle;
            l.innerSpotAngle = spotAngle * 0.45f;
            l.range = 85f;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
        }

        public static GameObject CreateSentryTower(Material mat, Transform parent, out Transform sensorHead)
        {
            var g = new SmoothMesh();
            g.Box(new Vector3(0, 0.24f, 0), new Vector3(4.8f, 0.48f, 4.8f), Gunmetal);
            g.Box(new Vector3(0, 1.08f, 0), new Vector3(1.42f, 1.28f, 1.42f), DesertTan);
            g.SmoothTube(new Vector3(0, 1.6f, 0), new Vector3(0, 11.4f, 0), 0.22f, 0.13f, Alloy, 24);
            // Cross-braced lattice mast collars & guy wires
            for (int y = 3; y <= 10; y += 2)
                g.SmoothTube(new Vector3(0, y, 0), new Vector3(0, y + 0.14f, 0), 0.26f, 0.26f, Gunmetal, 18);
            for (int k = 0; k < 4; k++)
            {
                float a = k * PI * 0.5f + PI * 0.25f;
                g.Beam(new Vector3(Cos(a) * 2.0f, 0.42f, Sin(a) * 2.0f), new Vector3(Cos(a) * 0.18f, 5.6f, Sin(a) * 0.18f), 0.036f, Gunmetal);
            }
            for (int i = -1; i <= 1; i++)
            {
                g.Box(new Vector3(i * 1.18f, 1.50f, 1.62f), new Vector3(1.06f, 1.68f, 0.07f), new Color(0.08f, 0.11f, 0.16f, 1f), Quaternion.Euler(34f, 0, 0));
                g.Beam(new Vector3(i * 1.18f, 0.42f, 1.38f), new Vector3(i * 1.18f, 1.44f, 1.58f), 0.06f, Alloy);
            }
            var tower = g.CreateObject("SentryTower", mat, parent, true);

            var hg = new SmoothMesh();
            hg.Box(new Vector3(0, 0.36f, 0), new Vector3(0.82f, 0.72f, 0.94f), DesertTan);
            hg.Box(new Vector3(0, 0.36f, 0.48f), new Vector3(0.56f, 0.44f, 0.06f), DarkGlass);
            for (int s = -1; s <= 1; s += 2)
                hg.Box(new Vector3(s * 0.44f, 0.38f, 0), new Vector3(0.07f, 0.50f, 0.66f), Gunmetal);
            hg.SmoothDome(new Vector3(0, 0.74f, 0), 0.28f, 0.9f, DesertTan, 24, 12);
            hg.Box(new Vector3(0, 1.08f, 0), Vector3.one * 0.12f, PortRed);

            var headObj = hg.CreateObject("SentryHead", mat, tower.transform, true);
            headObj.transform.localPosition = new Vector3(0, 11.4f, 0);
            sensorHead = headObj.transform;
            return tower;
        }

        public static GameObject CreateGhostX(Material mat, Transform parent, out Transform mainRotor)
        {
            var g = new SmoothMesh();
            float[] z = { -0.95f, -0.55f, 0.2f, 0.85f, 1.25f, 1.45f };
            float[] r = {  0.14f,  0.24f, 0.25f, 0.22f, 0.12f, 0.02f };
            g.SmoothLatheZ(z, r, null, 28, 0.86f, 0.6f);
            g.SmoothTube(new Vector3(0, 0.06f, -0.78f), new Vector3(0, 0.14f, -2.65f), 0.11f, 0.048f, AnechoicBlack, 16);
            g.Hydrofoil(new Vector3(0, 0.14f, -2.55f), new Vector3(0, 0.66f, -2.65f), Vector3.forward, 0.34f, 0.22f, 0.15f, Gunmetal, 12);
            g.Hydrofoil(new Vector3(0, 0.06f, -2.55f), new Vector3(0, -0.34f, -2.62f), Vector3.forward, 0.26f, 0.16f, 0.15f, AnechoicBlack, 10);
            g.SmoothTube(new Vector3(0, -0.18f, 0.72f), new Vector3(0, -0.38f, 0.72f), 0.14f, 0.17f, Gunmetal, 20);
            g.SmoothDome(new Vector3(0, -0.38f, 0.72f), 0.17f, -1.0f, DarkGlass, 22, 10);
            for (int s = -1; s <= 1; s += 2)
            {
                g.SmoothTube(new Vector3(s * 0.44f, -0.58f, -0.68f), new Vector3(s * 0.44f, -0.58f, 0.98f), 0.028f, 0.028f, Gunmetal, 12);
                g.Beam(new Vector3(s * 0.18f, -0.16f, -0.35f), new Vector3(s * 0.44f, -0.58f, -0.35f), 0.032f, AnechoicBlack);
                g.Beam(new Vector3(s * 0.18f, -0.16f,  0.55f), new Vector3(s * 0.44f, -0.58f,  0.55f), 0.032f, AnechoicBlack);
            }
            g.SmoothTube(new Vector3(0, 0.18f, 0.05f), new Vector3(0, 0.50f, 0.05f), 0.058f, 0.048f, Alloy, 16);
            var body = g.CreateObject("GhostX", mat, parent, true);

            var rg = new SmoothMesh();
            rg.Hydrofoil(new Vector3(-1.85f, 0, 0), new Vector3(1.85f, 0, 0), Vector3.forward, 0.16f, 0.16f, 0.14f, AnechoicBlack, 10);
            var rotorObj = rg.CreateObject("GhostXRotor", mat, body.transform, false);
            rotorObj.transform.localPosition = new Vector3(0, 0.50f, 0.05f);
            mainRotor = rotorObj.transform;
            return body;
        }

        public static GameObject CreateSeabedSentry(Material mat, Transform parent)
        {
            var g = new SmoothMesh();
            g.SmoothTube(new Vector3(-2.65f, 0.62f, 0), new Vector3(2.65f, 0.62f, 0), 0.56f, 0.56f, AnechoicBlack, 40);
            for (int s = -1; s <= 1; s += 2)
            {
                g.SmoothTube(new Vector3(s * 1.85f, 0.62f, 0), new Vector3(s * 2.12f, 0.62f, 0), 0.59f, 0.59f, Alloy, 40);
                g.SmoothTube(new Vector3(s * 2.65f, 0.62f, 0), new Vector3(s * 3.05f, 0.62f, 0), 0.56f, 0.30f, Gunmetal, 36);
                g.Box(new Vector3(s * 1.48f, 0.18f, 0), new Vector3(0.36f, 0.36f, 1.48f), Gunmetal);
                for (int k = 0; k < 12; k++)
                {
                    float a = k * PI * 2f / 12f;
                    g.Box(new Vector3(s * 1.98f, 0.62f + Sin(a) * 0.59f, Cos(a) * 0.59f), Vector3.one * 0.045f, VentShadow);
                }
            }
            g.SmoothDome(new Vector3(0, 1.18f, 0), 0.15f, 0.8f, StrobeAmber, 16, 8);
            return g.CreateObject("SeabedSentry", mat, parent, true);
        }

        public static GameObject CreateRoadrunnerNest(Material mat, Transform parent)
        {
            var g = new SmoothMesh();
            g.Box(new Vector3(0, 1.35f, 0), new Vector3(2.45f, 2.70f, 2.45f), MarineWhite);
            g.Box(new Vector3(0, 2.74f, 0), new Vector3(2.58f, 0.16f, 2.58f), Gunmetal);
            g.Box(new Vector3(0, 0.25f, 0), new Vector3(2.68f, 0.44f, 2.68f), AnechoicBlack);
            for (int s = -1; s <= 1; s += 2)
                g.Box(new Vector3(s * 1.24f, 1.35f, 0), new Vector3(0.06f, 2.2f, 0.18f), Gunmetal);
            return g.CreateObject("RoadrunnerNest", mat, parent, true);
        }

        public static GameObject CreateRoadrunnerAirframe(Material mat, Transform parent)
        {
            var g = new SmoothMesh();
            float[] z = { -1.15f, -0.5f, 0.35f, 1.0f, 1.45f };
            float[] r = {  0.22f,  0.23f, 0.18f, 0.10f, 0.02f };
            g.SmoothLatheZ(z, r, null, 24, 0.85f, 0.5f);
            g.Hydrofoil(new Vector3(-1.02f, -0.02f, -0.58f), new Vector3(1.02f, -0.02f, -0.58f), Vector3.forward, 1.18f, 1.18f, 0.06f, AnechoicBlack, 12);
            g.Box(new Vector3(0, 0.01f, -0.84f), new Vector3(1.92f, 0.06f, 0.12f), AccentNeon);
            for (int s = -1; s <= 1; s += 2)
            {
                g.SmoothTube(new Vector3(s * 0.26f, -0.04f, -1.20f), new Vector3(s * 0.26f, -0.04f, 0.35f), 0.13f, 0.11f, Gunmetal, 20);
                g.SmoothTube(new Vector3(s * 0.26f, -0.04f, -1.26f), new Vector3(s * 0.26f, -0.04f, -1.18f), 0.10f, 0.10f, ExhaustGlow, 14);
                g.Hydrofoil(new Vector3(s * 0.90f, 0f, -0.72f), new Vector3(s * 0.90f, 0.44f, -0.82f), Vector3.forward, 0.48f, 0.24f, 0.12f, AnechoicBlack, 10);
            }
            return g.CreateObject("RoadrunnerM", mat, parent, true);
        }

        public static GameObject CreateAnvil(Material mat, Transform parent)
        {
            var g = new SmoothMesh();
            g.Box(new Vector3(0, 0, 0), new Vector3(0.42f, 0.16f, 0.56f), AnechoicBlack);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    Vector3 arm = new Vector3(sx * 0.48f, 0.04f, sz * 0.48f);
                    g.Beam(Vector3.zero, arm, 0.045f, Gunmetal);
                    g.ShroudRing(arm, 0.14f, 0.17f, 0.10f, AnechoicBlack, 18);
                }
            }
            return g.CreateObject("AnvilInterceptor", mat, parent, true);
        }

        public static GameObject CreatePulsarEW(Material mat, Transform parent)
        {
            var g = new SmoothMesh();
            g.Box(new Vector3(0, 0.45f, 0), new Vector3(1.18f, 0.84f, 0.88f), MarineWhite);
            for (int k = 0; k < 3; k++)
            {
                float a = k * PI * 2f / 3f;
                g.Beam(new Vector3(Cos(a) * 1.05f, 0f, Sin(a) * 1.05f), new Vector3(0, 1.88f, 0), 0.058f, AnechoicBlack);
            }
            g.SmoothTube(new Vector3(0, 1.88f, 0), new Vector3(0, 2.80f, 0), 0.18f, 0.15f, AnechoicBlack, 18);
            for (int k = 0; k < 4; k++)
            {
                float a = k * PI * 0.5f;
                g.Box(new Vector3(Cos(a) * 0.28f, 2.40f, Sin(a) * 0.28f), new Vector3(0.28f, 0.54f, 0.05f), Gunmetal, Quaternion.Euler(0, -a * Rad2Deg, 0));
            }
            return g.CreateObject("PulsarEW", mat, parent, true);
        }

        public static GameObject CreateHostileBarbUSV(Material mat, Transform parent)
        {
            var g = new SmoothMesh();
            Vector3[][] hull =
            {
                new[]{ new Vector3(-1.18f, 0.65f, -4.2f), new Vector3(-1.06f, -0.05f, -4.2f), new Vector3(0, -0.54f, -4.2f), new Vector3(1.06f, -0.05f, -4.2f), new Vector3(1.18f, 0.65f, -4.2f) },
                new[]{ new Vector3(-1.24f, 0.74f,  0.0f), new Vector3(-1.12f, -0.08f,  0.0f), new Vector3(0, -0.60f,  0.0f), new Vector3(1.12f, -0.08f,  0.0f), new Vector3(1.24f, 0.74f,  0.0f) },
                new[]{ new Vector3(-0.78f, 0.90f,  2.9f), new Vector3(-0.56f,  0.05f,  2.9f), new Vector3(0, -0.38f,  2.9f), new Vector3(0.56f,  0.05f,  2.9f), new Vector3(0.78f, 0.90f,  2.9f) },
                new[]{ new Vector3(0f, 1.04f, 4.9f), new Vector3(0f, 0.42f, 4.9f), new Vector3(0f, 0.02f, 4.9f), new Vector3(0f, 0.42f, 4.9f), new Vector3(0f, 1.04f, 4.9f) }
            };
            g.LoftSection(hull, new Color(0.14f, 0.15f, 0.17f, 1f));
            g.Box(new Vector3(0, 1.04f, -0.6f), new Vector3(1.44f, 0.68f, 3.1f), AnechoicBlack);
            g.SmoothTube(new Vector3(0, 0.86f, -4.1f), new Vector3(0, 0.86f, -4.55f), 0.22f, 0.18f, ExhaustGlow, 14);
            return g.CreateObject("HostileBarbUSV", mat, parent, true, true);
        }

        public static GameObject CreateHostileLampreySub(Material mat, Transform parent)
        {
            var g = new SmoothMesh();
            float[] z = { -6.2f, -5.6f, -4.4f, -2.5f, 0.0f, 2.4f, 4.0f, 5.0f, 5.65f, 5.95f };
            float[] r = {  0.10f, 0.28f, 0.64f, 0.94f, 0.98f, 0.94f, 0.78f, 0.46f, 0.18f, 0.02f };
            g.SmoothLatheZ(z, r, null, 36, 1.06f, 0.38f);
            g.Hydrofoil(new Vector3(0, 0.92f, 1.2f), new Vector3(0, 2.25f, 1.05f), Vector3.forward, 2.15f, 1.65f, 0.25f, Gunmetal, 16);
            g.Hydrofoil(new Vector3(0,  0.25f, -5.0f), new Vector3(0,  1.25f, -5.2f), Vector3.forward, 0.95f, 0.55f, 0.15f, Gunmetal, 12);
            g.Hydrofoil(new Vector3(0, -0.25f, -5.0f), new Vector3(0, -1.25f, -5.2f), Vector3.forward, 0.95f, 0.55f, 0.15f, Gunmetal, 12);
            g.Hydrofoil(new Vector3(-0.25f, 0, -5.0f), new Vector3(-1.25f, 0, -5.2f), Vector3.forward, 0.95f, 0.55f, 0.15f, Gunmetal, 12);
            g.Hydrofoil(new Vector3( 0.25f, 0, -5.0f), new Vector3( 1.25f, 0, -5.2f), Vector3.forward, 0.95f, 0.55f, 0.15f, Gunmetal, 12);
            g.ShroudRing(new Vector3(0, 0, -6.05f), 0.36f, 0.46f, 0.58f, Gunmetal, 28);
            return g.CreateObject("HostileLampreySub", mat, parent, true, false);
        }

        public static GameObject CreateHostileAerialThreat(Material mat, Transform parent, bool isCruiseMissile)
        {
            var g = new SmoothMesh();
            Color body = isCruiseMissile ? Gunmetal : AnechoicBlack;
            float s = isCruiseMissile ? 1.55f : 1.0f;
            float[] z = { -1.55f * s, -0.6f * s, 0.6f * s, 1.4f * s, 1.85f * s };
            float[] r = {  0.16f * s,  0.18f * s, 0.16f * s, 0.09f * s, 0.02f * s };
            g.SmoothLatheZ(z, r, null, 22, 0.9f, 0.5f);
            g.Hydrofoil(new Vector3(-(isCruiseMissile ? 1.15f : 1.5f) * s, 0, -0.15f * s), new Vector3((isCruiseMissile ? 1.15f : 1.5f) * s, 0, -0.15f * s), Vector3.forward, 0.58f * s, 0.58f * s, 0.08f, body, 10);
            g.Hydrofoil(new Vector3(0, 0, -1.25f * s), new Vector3(0, 0.48f * s, -1.35f * s), Vector3.forward, 0.40f * s, 0.22f * s, 0.12f, Gunmetal, 10);
            g.SmoothTube(new Vector3(0, 0, -1.66f * s), new Vector3(0, 0, -1.48f * s), 0.13f * s, 0.13f * s, ExhaustGlow, 14);
            return g.CreateObject(isCruiseMissile ? "HostileSpearMissile" : "HostileKestrelUAS", mat, parent, true);
        }
    }
}
