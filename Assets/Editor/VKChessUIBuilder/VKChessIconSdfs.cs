#if UNITY_EDITOR
using UnityEngine;

namespace VKing.Editor.UIBuilder
{
    /// <summary>Vector SDF primitives and icon/chess silhouette definitions for SpriteGen.</summary>
    public static partial class SpriteGen
    {
        static float SdCircle(float x, float y, float cx, float cy, float r)
            => Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r;

        static float SdBox(float x, float y, float cx, float cy, float hw, float hh, float r = 0f)
            => SignedDistRoundedBox(x - cx, y - cy, hw, hh, r);

        static float SdSegment(float x, float y, float ax, float ay, float bx, float by, float r)
        {
            float pax = x - ax, pay = y - ay, bax = bx - ax, bay = by - ay;
            float h = Mathf.Clamp01((pax * bax + pay * bay) / (bax * bax + bay * bay + 1e-6f));
            return Mathf.Sqrt((pax - bax * h) * (pax - bax * h) + (pay - bay * h) * (pay - bay * h)) - r;
        }

        static float SdTri(float x, float y, float ax, float ay, float bx, float by, float cx, float cy)
        {
            float d1 = SdEdge(x, y, ax, ay, bx, by);
            float d2 = SdEdge(x, y, bx, by, cx, cy);
            float d3 = SdEdge(x, y, cx, cy, ax, ay);
            bool inside = (d1 <= 0 && d2 <= 0 && d3 <= 0) || (d1 >= 0 && d2 >= 0 && d3 >= 0);
            float minDist = Mathf.Min(SdSegment(x, y, ax, ay, bx, by, 0f),
                Mathf.Min(SdSegment(x, y, bx, by, cx, cy, 0f), SdSegment(x, y, cx, cy, ax, ay, 0f)));
            return inside ? -minDist : minDist;
        }

        static float SdEdge(float px, float py, float ax, float ay, float bx, float by)
            => (px - ax) * (by - ay) - (py - ay) * (bx - ax);

        static float DrawCrown(float x, float y)
        {
            float band     = SdBox(x, y, 0f, -0.36f, 0.50f, 0.08f, 0.04f);
            float baseBody = SdBox(x, y, 0f, -0.14f, 0.44f, 0.14f, 0.03f);
            float pL = SdTri(x, y, -0.48f, -0.06f, -0.60f, 0.34f, -0.14f, 0.02f);
            float pM = SdTri(x, y, -0.22f, -0.06f, 0f, 0.46f, 0.22f, -0.06f);
            float pR = SdTri(x, y, 0.14f, 0.02f, 0.60f, 0.34f, 0.48f, -0.06f);
            float jL = SdCircle(x, y, -0.60f, 0.36f, 0.075f);
            float jM = SdCircle(x, y, 0f, 0.50f, 0.085f);
            float jR = SdCircle(x, y, 0.60f, 0.36f, 0.075f);
            return Mathf.Min(Mathf.Min(band, baseBody), Mathf.Min(Mathf.Min(pL, pM), Mathf.Min(pR, Mathf.Min(jL, Mathf.Min(jM, jR)))));
        }

        static float DrawKing(float x, float y)
        {
            // Sculpted Staunton King silhouette
            float base1  = SdBox(x, y, 0f, -0.70f, 0.46f, 0.085f, 0.055f);
            float base2  = SdBox(x, y, 0f, -0.56f, 0.37f, 0.07f, 0.045f);
            float waistW = 0.13f + 0.14f * Mathf.Pow(Mathf.Clamp01((-y + 0.15f) / 0.65f), 1.6f);
            float stem   = SdBox(x, y, 0f, -0.14f, waistW, 0.36f, 0.04f);
            float collar = SdBox(x, y, 0f, 0.22f, 0.26f, 0.055f, 0.035f);
            float crownB = SdBox(x, y, 0f, 0.38f, 0.24f, 0.14f, 0.06f);
            float crossV = SdBox(x, y, 0f, 0.66f, 0.055f, 0.15f, 0.02f);
            float crossH = SdBox(x, y, 0f, 0.70f, 0.14f, 0.052f, 0.02f);
            return Mathf.Min(Mathf.Min(base1, base2), Mathf.Min(Mathf.Min(stem, collar), Mathf.Min(crownB, Mathf.Min(crossV, crossH))));
        }

