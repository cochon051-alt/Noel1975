using UnityEngine;

/// <summary>
/// Fabrique les photos de l'album de Piotrov : de petites images (128 x 96) dessinées par le code, puis « abîmées » comme de vieilles photos
/// des années 70 : floues, granuleuses, teintées sépia, avec poussières, rayures et bords sombres.
/// 0 = la chasse, 1 = Piotrov et son ami Stepan, 2 = les trophées de la galerie, 3 = la maison en hiver, 4 = la bâche à la cave.
/// Pour changer une photo : modifier la méthode de la scène correspondante (ou remplacer la texture par une vraie image dans AlbumPhotos).
/// </summary>
public static class PhotosAncienne
{
    const int W = 128, H = 96;
    static float[] g;
    static System.Random rnd;

    public static Texture2D Creer(int numero)
    {
        g = new float[W * H];
        rnd = new System.Random(1000 + numero * 7919);
        switch (numero)
        {
            case 0: Chasse(); break;
            case 1: Amis(); break;
            case 2: Trophees(); break;
            case 3: Maison(); break;
            default: Cave(); break;
        }
        return Degrader();
    }

    // ------------------------------------------------------------------ outils de dessin (y = 0 en haut)
    static float R() { return (float)rnd.NextDouble(); }
    static float R(float a, float b) { return a + (b - a) * R(); }

    static void Fill(float x0, float y0, float x1, float y1, float v, float a = 1f)
    {
        int ix0 = Mathf.Max(0, Mathf.FloorToInt(x0)), ix1 = Mathf.Min(W, Mathf.CeilToInt(x1));
        int iy0 = Mathf.Max(0, Mathf.FloorToInt(y0)), iy1 = Mathf.Min(H, Mathf.CeilToInt(y1));
        for (int y = iy0; y < iy1; y++)
            for (int x = ix0; x < ix1; x++)
            {
                int i = y * W + x;
                g[i] = Mathf.Lerp(g[i], v, a);
            }
    }

    static void Ell(float cx, float cy, float rx, float ry, float v, float a = 1f)
    {
        int ix0 = Mathf.Max(0, Mathf.FloorToInt(cx - rx)), ix1 = Mathf.Min(W, Mathf.CeilToInt(cx + rx));
        int iy0 = Mathf.Max(0, Mathf.FloorToInt(cy - ry)), iy1 = Mathf.Min(H, Mathf.CeilToInt(cy + ry));
        for (int y = iy0; y < iy1; y++)
            for (int x = ix0; x < ix1; x++)
            {
                float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                if (dx * dx + dy * dy <= 1f)
                {
                    int i = y * W + x;
                    g[i] = Mathf.Lerp(g[i], v, a);
                }
            }
    }

    static void Disc(float cx, float cy, float r, float v, float a = 1f) { Ell(cx, cy, r, r, v, a); }

