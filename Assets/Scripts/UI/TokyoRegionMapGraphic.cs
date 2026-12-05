using UnityEngine;
using UnityEngine.UI;

namespace CabaretClub.UI
{
    /// <summary>
    /// GTA 6-style dark-neon vector street map accurately mapped to each real Tokyo district (r1..r10):
    /// real arterial boulevards, rail corridors, moats/ponds/parks, and iconic intersections.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class TokyoRegionMapGraphic : MaskableGraphic
    {
        public string regionId = "r1";
        public Color neonAccent = new Color(0.18f, 0.88f, 0.96f, 0.85f);

        public void SetRegion(string regId)
        {
            regionId = string.IsNullOrEmpty(regId) ? "r1" : regId;
            neonAccent = regionId switch
            {
                "r1" or "r2" => new Color(0.96f, 0.24f, 0.62f, 0.88f), // Shinjuku / Ikebukuro
                "r3" or "r4" => new Color(0.18f, 0.88f, 0.96f, 0.88f), // Shibuya / Shinbashi
                "r5" or "r6" => new Color(1.00f, 0.72f, 0.18f, 0.88f), // Ueno / Roppongi
                "r7" or "r8" => new Color(0.68f, 0.44f, 1.00f, 0.88f), // Akasaka / Aoyama
                _            => new Color(1.00f, 0.84f, 0.22f, 0.92f)  // Ginza
            };
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            float w = r.width, h = r.height;
            if (w <= 4f || h <= 4f) return;

            Vector2 Pt(float nx, float ny) => new Vector2(Mathf.Lerp(r.xMin, r.xMax, nx), Mathf.Lerp(r.yMin, r.yMax, ny));

            Color asphalt   = new Color(0.055f, 0.060f, 0.085f, 1f);
            Color blockCol  = new Color(0.095f, 0.105f, 0.145f, 1f);
            Color parkCol   = new Color(0.065f, 0.165f, 0.115f, 1f);
            Color waterCol  = new Color(0.055f, 0.145f, 0.235f, 1f);
            Color minorRoad = new Color(0.155f, 0.185f, 0.255f, 0.95f);
            Color mainRoad  = new Color(0.255f, 0.295f, 0.395f, 1f);
            Color railCol   = new Color(0.32f, 0.34f, 0.42f, 0.95f);
            Color glowRoad  = new Color(neonAccent.r, neonAccent.g, neonAccent.b, 0.60f);

            // 1. Dark asphalt base + subtle urban block grid
            AddQuad(vh, r.xMin, r.yMin, r.xMax, r.yMax, asphalt);
            for (int cx = 0; cx < 5; cx++)
                for (int cy = 0; cy < 4; cy++)
                    AddQuad(vh,
                        Mathf.Lerp(r.xMin, r.xMax, 0.04f + cx * 0.19f),
                        Mathf.Lerp(r.yMin, r.yMax, 0.05f + cy * 0.23f),
                        Mathf.Lerp(r.xMin, r.xMax, 0.20f + cx * 0.19f),
                        Mathf.Lerp(r.yMin, r.yMax, 0.24f + cy * 0.23f),
                        blockCol);

            // 2. Real Tokyo district geography
            switch (regionId)
            {
                case "r1": // Kabukicho (Shinjuku): JR Tracks West, Yasukuni-dori South, Meiji-dori East, Central Rd, Golden Gai SE
                    AddLine(vh, Pt(0.12f, 0.0f), Pt(0.14f, 1.0f), 16f, railCol); // JR Shinjuku Station tracks
                    AddLine(vh, Pt(0.0f, 0.20f), Pt(1.0f, 0.22f), 13f, mainRoad); // Yasukuni-dori
                    AddLine(vh, Pt(0.0f, 0.20f), Pt(1.0f, 0.22f), 3f, glowRoad);
                    AddLine(vh, Pt(0.86f, 0.0f), Pt(0.84f, 1.0f), 12f, mainRoad); // Meiji-dori
                    AddLine(vh, Pt(0.46f, 0.21f), Pt(0.46f, 0.88f), 8f, mainRoad); // Central Rd (Godzilla Rd)
                    AddLine(vh, Pt(0.28f, 0.21f), Pt(0.28f, 0.86f), 5f, minorRoad); // Sakura-dori
                    AddLine(vh, Pt(0.14f, 0.54f), Pt(0.85f, 0.54f), 6f, minorRoad); // Hanamichi-dori
                    // Golden Gai tight alleys (SE)
                    for (int g = 0; g < 3; g++)
                        AddLine(vh, Pt(0.66f, 0.28f + g * 0.07f), Pt(0.82f, 0.28f + g * 0.07f), 2.5f, glowRoad);
                    break;

                case "r2": // Ikebukuro: JR Station West, Green Blvd, Sunshine 60-dori NE, Meiji-dori, Otome Rd
                    AddLine(vh, Pt(0.14f, 0.0f), Pt(0.16f, 1.0f), 18f, railCol); // JR Ikebukuro Hub
                    AddLine(vh, Pt(0.16f, 0.42f), Pt(0.96f, 0.36f), 12f, mainRoad); // Green Boulevard
                    AddLine(vh, Pt(0.16f, 0.54f), Pt(0.76f, 0.78f), 10f, mainRoad); // Sunshine 60-dori
                    AddLine(vh, Pt(0.16f, 0.54f), Pt(0.76f, 0.78f), 3f, glowRoad);
                    AddLine(vh, Pt(0.38f, 0.0f), Pt(0.40f, 1.0f), 11f, mainRoad); // Meiji-dori
                    AddLine(vh, Pt(0.76f, 0.20f), Pt(0.76f, 0.85f), 6f, minorRoad); // Otome Road
                    break;

                case "r3": // Shibuya: Scramble Crossing, Center-Gai NW, Dogenzaka W, Meiji-dori & Cat St
                    AddLine(vh, Pt(0.56f, 0.0f), Pt(0.54f, 1.0f), 14f, railCol); // JR Shibuya Station & Meiji-dori
                    AddLine(vh, Pt(0.05f, 0.36f), Pt(0.55f, 0.50f), 11f, mainRoad); // Dogenzaka
                    AddLine(vh, Pt(0.12f, 0.84f), Pt(0.55f, 0.50f), 9f, mainRoad); // Center-Gai
                    AddLine(vh, Pt(0.12f, 0.84f), Pt(0.55f, 0.50f), 3f, glowRoad);
                    AddLine(vh, Pt(0.55f, 0.50f), Pt(0.95f, 0.26f), 11f, mainRoad); // Miyamasuzaka / R246
                    AddLine(vh, Pt(0.76f, 0.36f), Pt(0.84f, 0.94f), 6f, minorRoad); // Cat Street
                    AddQuad(vh, Mathf.Lerp(r.xMin, r.xMax, 0.58f), Mathf.Lerp(r.yMin, r.yMax, 0.68f),
                                Mathf.Lerp(r.xMin, r.xMax, 0.72f), Mathf.Lerp(r.yMin, r.yMax, 0.88f), parkCol); // Miyashita Park
                    break;

                case "r4": // Shinbashi: Yamanote Brick Viaduct N-S, Sotobori-dori N, SL Square W, Shiodome E
                    AddLine(vh, Pt(0.48f, 0.0f), Pt(0.50f, 1.0f), 16f, railCol); // JR Shinbashi Viaduct
                    AddLine(vh, Pt(0.0f, 0.78f), Pt(1.0f, 0.76f), 11f, mainRoad); // Sotobori-dori
                    AddLine(vh, Pt(0.0f, 0.44f), Pt(0.96f, 0.44f), 9f, mainRoad); // Shinbashi Yanagi-dori
                    AddLine(vh, Pt(0.0f, 0.44f), Pt(0.49f, 0.44f), 3f, glowRoad);
                    AddLine(vh, Pt(0.78f, 0.0f), Pt(0.80f, 1.0f), 12f, mainRoad); // Dai-ichi Keihin / Shiodome
                    break;

                case "r5": // Ueno: Ueno Park & Shinobazu Pond (West), JR Tracks, Ameyoko Market Alley
                    AddQuad(vh, Mathf.Lerp(r.xMin, r.xMax, 0.04f), Mathf.Lerp(r.yMin, r.yMax, 0.44f),
                                Mathf.Lerp(r.xMin, r.xMax, 0.42f), Mathf.Lerp(r.yMin, r.yMax, 0.94f), parkCol); // Ueno Park
                    AddQuad(vh, Mathf.Lerp(r.xMin, r.xMax, 0.08f), Mathf.Lerp(r.yMin, r.yMax, 0.50f),
                                Mathf.Lerp(r.xMin, r.xMax, 0.28f), Mathf.Lerp(r.yMin, r.yMax, 0.76f), waterCol); // Shinobazu Pond
                    AddLine(vh, Pt(0.48f, 0.0f), Pt(0.50f, 1.0f), 15f, railCol); // JR Ueno-Okachimachi line
                    AddLine(vh, Pt(0.54f, 0.15f), Pt(0.62f, 0.86f), 7f, mainRoad); // Ameyoko Alley
                    AddLine(vh, Pt(0.54f, 0.15f), Pt(0.62f, 0.86f), 2.5f, glowRoad);
                    AddLine(vh, Pt(0.0f, 0.26f), Pt(1.0f, 0.24f), 10f, mainRoad); // Kasuga-dori
                    AddLine(vh, Pt(0.76f, 0.0f), Pt(0.76f, 1.0f), 9f, mainRoad); // Showa-dori
                    break;

                case "r6": // Roppongi: Roppongi Crossing (Roppongi-dori + Gaien-Higashi-dori), Hills SW, Midtown N
                    AddLine(vh, Pt(0.0f, 0.42f), Pt(1.0f, 0.56f), 13f, mainRoad); // Roppongi-dori
                    AddLine(vh, Pt(0.0f, 0.42f), Pt(1.0f, 0.56f), 3f, glowRoad);
                    AddLine(vh, Pt(0.42f, 0.05f), Pt(0.58f, 0.95f), 12f, mainRoad); // Gaien-Higashi-dori
                    AddLine(vh, Pt(0.12f, 0.22f), Pt(0.44f, 0.26f), 8f, minorRoad); // Keyakizaka (Roppongi Hills)
                    AddQuad(vh, Mathf.Lerp(r.xMin, r.xMax, 0.14f), Mathf.Lerp(r.yMin, r.yMax, 0.64f),
                                Mathf.Lerp(r.xMin, r.xMax, 0.34f), Mathf.Lerp(r.yMin, r.yMax, 0.88f), parkCol); // Hinokicho Park (Midtown)
                    break;

                case "r7": // Akasaka: Benkeibashi Moat NW, Akasaka-dori, Hitotsugi-dori, Sotobori-dori E
                    AddLine(vh, Pt(0.02f, 0.86f), Pt(0.55f, 0.96f), 20f, waterCol); // Benkeibashi Moat
                    AddLine(vh, Pt(0.14f, 0.14f), Pt(0.78f, 0.84f), 11f, mainRoad); // Akasaka-dori
                    AddLine(vh, Pt(0.24f, 0.22f), Pt(0.54f, 0.72f), 7f, minorRoad); // Hitotsugi-dori
                    AddLine(vh, Pt(0.24f, 0.22f), Pt(0.54f, 0.72f), 2.5f, glowRoad);
                    AddLine(vh, Pt(0.0f, 0.78f), Pt(0.95f, 0.82f), 11f, mainRoad); // Aoyama-dori
                    AddLine(vh, Pt(0.84f, 0.0f), Pt(0.82f, 1.0f), 11f, mainRoad); // Sotobori-dori
                    break;

                case "r8": // Aoyama / Omotesando: Omotesando Diagonal Blvd, Aoyama-dori (R246), Kotto-dori
                    AddLine(vh, Pt(0.05f, 0.84f), Pt(0.78f, 0.34f), 14f, mainRoad); // Omotesando Boulevard
                    AddLine(vh, Pt(0.05f, 0.84f), Pt(0.78f, 0.34f), 3.5f, glowRoad);
                    AddLine(vh, Pt(0.05f, 0.38f), Pt(0.96f, 0.78f), 13f, mainRoad); // Aoyama-dori (R246)
                    AddLine(vh, Pt(0.52f, 0.56f), Pt(0.84f, 0.14f), 8f, minorRoad); // Kotto-dori (Antiques St)
                    AddQuad(vh, Mathf.Lerp(r.xMin, r.xMax, 0.74f), Mathf.Lerp(r.yMin, r.yMax, 0.16f),
                                Mathf.Lerp(r.xMin, r.xMax, 0.92f), Mathf.Lerp(r.yMin, r.yMax, 0.36f), parkCol); // Nezu Museum Garden
                    break;

                case "r9": // Ginza Chuo-Dori: Chuo-Dori N-S, Harumi-dori E-W (4-chome), Sotobori W, Showa E
                    AddLine(vh, Pt(0.50f, 0.0f), Pt(0.50f, 1.0f), 14f, mainRoad); // Chuo-Dori
                    AddLine(vh, Pt(0.50f, 0.0f), Pt(0.50f, 1.0f), 3.5f, glowRoad);
                    AddLine(vh, Pt(0.0f, 0.50f), Pt(1.0f, 0.50f), 13f, mainRoad); // Harumi-dori
                    AddLine(vh, Pt(0.0f, 0.50f), Pt(1.0f, 0.50f), 3f, glowRoad);
                    AddLine(vh, Pt(0.16f, 0.0f), Pt(0.16f, 1.0f), 10f, mainRoad); // Sotobori-dori
                    AddLine(vh, Pt(0.84f, 0.0f), Pt(0.84f, 1.0f), 10f, mainRoad); // Showa-dori
                    AddLine(vh, Pt(0.0f, 0.24f), Pt(1.0f, 0.24f), 7f, minorRoad); // Miyuki-dori
                    break;

                default: // r10: Ginza Penthouse / Hibiya Park / Imperial Moat / Yurakucho
                    AddQuad(vh, Mathf.Lerp(r.xMin, r.xMax, 0.04f), Mathf.Lerp(r.yMin, r.yMax, 0.18f),
                                Mathf.Lerp(r.xMin, r.xMax, 0.26f), Mathf.Lerp(r.yMin, r.yMax, 0.74f), parkCol); // Hibiya Park
                    AddLine(vh, Pt(0.02f, 0.88f), Pt(0.36f, 0.96f), 22f, waterCol); // Imperial Palace Moat
                    AddLine(vh, Pt(0.30f, 0.0f), Pt(0.32f, 1.0f), 14f, railCol); // JR Yurakucho / Tokyo line
                    AddLine(vh, Pt(0.62f, 0.0f), Pt(0.62f, 1.0f), 14f, mainRoad); // Ginza Chuo-Dori
                    AddLine(vh, Pt(0.62f, 0.0f), Pt(0.62f, 1.0f), 3.5f, glowRoad);
                    AddLine(vh, Pt(0.0f, 0.50f), Pt(1.0f, 0.50f), 13f, mainRoad); // Harumi-dori
                    AddLine(vh, Pt(0.0f, 0.50f), Pt(1.0f, 0.50f), 3f, glowRoad);
                    break;
            }

            // 3. Outer neon border
            float b = 2.5f;
            AddQuad(vh, r.xMin, r.yMin, r.xMax, r.yMin + b, neonAccent);
            AddQuad(vh, r.xMin, r.yMax - b, r.xMax, r.yMax, neonAccent);
            AddQuad(vh, r.xMin, r.yMin, r.xMin + b, r.yMax, neonAccent);
            AddQuad(vh, r.xMax - b, r.yMin, r.xMax, r.yMax, neonAccent);
        }

        private static void AddQuad(VertexHelper vh, float x0, float y0, float x1, float y1, Color col)
        {
            int idx = vh.currentVertCount;
            vh.AddVert(new Vector3(x0, y0), col, Vector2.zero);
            vh.AddVert(new Vector3(x0, y1), col, Vector2.zero);
            vh.AddVert(new Vector3(x1, y1), col, Vector2.zero);
            vh.AddVert(new Vector3(x1, y0), col, Vector2.zero);
            vh.AddTriangle(idx, idx + 1, idx + 2);
            vh.AddTriangle(idx, idx + 2, idx + 3);
        }

        private static void AddLine(VertexHelper vh, Vector2 a, Vector2 b, float width, Color col)
        {
            Vector2 dir = (b - a).normalized;
            Vector2 n = new Vector2(-dir.y, dir.x) * (width * 0.5f);
            int idx = vh.currentVertCount;
            vh.AddVert(a - n, col, Vector2.zero);
            vh.AddVert(a + n, col, Vector2.zero);
            vh.AddVert(b + n, col, Vector2.zero);
            vh.AddVert(b - n, col, Vector2.zero);
            vh.AddTriangle(idx, idx + 1, idx + 2);
            vh.AddTriangle(idx, idx + 2, idx + 3);
        }
    }
}