        static float DrawKnight(float x, float y)
        {
            // Sculpted Staunton Knight profile
            float base1  = SdBox(x, y, 0f, -0.68f, 0.42f, 0.085f, 0.055f);
            float base2  = SdBox(x, y, 0f, -0.54f, 0.33f, 0.065f, 0.04f);
            float chest  = SdSegment(x, y, -0.02f, -0.46f, 0.14f, 0.10f, 0.21f);
            float mane   = SdSegment(x, y, 0.16f, -0.38f, 0.24f, 0.34f, 0.13f);
            float head   = SdSegment(x, y, 0.14f, 0.28f, -0.32f, 0.12f, 0.135f);
            float muzzle = SdCircle(x, y, -0.32f, 0.10f, 0.095f);
            float ear    = SdTri(x, y, 0.02f, 0.38f, 0.18f, 0.68f, 0.26f, 0.34f);
            return Mathf.Min(Mathf.Min(base1, base2), Mathf.Min(Mathf.Min(chest, mane), Mathf.Min(head, Mathf.Min(muzzle, ear))));
        }

        static float DrawTrophy(float x, float y)
        {
            float base1 = SdBox(x, y, 0f, -0.64f, 0.36f, 0.09f, 0.04f);
            float stem  = SdBox(x, y, 0f, -0.38f, 0.09f, 0.20f, 0.02f);
            float cup   = SdBox(x, y, 0f, 0.20f, 0.38f, 0.34f, 0.16f);
            float hL    = Mathf.Abs(SdCircle(x, y, -0.42f, 0.24f, 0.18f)) - 0.05f;
            float hR    = Mathf.Abs(SdCircle(x, y, 0.42f, 0.24f, 0.18f)) - 0.05f;
            return Mathf.Min(Mathf.Min(base1, stem), Mathf.Min(cup, Mathf.Min(hL, hR)));
        }

        static float DrawGift(float x, float y)
        {
            float box = SdBox(x, y, 0f, -0.16f, 0.50f, 0.40f, 0.06f);
            float lid = SdBox(x, y, 0f, 0.32f, 0.56f, 0.12f, 0.05f);
            float bL  = Mathf.Abs(SdCircle(x, y, -0.18f, 0.56f, 0.14f)) - 0.05f;
            float bR  = Mathf.Abs(SdCircle(x, y, 0.18f, 0.56f, 0.14f)) - 0.05f;
            return Mathf.Min(Mathf.Min(box, lid), Mathf.Min(bL, bR));
        }

        static float DrawCoin(float x, float y)
        {
            float outer = SdCircle(x, y, 0f, 0f, 0.64f);
            float ring  = Mathf.Abs(SdCircle(x, y, 0f, 0f, 0.46f)) - 0.03f;
            return Mathf.Max(outer, -ring);
        }

        static float DrawBell(float x, float y)
        {
            float dome = SdCircle(x, y, 0f, 0.14f, 0.38f);
            float body = SdBox(x, y, 0f, -0.06f, 0.38f, 0.28f, 0.04f);
            float rim  = SdBox(x, y, 0f, -0.34f, 0.52f, 0.08f, 0.04f);
            float clap = SdCircle(x, y, 0f, -0.50f, 0.12f);
            return Mathf.Min(Mathf.Min(dome, body), Mathf.Min(rim, clap));
        }

        static float DrawSettings(float x, float y)
        {
            float ring = Mathf.Max(SdCircle(x, y, 0f, 0f, 0.52f), -SdCircle(x, y, 0f, 0f, 0.22f));
            float teeth = 1e6f;
            for (int i = 0; i < 8; i++)
            {
                float ang = i * Mathf.PI / 4f;
                teeth = Mathf.Min(teeth, SdCircle(x, y, Mathf.Cos(ang) * 0.56f, Mathf.Sin(ang) * 0.56f, 0.13f));
            }
            return Mathf.Min(ring, teeth);
        }

        static float DrawCheck(float x, float y)
        {
            float s1 = SdSegment(x, y, -0.45f, -0.02f, -0.12f, -0.36f, 0.09f);
            float s2 = SdSegment(x, y, -0.12f, -0.36f, 0.50f, 0.38f, 0.09f);
            return Mathf.Min(s1, s2);
        }

        static float DrawLock(float x, float y)
        {
            float body = SdBox(x, y, 0f, -0.22f, 0.44f, 0.34f, 0.08f);
            float arc  = Mathf.Max(Mathf.Abs(SdCircle(x, y, 0f, 0.22f, 0.28f)) - 0.08f, -y + 0.10f);
            return Mathf.Min(body, arc);
        }