    static void Ln(float x0, float y0, float x1, float y1, float v, float epaisseur = 1f, float a = 1f)
    {
        float dx = x1 - x0, dy = y1 - y0;
        int pas = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) * 2f));
        float r = Mathf.Max(0.6f, epaisseur / 2f);
        for (int i = 0; i <= pas; i++)
        {
            float t = i / (float)pas;
            Disc(x0 + dx * t, y0 + dy * t, r, v, a);
        }
    }

    static void Tri(float x0, float y0, float x1, float y1, float x2, float y2, float v, float a = 1f)
    {
        int ix0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(x0, Mathf.Min(x1, x2))));
        int ix1 = Mathf.Min(W, Mathf.CeilToInt(Mathf.Max(x0, Mathf.Max(x1, x2))));
        int iy0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(y0, Mathf.Min(y1, y2))));
        int iy1 = Mathf.Min(H, Mathf.CeilToInt(Mathf.Max(y0, Mathf.Max(y1, y2))));
        for (int y = iy0; y < iy1; y++)
            for (int x = ix0; x < ix1; x++)
            {
                float px = x + 0.5f, py = y + 0.5f;
                float d1 = (px - x1) * (y0 - y1) - (x0 - x1) * (py - y1);
                float d2 = (px - x2) * (y1 - y2) - (x1 - x2) * (py - y2);
                float d3 = (px - x0) * (y2 - y0) - (x2 - x0) * (py - y0);
                bool neg = d1 < 0f || d2 < 0f || d3 < 0f;
                bool pos = d1 > 0f || d2 > 0f || d3 > 0f;
                if (!(neg && pos))
                {
                    int i = y * W + x;
                    g[i] = Mathf.Lerp(g[i], v, a);
                }
            }
    }

    static void Grad(float y0, float y1, float v0, float v1)
    {
        int iy0 = Mathf.Max(0, Mathf.FloorToInt(y0)), iy1 = Mathf.Min(H, Mathf.CeilToInt(y1));
        for (int y = iy0; y < iy1; y++)
        {
            float t = (y - y0) / Mathf.Max(1f, y1 - y0);
            float v = Mathf.Lerp(v0, v1, Mathf.Clamp01(t));
            for (int x = 0; x < W; x++) g[y * W + x] = v;
        }
    }

    static void Glow(float cx, float cy, float rayon, float intensite)
    {
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d < rayon)
                {
                    float t = 1f - d / rayon;
                    g[y * W + x] += t * t * intensite;
                }
            }
    }

    static void Sapin(float x, float base0, float taille, float v)
    {
        Tri(x, base0 - taille * 2.2f, x - taille * 0.55f, base0, x + taille * 0.55f, base0, v);
        Fill(x - 0.8f, base0, x + 0.8f, base0 + 2f, v);
    }

    // ------------------------------------------------------------------ 0 : la chasse (brume, forêt, Piotrov au fusil, un cerf à ses pieds)
    static void Chasse()
    {
        Grad(0, 58, 0.88f, 0.66f);
        Grad(58, H, 0.5f, 0.28f);
        for (int i = 0; i < 16; i++) { float x = R(0, W); float hh = R(18, 34); Fill(x, 58 - hh, x + R(1.5f, 3f), 60, 0.58f, 0.9f); }
        for (int i = 0; i < 10; i++) Sapin(R(0, W), 62, R(10, 18), 0.46f);
        Fill(0, 56, W, 66, 0.8f, 0.35f);                       // nappe de brume
        float cx = 70f;
        Fill(cx - 5, 46, cx + 5, 76, 0.1f);                    // manteau
        Fill(cx - 4, 76, cx - 1, 88, 0.08f);
        Fill(cx + 1, 76, cx + 4, 88, 0.08f);                   // jambes
        Disc(cx, 41, 4.5f, 0.22f);                             // tête
        Fill(cx - 5.5f, 35.5f, cx + 5.5f, 39.5f, 0.07f);       // bonnet
        Ln(cx - 8, 70, cx + 12, 40, 0.05f, 1.6f);              // fusil
        Ln(cx - 12, 58, cx - 4, 52, 0.1f, 2.4f);               // bras
        Ell(cx - 24, 82, 12, 5, 0.18f);                        // le cerf, couché
        Disc(cx - 37, 78, 3.5f, 0.18f);
        Ln(cx - 38, 76, cx - 42, 69, 0.14f, 1f);
        Ln(cx - 42, 69, cx - 39, 66, 0.14f, 1f);
        Ln(cx - 42, 69, cx - 45, 66, 0.14f, 1f);
        Fill(2, 0, 9, H, 0.1f);                                // arbres du premier plan
        Fill(W - 12, 0, W - 4, H, 0.08f);
        Fill(W - 22, 0, W - 19, H, 0.15f);
    }

    // ------------------------------------------------------------------ 1 : Piotrov et son ami Stepan devant la cabane, dans la neige
    static void Amis()
    {
        Grad(0, 50, 0.72f, 0.56f);
        Grad(50, H, 0.86f, 0.7f);
        for (int i = 0; i < 7; i++) Sapin(R(0, W), 52, R(9, 15), 0.34f);
        Fill(6, 26, 66, 70, 0.3f);                              // cabane
        for (int y = 30; y < 70; y += 4) Ln(6, y, 66, y, 0.2f, 0.6f, 0.6f);
        Tri(2, 26, 34, 6, 70, 26, 0.12f);                       // toit
        Fill(40, 40, 56, 70, 0.1f);                             // porte
        Fill(14, 36, 28, 48, 0.85f);                            // fenêtre éclairée
        Ln(21, 36, 21, 48, 0.2f, 1f);
        Ln(14, 42, 28, 42, 0.2f, 1f);
        float x1 = 82f, x2 = 101f;
        Fill(x1 - 6, 44, x1 + 6, 80, 0.1f);                     // Piotrov (le plus grand)
        Fill(x1 - 5, 80, x1 - 1, 92, 0.07f);
        Fill(x1 + 1, 80, x1 + 5, 92, 0.07f);
        Disc(x1, 38, 5, 0.28f);
        Fill(x1 - 5.5f, 32, x1 + 5.5f, 36, 0.07f);
        Fill(x2 - 6, 52, x2 + 6, 82, 0.22f);                    // Stepan (plus petit, chapka)
        Fill(x2 - 5, 82, x2 - 1, 92, 0.12f);
        Fill(x2 + 1, 82, x2 + 5, 92, 0.12f);
        Disc(x2, 46, 5, 0.34f);
        Ell(x2, 42, 7.5f, 4.5f, 0.12f);
        Ln(x1 + 5, 52, x2 - 1, 56, 0.1f, 3f);                   // le bras sur l'épaule
        Ln(x2 + 8, 56, x2 + 8, 64, 0.1f, 0.8f);                 // un lièvre pendu
        Ell(x2 + 8, 69, 2.5f, 5f, 0.4f);
        Fill(x1 - 10, 64, x1 - 8, 72, 0.55f);                   // une bouteille à la main
    }

    // ------------------------------------------------------------------ 2 : les trophées de la galerie de chasse
    static void Trophees()
    {
        Grad(0, H, 0.32f, 0.2f);
        for (int x = 0; x < W; x += 9) Fill(x, 0, x + 0.8f, H, 0.12f);   // lambris
        for (int k = 0; k < 4; k++)
        {
            float cx = 20 + k * 29, cy = 44 + (k % 2) * 5;
            Ell(cx, cy + 16, 12, 18, 0.1f);                              // écusson de bois
            Tri(cx - 9, cy + 30, cx + 9, cy + 30, cx, cy, 0.34f);        // cou
            Ell(cx, cy, 5, 7, 0.42f);                                    // tête
            Tri(cx - 3, cy + 3, cx + 3, cy + 3, cx, cy + 12, 0.4f);      // museau
            Ell(cx - 6, cy - 4, 3, 1.6f, 0.36f);
            Ell(cx + 6, cy - 4, 3, 1.6f, 0.36f);                         // oreilles
            Fill(cx - 2.5f, cy - 1, cx - 1.5f, cy, 0.05f);
            Fill(cx + 1.5f, cy - 1, cx + 2.5f, cy, 0.05f);               // yeux
            for (int s = -1; s <= 1; s += 2)                             // bois
            {
                Ln(cx + s * 3, cy - 6, cx + s * 10, cy - 18, 0.62f, 1.3f);
                Ln(cx + s * 7, cy - 12, cx + s * 14, cy - 14, 0.6f, 1.1f);
                Ln(cx + s * 10, cy - 18, cx + s * 11, cy - 26, 0.62f, 1.1f);
            }
        }
        Glow(10, 0, 80, 0.3f);
    }

    // ------------------------------------------------------------------ 3 : la maison en hiver, fenêtres éclairées
    static void Maison()
    {
        Grad(0, 60, 0.22f, 0.5f);
        Grad(60, H, 0.82f, 0.7f);
        for (int i = 0; i < 8; i++) Sapin(R(0, W), 64, R(10, 17), 0.12f);
        Fill(34, 50, 96, 76, 0.16f);                              // murs
        Tri(30, 50, 65, 26, 100, 50, 0.09f);                      // toit
        Fill(82, 30, 88, 48, 0.12f);                              // cheminée
        for (int i = 0; i < 5; i++) Disc(85 + i * 2.5f, 26 - i * 5, 3 + i * 0.9f, 0.7f, 0.35f);   // fumée
        Fill(40, 56, 50, 66, 0.95f);                              // fenêtres éclairées
        Fill(56, 56, 66, 66, 0.95f);
        Fill(80, 56, 88, 66, 0.9f);
        Ln(45, 56, 45, 66, 0.2f, 0.8f);
        Ln(61, 56, 61, 66, 0.2f, 0.8f);
        Fill(70, 58, 77, 76, 0.06f);                              // porte
        Fill(0, 76, W, 80, 0.88f, 0.5f);
        for (int i = 0; i < 60; i++) { float x = R(0, W), y = R(0, H); Fill(x, y, x + 1.2f, y + 1.2f, 0.97f, 0.85f); }   // flocons
        Glow(73, 56, 22, 0.5f);                                   // lanterne de la porte
    }

    // ------------------------------------------------------------------ 4 : la cave, une forme sous une bâche
    static void Cave()
    {
        Fill(0, 0, W, H, 0.1f);                                   // mur de la cave
        for (int y = 0; y < 62; y += 6)
        {
            Fill(0, y, W, y + 0.8f, 0.24f, 0.8f);                 // joints des briques
            for (float x = (y / 6) % 2 == 0 ? 0f : 6f; x < W; x += 12f) Fill(x, y, x + 0.8f, y + 6, 0.22f, 0.7f);
        }
        Fill(0, 62, W, H, 0.15f);                                 // sol
        for (int i = 0; i < 8; i++) Ln(W / 2f, 62, -20 + i * 24, H, 0.1f, 0.8f, 0.7f);
        for (int s = 0; s < 6; s++) Fill(0, 28 + s * 6, 8 + s * 5, 34 + s * 6, 0.3f - s * 0.025f);   // l'escalier, à gauche
        Fill(100, 24, 122, 64, 0.04f);                            // une porte sombre au fond de la cave
        // la bâche
        Ell(52, 77, 36, 7.5f, 0.42f);
        Ell(22, 74, 6, 5.5f, 0.5f);
        Ell(34, 72, 7, 7.5f, 0.52f);
        Ell(50, 73, 10, 7, 0.5f);
        Ell(64, 73, 8, 6.5f, 0.5f);
        Ell(78, 75, 10, 4.5f, 0.47f);
        Ell(89, 76, 4, 4, 0.45f);
        Ln(24, 72, 36, 78, 0.62f, 0.8f, 0.7f);
        Ln(42, 68, 56, 76, 0.62f, 0.8f, 0.7f);
        Ln(60, 69, 72, 77, 0.35f, 0.8f, 0.7f);
        Ln(40, 66, 42, 82, 0.12f, 1.2f);                          // cordes
        Ln(66, 66, 68, 82, 0.12f, 1.2f);
        Ln(52, 0, 52, 4, 0.3f, 1f);                               // l'ampoule
        Disc(52, 6, 3f, 1f);
        Glow(52, 6, 75, 0.75f);
    }

    // ------------------------------------------------------------------ vieille photo : flou, grain, contraste, bords sombres, poussières, rayures, sépia
    static Texture2D Degrader()
    {
        for (int passe = 0; passe < 2; passe++)
        {
            var t = new float[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float s = 0f; int n = 0;
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int xx = x + dx, yy = y + dy;
                            if (xx < 0 || yy < 0 || xx >= W || yy >= H) continue;
                            s += g[yy * W + xx]; n++;
                        }
                    t[y * W + x] = s / n;
                }
            g = t;
        }
        float expo = 0.9f + R() * 0.2f;
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float v = g[y * W + x];
                v = (v - 0.5f) * 1.18f + 0.5f;
                v *= expo;
                v += (R() - 0.5f) * 0.14f;                       // grain
                float dx = (x / (W - 1f) - 0.5f) * 2f, dy = (y / (H - 1f) - 0.5f) * 2f;
                v *= 1f - 0.3f * (dx * dx + dy * dy);            // bords sombres
                g[y * W + x] = v;
            }
        for (int i = 0; i < 22; i++) Disc(R(0, W), R(0, H), R(0.4f, 1.1f), R() < 0.5f ? 0.95f : 0.05f, 0.55f);   // poussières
        for (int i = 0; i < 3; i++) { float x = R(0, W); Fill(x, 0, x + 0.6f, H, 0.92f, R(0.15f, 0.4f)); }       // rayures

        var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
        var px = new Color[W * H];
        Color sombre = new Color(0.10f, 0.06f, 0.03f, 1f), clair = new Color(0.93f, 0.84f, 0.66f, 1f);
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
                px[(H - 1 - y) * W + x] = Color.Lerp(sombre, clair, Mathf.Clamp01(g[y * W + x]));
        tex.SetPixels(px);
        tex.Apply();
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        return tex;
    }
}