        static float DrawBack(float x, float y)
        {
            float shaft = SdSegment(x, y, -0.42f, 0f, 0.46f, 0f, 0.08f);
            float top   = SdSegment(x, y, -0.44f, 0f, -0.06f, 0.38f, 0.08f);
            float bot   = SdSegment(x, y, -0.44f, 0f, -0.06f, -0.38f, 0.08f);
            return Mathf.Min(shaft, Mathf.Min(top, bot));
        }

        static float DrawPlay(float x, float y)
            => SdTri(x, y, -0.34f, 0.48f, -0.34f, -0.48f, 0.52f, 0f);

        static float DrawWifiErr(float x, float y)
        {
            float a1 = Mathf.Max(Mathf.Abs(SdCircle(x, y, 0f, -0.35f, 0.72f)) - 0.06f, -y - 0.05f);
            float a2 = Mathf.Max(Mathf.Abs(SdCircle(x, y, 0f, -0.35f, 0.46f)) - 0.06f, -y - 0.10f);
            float dot = SdCircle(x, y, 0f, -0.38f, 0.10f);
            float slash = SdSegment(x, y, -0.52f, -0.48f, 0.52f, 0.52f, 0.07f);
            return Mathf.Min(Mathf.Min(a1, a2), Mathf.Min(dot, slash));
        }

        static float DrawDownload(float x, float y)
        {
            float shaft = SdSegment(x, y, 0f, 0.52f, 0f, -0.24f, 0.08f);
            float l = SdSegment(x, y, 0f, -0.26f, -0.30f, 0.06f, 0.08f);
            float r = SdSegment(x, y, 0f, -0.26f, 0.30f, 0.06f, 0.08f);
            float tray = SdBox(x, y, 0f, -0.50f, 0.50f, 0.07f, 0.03f);
            return Mathf.Min(Mathf.Min(shaft, tray), Mathf.Min(l, r));
        }

        static float DrawCalendar(float x, float y)
        {
            float frame = Mathf.Max(SdBox(x, y, 0f, -0.06f, 0.52f, 0.46f, 0.08f),
                -SdBox(x, y, 0f, -0.14f, 0.38f, 0.28f, 0.03f));
            float top = SdBox(x, y, 0f, 0.26f, 0.52f, 0.12f, 0.05f);
            float pL = SdBox(x, y, -0.26f, 0.46f, 0.06f, 0.12f, 0.03f);
            float pR = SdBox(x, y, 0.26f, 0.46f, 0.06f, 0.12f, 0.03f);
            return Mathf.Min(Mathf.Min(frame, top), Mathf.Min(pL, pR));
        }

        static float DrawUsers(float x, float y)
        {
            float h1 = SdCircle(x, y, -0.16f, 0.24f, 0.20f);
            float b1 = SdBox(x, y, -0.16f, -0.26f, 0.30f, 0.20f, 0.14f);
            float h2 = SdCircle(x, y, 0.28f, 0.18f, 0.15f);
            float b2 = SdBox(x, y, 0.28f, -0.24f, 0.22f, 0.16f, 0.10f);
            return Mathf.Min(Mathf.Min(h1, b1), Mathf.Min(h2, b2));
        }

        static float DrawShield(float x, float y)
        {
            float top = SdBox(x, y, 0f, 0.16f, 0.44f, 0.34f, 0.08f);
            float bot = SdTri(x, y, -0.44f, -0.06f, 0f, -0.62f, 0.44f, -0.06f);
            return Mathf.Min(top, bot);
        }

        static float DrawQueen(float x, float y)
        {
            float base1  = SdBox(x, y, 0f, -0.66f, 0.44f, 0.10f, 0.05f);
            float base2  = SdBox(x, y, 0f, -0.50f, 0.34f, 0.08f, 0.04f);
            float stem   = SdBox(x, y, 0f, -0.10f, 0.18f, 0.34f, 0.06f);
            float collar = SdBox(x, y, 0f, 0.22f, 0.28f, 0.06f, 0.03f);
            float crown  = DrawCrown(x * 1.15f, (y - 0.42f) * 1.25f) * 0.85f;
            return Mathf.Min(Mathf.Min(base1, base2), Mathf.Min(Mathf.Min(stem, collar), crown));
        }

        static float DrawGlobe(float x, float y)
        {
            float outer = Mathf.Abs(SdCircle(x, y, 0f, 0f, 0.64f)) - 0.055f;
            float eq    = SdBox(x, y, 0f, 0f, 0.64f, 0.04f);
            float lat1  = SdBox(x, y, 0f, 0.32f, 0.54f, 0.035f);
            float lat2  = SdBox(x, y, 0f, -0.32f, 0.54f, 0.035f);
            float mer0  = SdBox(x, y, 0f, 0f, 0.04f, 0.64f);
            float mer1  = Mathf.Max(Mathf.Abs(SdCircle(x * 1.75f, y, 0f, 0f, 0.64f)) - 0.055f, SdCircle(x, y, 0f, 0f, 0.66f));
            return Mathf.Min(Mathf.Min(outer, eq), Mathf.Min(Mathf.Min(lat1, lat2), Mathf.Min(mer0, mer1)));
        }

        static float DrawLaptop(float x, float y)
        {
            float screenOuter = SdBox(x, y, 0f, 0.16f, 0.54f, 0.36f, 0.06f);
            float screenInner = SdBox(x, y, 0f, 0.16f, 0.42f, 0.25f, 0.02f);
            float frame       = Mathf.Max(screenOuter, -screenInner);
            float baseDeck    = SdBox(x, y, 0f, -0.30f, 0.68f, 0.07f, 0.035f);
            return Mathf.Min(frame, baseDeck);
        }

        static float DrawCart(float x, float y)
        {
            float basket = SdBox(x, y, 0.06f, 0.12f, 0.46f, 0.24f, 0.05f);
            float handle = SdSegment(x, y, -0.62f, 0.48f, -0.40f, 0.34f, 0.06f);
            float stem   = SdSegment(x, y, -0.40f, 0.34f, -0.32f, -0.14f, 0.06f);
            float bar    = SdBox(x, y, 0.04f, -0.22f, 0.42f, 0.05f, 0.02f);
            float w1     = SdCircle(x, y, -0.24f, -0.44f, 0.11f);
            float w2     = SdCircle(x, y, 0.32f, -0.44f, 0.11f);
            return Mathf.Min(Mathf.Min(basket, handle), Mathf.Min(Mathf.Min(stem, bar), Mathf.Min(w1, w2)));
        }

        static float DrawCube3D(float x, float y)
        {
            float board = SdBox(x, y, 0f, -0.10f, 0.56f, 0.44f, 0.06f);
            float cut1  = SdBox(x, y, -0.26f, -0.26f, 0.14f, 0.12f, 0.02f);
            float cut2  = SdBox(x, y, 0.26f, 0.06f, 0.14f, 0.12f, 0.02f);
            float top   = SdBox(x, y, 0f, 0.44f, 0.22f, 0.12f, 0.04f);
            return Mathf.Min(Mathf.Max(board, -Mathf.Min(cut1, cut2)), top);
        }

        static float DrawPlus(float x, float y)
        {
            float h = SdBox(x, y, 0f, 0f, 0.46f, 0.10f, 0.04f);
            float v = SdBox(x, y, 0f, 0f, 0.10f, 0.46f, 0.04f);
            return Mathf.Min(h, v);
        }

        static float DrawStar(float x, float y)
        {
            float t1 = SdTri(x, y, 0f, 0.62f, -0.48f, -0.36f, 0.48f, -0.36f);
            float t2 = SdTri(x, y, 0f, -0.56f, -0.54f, 0.24f, 0.54f, 0.24f);
            return Mathf.Min(t1, t2);
        }

        static float DrawLaurel(float x, float y)
        {
            // Curved golden laurel wreath half-branch (6 sculpted leaves along an arc)
            float arcDist = Mathf.Abs(SdCircle(x, y, 0.52f, 0.08f, 0.78f)) - 0.032f;
            float stemMask = Mathf.Max(y - 0.62f, -y - 0.62f);
            float stem = Mathf.Max(arcDist, Mathf.Max(stemMask, x - 0.32f));
            float leaves = 1e6f;
            for (int i = 0; i < 6; i++)
            {
                float t = i / 5f;
                float ang = Mathf.Lerp(2.38f, 3.88f, t);
                float sx = 0.52f + Mathf.Cos(ang) * 0.78f;
                float sy = 0.08f + Mathf.Sin(ang) * 0.78f;
                // Leaf angled outward-upward
                float lx = x - (sx - 0.10f);
                float ly = y - (sy + 0.06f);
                float rx = lx * 0.82f + ly * 0.57f;
                float ry = -lx * 0.57f + ly * 0.82f;
                leaves = Mathf.Min(leaves, SdCircle(rx * 1.15f, ry * 2.1f, 0f, 0f, 0.145f));
            }
            return Mathf.Min(stem, leaves);
        }
    }
}
#endif
