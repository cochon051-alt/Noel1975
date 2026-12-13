using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Suite du générateur de la maison (même classe : MaisonRezDeChaussee) : l'environnement lointain.
///  - Zone jouable : la forêt autour de la maison + un long couloir boisé le long de la route, tout droit jusqu'à la montagne.
///  - Montagnes qui entourent toute la zone (un seul maillage généré par le code) : plus aucun bord de carte visible.
///  - Au bout de la route (x = TUNNEL_X) : une falaise et l'entrée d'un tunnel qui s'enfonce dans la montagne.
///  - Forêt de sapins sur toute la zone jouable, plus une bande boisée interdite autour pour cacher les murs invisibles.
/// Les constantes de position sont ici et en haut de MaisonRezDeChaussee.cs (LX0..LZ1, GX0..GZ1, ROUTE_Z0/Z1).
/// </summary>
public static partial class MaisonRezDeChaussee
{
    // ---------------------------------------------------------------- Zone jouable
    const float TUNNEL_X = 190f;                 // face de la falaise : le tunnel commence ici (la route y arrive tout droit)
    const float TUNNEL_LONG = 16f;               // longueur du tunnel (fond fermé)
    const float CZ0 = -24f, CZ1 = 32f;           // couloir de la route : 28 m de chaque côté de l'axe (z = 4)
    const float CX1 = TUNNEL_X - 0.8f;           // fin du couloir jouable (devant la falaise)
    const float MARGE_ZONE = 14f;                // bande boisée interdite, visible au-delà des murs invisibles
    const float MIRADOR_X = 36f, MIRADOR_Z = 17f;   // mirador de chasse (la cabane du chasseur), au bout d'un petit chemin qui part de l'aire de retournement

    // Entrée du tunnel (z : la route fait 6 m, de 1 à 7)
    const float PORTAIL_Z0 = -0.5f, PORTAIL_Z1 = 8.5f;     // largeur du portail
    const float OUV_Z0 = 0.4f, OUV_Z1 = 7.6f, OUV_H = 5.6f; // ouverture
    const float FALAISE_H = 10f;                            // hauteur de la falaise à l'entrée

    static Material matMontNeige, matRoche;

    // ---------------------------------------------------------------- Distance à la zone jouable (0 à l'intérieur)
    static float DistRect(float x, float z, float x0, float z0, float x1, float z1)
    {
        float dx = Mathf.Max(Mathf.Max(x0 - x, x - x1), 0f);
        float dz = Mathf.Max(Mathf.Max(z0 - z, z - z1), 0f);
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    static float DistZone(float x, float z)
    {
        float a = DistRect(x, z, LX0, LZ0, LX1, LZ1);          // la forêt autour de la maison
        float b = DistRect(x, z, LX1, CZ0, CX1, CZ1);          // le couloir de la route
        return Mathf.Min(a, b);
    }

    static float Sm(float a, float b, float x)
    {
        float t = Mathf.Clamp01((x - a) / (b - a));
        return t * t * (3f - 2f * t);
    }

    static float Fbm(float x, float z, int octaves, float seed)
    {
        float v = 0f, amp = 0.5f, f = 1f, tot = 0f;
        for (int i = 0; i < octaves; i++)
        {
            v += amp * Mathf.PerlinNoise(x * f + 1000f + seed, z * f + 1000f + seed * 0.7f);
            tot += amp;
            amp *= 0.5f;
            f *= 2.03f;
        }
        return v / tot;
    }

    // Hauteur du terrain en un point : plat (sous le sol de la zone), puis des collines, puis des montagnes
    static float HauteurTerrain(float x, float z)
    {
        float d = DistZone(x, z);
        float baseH = Mathf.Lerp(-0.35f, 0.05f, Mathf.InverseLerp(14f, 20f, d));      // sous les dalles de neige tant qu'on est dans la zone
        float colline = Sm(16f, 45f, d) * 5f * Fbm(x * 0.03f, z * 0.03f, 3, 11f);
        float s = Sm(20f, 80f, d);                                                      // les montagnes montent entre 20 et 80 m de la zone
        float n = Fbm(x * 0.006f, z * 0.006f, 5, 3f);
        float crete = 1f - Mathf.Abs(2f * Fbm(x * 0.009f, z * 0.009f, 4, 7f) - 1f);   // arêtes
        float montagne = (30f + 75f * (0.5f * n + 0.5f * crete)) * s;
        float h = baseH + colline + montagne;

        // Le massif du tunnel : une falaise verticale au bout de la route, puis la montagne qui monte derrière
        if (x > TUNNEL_X)
        {
            float mz = 1f - Sm(40f, 110f, Mathf.Abs(z - 4f));
            float massif = FALAISE_H + 0.45f * Mathf.Min(x - TUNNEL_X - 0.5f, 120f);
            h = Mathf.Lerp(h, Mathf.Max(h, massif), mz);
        }
        return h;
    }

    // ---------------------------------------------------------------- Montagnes (un seul maillage : neige + roche) et tunnel
    static void MaterialsMontagne()
    {
        var roche = MakeTexture("roche_montagne", 128, (u, v) =>
        {
            float n = TNoise(u, v, 6f, 6f, 5f);
            float m = TNoise(u, v, 24f, 24f, 9f);
            float k = 0.30f + 0.35f * n + 0.12f * m;
            return new Color(k, k * 0.97f, k * 0.95f, 1f);
        });
        // une très légère lueur propre : la lune éclaire peu, mais on doit deviner les montagnes dans la nuit
        matRoche = MakeMat("M_montagne_roche", roche, Color.white, 0.05f, 0f, new Color(0.018f, 0.020f, 0.026f));
        matMontNeige = MakeMat("M_montagne_neige", null, new Color(0.88f, 0.92f, 1f), 0.2f, 0f, new Color(0.035f, 0.042f, 0.060f));
    }

    static List<float> Lignes(float a, float b, float pas, float[] extras)
    {
        var l = new List<float>();
        for (float v = a; v <= b; v += pas)
        {
            bool proche = false;
            foreach (float e in extras) if (Mathf.Abs(e - v) < 0.8f) { proche = true; break; }
            if (!proche) l.Add(v);
        }
        l.AddRange(extras);
        l.Sort();
        return l;
    }

    static void BuildMontagnes()
    {
        MaterialsMontagne();
        var parent = new GameObject("Montagnes").transform;
        parent.SetParent(outG, false);

        // Grille irrégulière : mailles de 8 m, plus fines près de l'entrée du tunnel (la falaise est entre x = 189,5 et 190,5)
        var xs = Lignes(-340f, 520f, 8f, new[] { 186f, 188f, 189f, TUNNEL_X - 0.5f, TUNNEL_X + 0.5f, 191.5f, 193f, 196f, 200f, 204f, 208f, 212f });
        var zs = Lignes(-300f, 340f, 8f, new[] { PORTAIL_Z0, PORTAIL_Z1 });
        int nx = xs.Count, nz = zs.Count;

        var verts = new Vector3[nx * nz];
        var uvs = new Vector2[nx * nz];
        for (int i = 0; i < nx; i++)
            for (int j = 0; j < nz; j++)
            {
                verts[i * nz + j] = new Vector3(xs[i], HauteurTerrain(xs[i], zs[j]), zs[j]);
                uvs[i * nz + j] = new Vector2(xs[i] * 0.1f, zs[j] * 0.1f);
            }

        var neige = new List<int>();
        var roche = new List<int>();
        for (int i = 0; i < nx - 1; i++)
            for (int j = 0; j < nz - 1; j++)
            {
                // le trou du tunnel : on enlève la face de la falaise devant l'ouverture (le portail en béton la remplace)
                if (xs[i] >= TUNNEL_X - 0.6f && xs[i + 1] <= TUNNEL_X + 0.6f && zs[j] >= PORTAIL_Z0 - 0.01f && zs[j + 1] <= PORTAIL_Z1 + 0.01f) continue;
                int a = i * nz + j, b = i * nz + j + 1, c = (i + 1) * nz + j + 1, d = (i + 1) * nz + j;
                AjouterTriangle(verts, neige, roche, a, b, c);
                AjouterTriangle(verts, neige, roche, a, c, d);
            }

        var mesh = new Mesh { name = "Montagnes" };
        mesh.indexFormat = verts.Length > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
        mesh.vertices = verts;
        mesh.uv = uvs;
        mesh.subMeshCount = 2;
        mesh.SetTriangles(neige, 0);
        mesh.SetTriangles(roche, 1);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        var go = new GameObject("Relief");
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterials = new[] { matMontNeige, matRoche };
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        go.isStatic = true;

        BuildTunnel(parent);
    }

    // Pentes douces : neige ; pentes raides : roche nue
    static void AjouterTriangle(Vector3[] v, List<int> neige, List<int> roche, int a, int b, int c)
    {
        Vector3 n = Vector3.Cross(v[b] - v[a], v[c] - v[a]).normalized;
        var liste = n.y < 0.72f ? roche : neige;
        liste.Add(a);
        liste.Add(b);
        liste.Add(c);
    }

    static void BuildTunnel(Transform parent)
    {
        var g = new GameObject("Tunnel").transform;
        g.SetParent(parent, false);

        float xf = TUNNEL_X - 0.6f;                    // face avant du portail
        float xFin = TUNNEL_X + TUNNEL_LONG;           // fond du tunnel
        float xIn0 = TUNNEL_X + 0.6f;                  // début de l'intérieur (derrière le portail)
        float zc = (PORTAIL_Z0 + PORTAIL_Z1) / 2f;     // axe du tunnel = axe de la route (z = 4)
        float largeur = PORTAIL_Z1 - PORTAIL_Z0;
        float lintelH = FALAISE_H + 0.4f - OUV_H;

        // Portail en pierre : deux piédroits et un linteau qui bouche la brèche de la falaise au-dessus de l'ouverture
        Box("Portail_pied_g", g, new Vector3(TUNNEL_X, OUV_H / 2f, (PORTAIL_Z0 + OUV_Z0) / 2f), new Vector3(1.2f, OUV_H, OUV_Z0 - PORTAIL_Z0), matPierre, 3f, true);
        Box("Portail_pied_d", g, new Vector3(TUNNEL_X, OUV_H / 2f, (OUV_Z1 + PORTAIL_Z1) / 2f), new Vector3(1.2f, OUV_H, PORTAIL_Z1 - OUV_Z1), matPierre, 3f, true);
        Box("Portail_linteau", g, new Vector3(TUNNEL_X, OUV_H + lintelH / 2f, zc), new Vector3(1.2f, lintelH, largeur), matPierre, 3f, true);

        // Tube : parois, plafond, sol, fond noir
        float lg = xFin - xIn0 + 0.6f;
        float xm = (xIn0 + xFin + 0.6f) / 2f;
        Box("Tunnel_paroi_g", g, new Vector3(xm, OUV_H / 2f, (PORTAIL_Z0 + OUV_Z0) / 2f), new Vector3(lg, OUV_H, OUV_Z0 - PORTAIL_Z0), matPierre, 3f, true);
        Box("Tunnel_paroi_d", g, new Vector3(xm, OUV_H / 2f, (OUV_Z1 + PORTAIL_Z1) / 2f), new Vector3(lg, OUV_H, PORTAIL_Z1 - OUV_Z1), matPierre, 3f, true);
        Box("Tunnel_plafond", g, new Vector3(xm, OUV_H + 0.3f, zc), new Vector3(lg, 0.6f, largeur), matPierre, 3f, true);
        Box("Tunnel_sol", g, new Vector3(xm, -0.15f, zc), new Vector3(lg + 1.2f, 0.3f, largeur), matPierre, 3f, true);
        Box("Tunnel_fond", g, new Vector3(xFin + 0.3f, (OUV_H + 0.6f) / 2f, zc), new Vector3(0.6f, OUV_H + 0.6f, largeur), matMetalNoir, 1f, true);

        // Quelques lampes dans le tunnel, faibles, qui font à peine deviner la route
        float[] lx = { TUNNEL_X + 5f, TUNNEL_X + 10.5f, TUNNEL_X + 15f };
        for (int i = 0; i < lx.Length; i++)
        {
            Box("Tunnel_luminaire", g, new Vector3(lx[i], OUV_H - 0.06f, zc), new Vector3(0.6f, 0.08f, 0.25f), matLampe, 1f, false);
            Lampe("Tunnel_lampe_" + i, new Vector3(lx[i], OUV_H - 0.5f, zc), 0.9f, 9f, false, false, false);
        }

        // Deux lanternes sur poteau de chaque côté de l'entrée
        Box("Poteau_tunnel_1", g, new Vector3(TUNNEL_X - 3.5f, 1.5f, PORTAIL_Z0 - 1.2f), new Vector3(0.12f, 3.0f, 0.12f), matNoir, 1f, true);
        Lampe("Lanterne_tunnel_1", new Vector3(TUNNEL_X - 3.5f, 3.0f, PORTAIL_Z0 - 0.9f), 1.2f, 11f, false, false, false);
        Box("Poteau_tunnel_2", g, new Vector3(TUNNEL_X - 3.5f, 1.5f, PORTAIL_Z1 + 1.2f), new Vector3(0.12f, 3.0f, 0.12f), matNoir, 1f, true);
        Lampe("Lanterne_tunnel_2", new Vector3(TUNNEL_X - 3.5f, 3.0f, PORTAIL_Z1 + 0.9f), 1.2f, 11f, false, false, false);

        // Congères devant le portail
        Box("Neige_portail_g", g, new Vector3(TUNNEL_X - 1.6f, 0.25f, PORTAIL_Z0 - 0.3f), new Vector3(2.4f, 0.5f, 2.2f), matNeigeBlanche, 1f, false);
        Box("Neige_portail_d", g, new Vector3(TUNNEL_X - 1.6f, 0.2f, PORTAIL_Z1 + 0.3f), new Vector3(2.0f, 0.4f, 2.0f), matNeigeBlanche, 1f, false);
    }

    // ---------------------------------------------------------------- Murs invisibles (les bords de la zone jouable)
    class SegZone
    {
        public float x0, z0, x1, z1, nx, nz;        // un segment, et la direction « dehors »
        public SegZone(float x0, float z0, float x1, float z1, float nx, float nz)
        {
            this.x0 = x0; this.z0 = z0; this.x1 = x1; this.z1 = z1; this.nx = nx; this.nz = nz;
        }
    }

    static List<SegZone> ListeSegments()
    {
        var l = new List<SegZone>();
        l.Add(new SegZone(LX0, LZ0, LX0, LZ1, -1f, 0f));              // ouest
        l.Add(new SegZone(LX0, LZ0, LX1, LZ0, 0f, -1f));              // sud
        l.Add(new SegZone(LX0, LZ1, LX1, LZ1, 0f, 1f));               // nord
        l.Add(new SegZone(LX1, LZ0, LX1, CZ0, 1f, 0f));               // est, au sud du couloir
        l.Add(new SegZone(LX1, CZ1, LX1, LZ1, 1f, 0f));               // est, au nord du couloir
        l.Add(new SegZone(LX1, CZ0, CX1, CZ0, 0f, -1f));              // couloir, côté sud
        l.Add(new SegZone(LX1, CZ1, CX1, CZ1, 0f, 1f));               // couloir, côté nord
        l.Add(new SegZone(CX1, CZ0, CX1, PORTAIL_Z0, 1f, 0f));        // devant la falaise, au sud du portail
        l.Add(new SegZone(CX1, PORTAIL_Z1, CX1, CZ1, 1f, 0f));        // devant la falaise, au nord du portail
        return l;
    }

    static void BuildLimitZone()
    {
        var lim = new GameObject("Limite_exploration");
        lim.transform.SetParent(outG, false);
        var segs = ListeSegments();
        var v4 = new Vector4[segs.Count];
        for (int i = 0; i < segs.Count; i++)
        {
            var s = segs[i];
            v4[i] = new Vector4(s.x0, s.z0, s.x1, s.z1);
            bool vertical = Mathf.Approximately(s.x0, s.x1);
            Vector3 c, size;
            if (vertical)
            {
                c = new Vector3(s.x0 + s.nx * 1f, 5f, (s.z0 + s.z1) / 2f);
                size = new Vector3(2f, 10f, Mathf.Abs(s.z1 - s.z0) + 4f);
            }
            else
            {
                c = new Vector3((s.x0 + s.x1) / 2f, 5f, s.z0 + s.nz * 1f);
                size = new Vector3(Mathf.Abs(s.x1 - s.x0) + 4f, 10f, 2f);
            }
            MurInvisible(lim.transform, "Limite_" + i, c, size);
        }
        var script = lim.AddComponent<LimiteExploration>();
        script.segments = v4;
    }

    // ---------------------------------------------------------------- Sentiers de chasse
    // Piotrov s'y promène quand il chasse : points FOR_0 à FOR_22 (x, z). PiotrovPlacement crée ces points dans la scène,
    // PiotrovRoutine les relie (liste LIENS). Les arbres et les plantes laissent les sentiers libres.
    // FOR_0 et FOR_14 sont sur la route (après la barrière) ; FOR_1 à FOR_13 font une grande boucle autour de la maison ;
    // FOR_15 à FOR_22 partent vers l'est, dans la forêt le long de la route.
    public static readonly float[,] SENTIERS =
    {
        { 46f, 7.6f }, { 52f, 18f }, { 44f, 30f }, { 28f, 38f }, { 8f, 44f }, { -14f, 40f }, { -32f, 30f },
        { -40f, 10f }, { -36f, -10f }, { -22f, -26f }, { -2f, -34f }, { 20f, -32f }, { 40f, -22f }, { 50f, -6f },
        { 46f, 0.4f },
        { 75f, 7.8f }, { 100f, 20f }, { 130f, 24f }, { 155f, 6f }, { 150f, -12f }, { 120f, -16f }, { 95f, -10f }, { 78f, 0.4f }
    };

    // paires reliées (mêmes liens que dans PiotrovRoutine) ; les trois dernières traversent ou longent la route : pas de sentier tracé
    static readonly int[,] LIENS_SENTIERS =
    {
        { 0, 1 }, { 1, 2 }, { 2, 3 }, { 3, 4 }, { 4, 5 }, { 5, 6 }, { 6, 7 }, { 7, 8 }, { 8, 9 }, { 9, 10 }, { 10, 11 }, { 11, 12 }, { 12, 13 }, { 13, 14 },
        { 15, 16 }, { 16, 17 }, { 17, 18 }, { 18, 19 }, { 19, 20 }, { 20, 21 }, { 21, 22 },
        { 14, 0 }, { 0, 15 }, { 22, 14 }
    };
    const int SENTIERS_TRACES = 21;

    static float DistSentier(float x, float z)
    {
        float meilleur = float.MaxValue;
        int n = LIENS_SENTIERS.GetLength(0);
        for (int i = 0; i < n; i++)
        {
            float ax = SENTIERS[LIENS_SENTIERS[i, 0], 0], az = SENTIERS[LIENS_SENTIERS[i, 0], 1];
            float bx = SENTIERS[LIENS_SENTIERS[i, 1], 0], bz = SENTIERS[LIENS_SENTIERS[i, 1], 1];
            float dx = bx - ax, dz = bz - az;
            float l2 = dx * dx + dz * dz;
            float t = l2 > 0.0001f ? Mathf.Clamp01(((x - ax) * dx + (z - az) * dz) / l2) : 0f;
            float px = ax + dx * t - x, pz = az + dz * t - z;
            meilleur = Mathf.Min(meilleur, Mathf.Sqrt(px * px + pz * pz));
        }
        return meilleur;
    }

    static void BuildSentiers()
    {
        var g = new GameObject("Sentiers_chasse").transform;
        g.SetParent(outG, false);
        for (int i = 0; i < SENTIERS_TRACES; i++)
        {
            Vector2 a = new Vector2(SENTIERS[LIENS_SENTIERS[i, 0], 0], SENTIERS[LIENS_SENTIERS[i, 0], 1]);
            Vector2 b = new Vector2(SENTIERS[LIENS_SENTIERS[i, 1], 0], SENTIERS[LIENS_SENTIERS[i, 1], 1]);
            float len = Vector2.Distance(a, b);
            var go = Box("Sentier", g, new Vector3((a.x + b.x) / 2f, 0.011f, (a.y + b.y) / 2f), new Vector3(1.1f, 0.02f, len), matSentier, 2f, false);
            go.transform.rotation = Quaternion.LookRotation(new Vector3(b.x - a.x, 0f, b.y - a.y));
        }
    }

    // ---------------------------------------------------------------- Matériaux et maillages de la forêt
    static Material matBouleau, matBranche, matBoisMort, matHerbeSeche, matBaies, matSentier;
    static Mesh meshSphere, meshCylindre, meshPin, meshBouleau, meshMort, meshBuisson, meshHoux, meshTouffe, meshFougere, meshTronc, meshSouche;
    static Mesh[] meshRochers;

    static void MaterialsForet()
    {
        var bouleauTex = MakeTexture("bouleau", 64, (u, v) =>
        {
            float k = 0.84f + 0.10f * (TNoise(u, v, 9f, 4f, 8f) - 0.5f);
            if (TNoise(u, v, 1.5f, 12f, 3f) > 0.66f) k = 0.14f;      // marques sombres horizontales de l'écorce
            return new Color(k, k * 0.98f, k * 0.94f, 1f);
        });
        var sentierTex = MakeTexture("sentier_neige", 64, (u, v) =>
        {
            float k = 0.60f + 0.12f * TNoise(u, v, 6f, 6f, 4f) + 0.04f * TNoise(u, v, 30f, 30f, 9f);
            return new Color(k * 0.96f, k * 0.99f, k, 1f);           // neige piétinée, légèrement grise
        });
        matBouleau = MakeMat("M_bouleau", bouleauTex, Color.white, 0.1f, 0f, null);
        matBranche = MakeMat("M_branche_fine", null, new Color(0.10f, 0.075f, 0.06f), 0.05f, 0f, null);
        matBoisMort = MakeMat("M_bois_mort", null, new Color(0.22f, 0.19f, 0.16f), 0.05f, 0f, null);
        matHerbeSeche = MakeMat("M_herbe_seche", null, new Color(0.46f, 0.40f, 0.22f), 0.05f, 0f, null);
        matBaies = MakeMat("M_baies", null, new Color(0.70f, 0.04f, 0.04f), 0.5f, 0f, new Color(0.06f, 0f, 0f));
        matSentier = MakeMat("M_sentier", sentierTex, Color.white, 0.1f, 0f, null);

        meshSphere = MeshPrim(PrimitiveType.Sphere);
        meshCylindre = MeshPrim(PrimitiveType.Cylinder);
        meshPin = MeshPinForme();
        meshBouleau = MeshBouleauForme();
        meshMort = MeshMortForme();
        meshBuisson = MeshBuissonForme(false);
        meshHoux = MeshBuissonForme(true);
        meshTouffe = MeshTouffeForme();
        meshFougere = MeshFougereForme();
        meshTronc = MeshTroncForme();
        meshSouche = MeshSoucheForme();
        meshRochers = new[] { MeshRocherForme(1), MeshRocherForme(2), MeshRocherForme(3) };
    }

    static Mesh MeshPrim(PrimitiveType t)
    {
        var tmp = GameObject.CreatePrimitive(t);
        var m = tmp.GetComponent<MeshFilter>().sharedMesh;
        Object.DestroyImmediate(tmp);
        return m;
    }

    static void Ajoute(List<CombineInstance> l, Mesh m, Vector3 pos, Vector3 euler, Vector3 echelle)
    {
        l.Add(new CombineInstance { mesh = m, transform = Matrix4x4.TRS(pos, Quaternion.Euler(euler), echelle) });
    }

    // Un maillage à plusieurs matériaux : un sous-maillage par groupe
    static Mesh Assemble(string nom, params List<CombineInstance>[] groupes)
    {
        var parts = new CombineInstance[groupes.Length];
        for (int i = 0; i < groupes.Length; i++)
        {
            var m = new Mesh();
            m.CombineMeshes(groupes[i].ToArray(), true, true);
            parts[i] = new CombineInstance { mesh = m, transform = Matrix4x4.identity };
        }
        var r = new Mesh { name = nom };
        r.CombineMeshes(parts, false, false);
        r.RecalculateBounds();
        return r;
    }

    // Pin : long tronc nu, couronne irrégulière en haut
    static Mesh MeshPinForme()
    {
        var ecorce = new List<CombineInstance>(); var vert = new List<CombineInstance>(); var neige = new List<CombineInstance>();
        Ajoute(ecorce, meshCylindre, new Vector3(0f, 2.7f, 0f), Vector3.zero, new Vector3(0.3f, 2.7f, 0.3f));
        Ajoute(ecorce, meshCylindre, new Vector3(0.45f, 4.2f, 0.1f), new Vector3(0f, 0f, -35f), new Vector3(0.09f, 0.6f, 0.09f));
        Ajoute(ecorce, meshCylindre, new Vector3(-0.4f, 3.9f, -0.2f), new Vector3(0f, 0f, 40f), new Vector3(0.08f, 0.55f, 0.08f));
        Ajoute(vert, meshSphere, new Vector3(0f, 5.3f, 0f), Vector3.zero, new Vector3(2.2f, 1.1f, 2.2f));
        Ajoute(vert, meshSphere, new Vector3(0.8f, 4.6f, 0.2f), Vector3.zero, new Vector3(1.7f, 0.9f, 1.5f));
        Ajoute(vert, meshSphere, new Vector3(-0.7f, 4.8f, -0.4f), Vector3.zero, new Vector3(1.6f, 0.9f, 1.6f));
        Ajoute(neige, meshSphere, new Vector3(0f, 5.72f, 0f), Vector3.zero, new Vector3(1.6f, 0.3f, 1.6f));
        Ajoute(neige, meshSphere, new Vector3(0.8f, 4.95f, 0.2f), Vector3.zero, new Vector3(1.1f, 0.25f, 1.0f));
        return Assemble("Pin", ecorce, vert, neige);
    }

    // Bouleau d'hiver : tronc blanc, branches nues
    static Mesh MeshBouleauForme()
    {
        var tronc = new List<CombineInstance>(); var branches = new List<CombineInstance>();
        Ajoute(tronc, meshCylindre, new Vector3(0f, 2.1f, 0f), Vector3.zero, new Vector3(0.22f, 2.1f, 0.22f));
        for (int k = 0; k < 10; k++)
        {
            float h = 2.2f + 0.18f * k;
            float yaw = k * 137.5f;
            float pente = 28f + (k % 4) * 9f;
            Quaternion q = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(0f, 0f, -pente);
            float len = 0.9f - 0.04f * k;
            Vector3 centre = new Vector3(0f, h, 0f) + q * new Vector3(0f, len / 2f, 0f);
            branches.Add(new CombineInstance { mesh = meshCylindre, transform = Matrix4x4.TRS(centre, q, new Vector3(0.05f, len / 2f, 0.05f)) });
            Vector3 bout = new Vector3(0f, h, 0f) + q * new Vector3(0f, len, 0f);
            Quaternion q2 = q * Quaternion.Euler(0f, 0f, 35f);
            branches.Add(new CombineInstance { mesh = meshCylindre, transform = Matrix4x4.TRS(bout + q2 * new Vector3(0f, 0.2f, 0f), q2, new Vector3(0.03f, 0.2f, 0.03f)) });
        }
        return Assemble("Bouleau", tronc, branches);
    }

    // Arbre mort tordu
    static Mesh MeshMortForme()
    {
        var bois = new List<CombineInstance>(); var neige = new List<CombineInstance>();
        Ajoute(bois, meshCylindre, new Vector3(0f, 1.0f, 0f), new Vector3(0f, 0f, 3f), new Vector3(0.36f, 1.0f, 0.36f));
        Ajoute(bois, meshCylindre, new Vector3(0.12f, 2.5f, 0f), new Vector3(0f, 0f, 8f), new Vector3(0.28f, 0.75f, 0.28f));
        Ajoute(bois, meshCylindre, new Vector3(0.32f, 3.5f, 0f), new Vector3(0f, 0f, 16f), new Vector3(0.2f, 0.55f, 0.2f));
        float[] yaw = { 0f, 70f, 150f, 220f, 290f, 340f };
        float[] hh = { 1.9f, 2.4f, 2.9f, 3.3f, 3.6f, 2.2f };
        for (int k = 0; k < 6; k++)
        {
            Quaternion q = Quaternion.Euler(0f, yaw[k], 0f) * Quaternion.Euler(0f, 0f, -(55f + 8f * (k % 3)));
            float len = 0.9f - 0.07f * k;
            Vector3 b0 = new Vector3(0.15f, hh[k], 0f);
            bois.Add(new CombineInstance { mesh = meshCylindre, transform = Matrix4x4.TRS(b0 + q * new Vector3(0f, len / 2f, 0f), q, new Vector3(0.07f, len / 2f, 0.07f)) });
            neige.Add(new CombineInstance { mesh = meshSphere, transform = Matrix4x4.TRS(b0 + q * new Vector3(0f, len * 0.6f, 0.04f) + Vector3.up * 0.05f, Quaternion.identity, new Vector3(0.28f, 0.07f, 0.12f)) });
        }
        return Assemble("ArbreMort", bois, neige);
    }

    // Buisson enneigé ; le houx a en plus des baies rouges
    static Mesh MeshBuissonForme(bool houx)
    {
        var vert = new List<CombineInstance>(); var neige = new List<CombineInstance>(); var baies = new List<CombineInstance>();
        var r = new System.Random(houx ? 77 : 55);
        for (int k = 0; k < 5; k++)
        {
            Vector3 c = new Vector3((float)(r.NextDouble() - 0.5) * 0.9f, 0.3f + 0.1f * (float)r.NextDouble(), (float)(r.NextDouble() - 0.5) * 0.9f);
            float d = 0.7f + 0.5f * (float)r.NextDouble();
            Ajoute(vert, meshSphere, c, Vector3.zero, new Vector3(d, d * 0.75f, d));
            if (k < 3) Ajoute(neige, meshSphere, c + new Vector3(0f, d * 0.33f, 0f), Vector3.zero, new Vector3(d * 0.75f, d * 0.2f, d * 0.75f));
        }
        if (houx)
        {
            for (int k = 0; k < 14; k++)
            {
                float a = k * 0.9f, h = 0.35f + 0.12f * (k % 4);
                Ajoute(baies, meshSphere, new Vector3(Mathf.Cos(a) * (0.35f + 0.1f * (k % 3)), h, Mathf.Sin(a) * (0.35f + 0.1f * (k % 3))), Vector3.zero, Vector3.one * 0.08f);
            }
            return Assemble("Houx", vert, neige, baies);
        }
        return Assemble("Buisson", vert, neige);
    }

    // Touffe d'herbes sèches qui dépassent de la neige
    static Mesh MeshTouffeForme()
    {
        var herbe = new List<CombineInstance>();
        for (int k = 0; k < 11; k++)
        {
            float len = 0.4f + 0.12f * (k % 3);
            Quaternion q = Quaternion.Euler(12f + (k % 4) * 8f, k * 33f, 0f);
            herbe.Add(new CombineInstance { mesh = meshCylindre, transform = Matrix4x4.TRS(q * new Vector3(0f, len / 2f, 0f), q, new Vector3(0.018f, len / 2f, 0.018f)) });
        }
        return Assemble("Touffe", herbe);
    }

    // Fougère sèche : des frondes en éventail
    static Mesh MeshFougereForme()
    {
        var fronde = new List<CombineInstance>();
        var cube = MeshPrim(PrimitiveType.Cube);
        for (int k = 0; k < 9; k++)
        {
            Quaternion q = Quaternion.Euler(-(30f + 10f * (k % 3)), k * 40f, 0f);
            fronde.Add(new CombineInstance { mesh = cube, transform = Matrix4x4.TRS(q * new Vector3(0f, 0f, 0.28f), q, new Vector3(0.08f, 0.008f, 0.56f)) });
        }
        return Assemble("Fougere", fronde);
    }

    static Mesh MeshTroncForme()
    {
        var ecorce = new List<CombineInstance>(); var neige = new List<CombineInstance>();
        var cube = MeshPrim(PrimitiveType.Cube);
        Ajoute(ecorce, meshCylindre, new Vector3(0f, 0.26f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.26f, 1.7f, 0.26f));
        Ajoute(ecorce, meshCylindre, new Vector3(0.6f, 0.5f, 0.15f), new Vector3(35f, 0f, 0f), new Vector3(0.05f, 0.18f, 0.05f));
        Ajoute(ecorce, meshCylindre, new Vector3(-0.8f, 0.45f, -0.18f), new Vector3(-30f, 0f, 0f), new Vector3(0.05f, 0.16f, 0.05f));
        Ajoute(neige, cube, new Vector3(0f, 0.53f, 0f), Vector3.zero, new Vector3(3.0f, 0.06f, 0.3f));
        return Assemble("TroncTombe", ecorce, neige);
    }

    static Mesh MeshSoucheForme()
    {
        var ecorce = new List<CombineInstance>(); var neige = new List<CombineInstance>();
        Ajoute(ecorce, meshCylindre, new Vector3(0f, 0.25f, 0f), Vector3.zero, new Vector3(0.64f, 0.25f, 0.64f));
        Ajoute(neige, meshCylindre, new Vector3(0f, 0.52f, 0f), Vector3.zero, new Vector3(0.68f, 0.03f, 0.68f));
        return Assemble("Souche", ecorce, neige);
    }

    static Mesh MeshRocherForme(int graine)
    {
        var roche = new List<CombineInstance>(); var neige = new List<CombineInstance>();
        var r = new System.Random(graine * 31);
        float hMax = 0f; Vector3 cMax = Vector3.zero; Vector3 sMax = Vector3.one;
        for (int k = 0; k < 3; k++)
        {
            Vector3 s = new Vector3(0.8f + 0.8f * (float)r.NextDouble(), 0.5f + 0.4f * (float)r.NextDouble(), 0.8f + 0.6f * (float)r.NextDouble());
            Vector3 c = new Vector3((float)(r.NextDouble() - 0.5) * 0.9f, s.y * 0.35f, (float)(r.NextDouble() - 0.5) * 0.9f);
            Ajoute(roche, meshSphere, c, new Vector3(0f, (float)r.NextDouble() * 180f, 0f), s);
            if (c.y + s.y / 2f > hMax) { hMax = c.y + s.y / 2f; cMax = c; sMax = s; }
        }
        Ajoute(neige, meshSphere, new Vector3(cMax.x, hMax - 0.03f, cMax.z), Vector3.zero, new Vector3(sMax.x * 0.7f, 0.14f, sMax.z * 0.7f));
        return Assemble("Rocher" + graine, roche, neige);
    }

    // ---------------------------------------------------------------- Forêt : arbres variés, sous-bois, sentiers
    static bool ArbreAutorise(float x, float z)
    {
        if (x > GX0 - 2.5f && x < GX1 + 2.5f && z > GZ0 - 2.5f && z < GZ1 + 2.5f) return false;                        // jardin
        if (x > GX1 - 1f && x < TUNNEL_X + 20f && z > ROUTE_Z0 - 0.8f && z < ROUTE_Z1 + 0.8f) return false;           // la route reste dégagée jusqu'au tunnel
        if (x > GX1 - 1f && x < AIRE_X1 + 2f && z > AIRE_Z0 - 1f && z < AIRE_Z1 + 1f) return false;                   // aire de retournement
        if ((x - MIRADOR_X) * (x - MIRADOR_X) + (z - MIRADOR_Z) * (z - MIRADOR_Z) < 4.5f * 4.5f) return false;        // mirador de chasse
        if (Mathf.Abs(x - MIRADOR_X) < 1.8f && z > AIRE_Z1 - 0.5f && z < MIRADOR_Z) return false;                      // petit chemin du mirador
        if (x > TUNNEL_X - 5f) return false;                                                                            // devant la falaise
        if (DistSentier(x, z) < 1.8f) return false;                                                                     // sentiers de chasse
        return DistZone(x, z) <= MARGE_ZONE;
    }

    // Les plantes peuvent s'approcher plus près de la route, mais jamais dessus
    static bool PlanteAutorisee(float x, float z)
    {
        if (x > GX0 - 1.5f && x < GX1 + 1.5f && z > GZ0 - 1.5f && z < GZ1 + 1.5f) return false;                        // le jardin a ses propres buissons
        if (x > GX1 - 1f && x < TUNNEL_X + 20f && z > ROUTE_Z0 - 0.4f && z < ROUTE_Z1 + 0.4f) return false;           // la route
        if (x > GX1 - 1f && x < AIRE_X1 + 0.6f && z > AIRE_Z0 - 0.6f && z < AIRE_Z1 + 0.6f) return false;             // aire de retournement
        if ((x - MIRADOR_X) * (x - MIRADOR_X) + (z - MIRADOR_Z) * (z - MIRADOR_Z) < 2.2f * 2.2f) return false;
        if (Mathf.Abs(x - MIRADOR_X) < 1.1f && z > AIRE_Z1 - 0.5f && z < MIRADOR_Z) return false;
        if (x > TUNNEL_X - 3f) return false;
        if (DistSentier(x, z) < 0.7f) return false;
        return DistZone(x, z) <= MARGE_ZONE;
    }

    static void BuildForestZone(System.Random rng)
    {
        foliageMesh = null;
        MaterialsForet();
        BuildSentiers();
        var forest = new GameObject("Foret").transform;
        forest.SetParent(outG, false);
        var placed = new List<Vector2>();

        // Rideau dense de sapins et de pins le long des murs invisibles (une rangée dedans, une dehors) : on ne voit jamais le bord de la zone
        foreach (var s in ListeSegments())
        {
            Vector2 a = new Vector2(s.x0, s.z0), b = new Vector2(s.x1, s.z1);
            float len = Vector2.Distance(a, b);
            int n = Mathf.Max(1, Mathf.RoundToInt(len / 3f));
            Vector2 dir = (b - a) / Mathf.Max(0.01f, len);
            Vector2 dehors = new Vector2(s.nx, s.nz);
            for (int i = 0; i <= n; i++)
            {
                Vector2 p = a + dir * (len * i / n);
                float j1 = (float)rng.NextDouble() - 0.5f, j2 = (float)rng.NextDouble() - 0.5f;
                if (rng.NextDouble() < 0.8) ArbreZone(forest, rng, p - dehors * 0.7f + dir * j1 * 1.5f, placed, 0.9f + 0.8f * (float)rng.NextDouble());
                else ArbrePin(forest, rng, p - dehors * 0.7f + dir * j1 * 1.5f, placed);
                ArbreZone(forest, rng, p + dehors * 2.4f + dir * j2 * 1.5f, placed, 0.9f + 0.8f * (float)rng.NextDouble());
            }
        }

        // Arbres variés répartis au hasard sur toute la zone jouable et sa bande boisée :
        // sapins (grands et jeunes), pins, bouleaux d'hiver, arbres morts
        int count = 0;
        float xa = LX0 - MARGE_ZONE, xb = TUNNEL_X - 4f, za = LZ0 - MARGE_ZONE, zb = LZ1 + MARGE_ZONE;
        for (int tries = 0; tries < 40000 && count < 640; tries++)
        {
            float x = Mathf.Lerp(xa, xb, (float)rng.NextDouble());
            float z = Mathf.Lerp(za, zb, (float)rng.NextDouble());
            if (!ArbreAutorise(x, z)) continue;
            bool libre = true;
            foreach (var q in placed)
                if ((q.x - x) * (q.x - x) + (q.y - z) * (q.y - z) < 3.6f * 3.6f) { libre = false; break; }
            if (!libre) continue;
            Vector2 pos = new Vector2(x, z);
            double r = rng.NextDouble();
            if (r < 0.46) ArbreZone(forest, rng, pos, placed, 0.8f + 0.8f * (float)rng.NextDouble());        // sapin
            else if (r < 0.60) ArbreZone(forest, rng, pos, placed, 0.4f + 0.3f * (float)rng.NextDouble());   // jeune sapin
            else if (r < 0.76) ArbrePin(forest, rng, pos, placed);
            else if (r < 0.90) ArbreBouleau(forest, rng, pos, placed);
            else ArbreMort(forest, rng, pos, placed);
            count++;
        }

        BuildSousBois(forest, rng, placed);
    }

    static GameObject Pose(Transform parent, string nom, Mesh mesh, Material[] mats, Vector3 pos, float yaw, Vector3 echelle, bool ombre)
    {
        var go = new GameObject(nom);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        go.transform.localScale = echelle;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterials = mats;
        if (!ombre) mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        go.isStatic = true;
        return go;
    }

    static void CollierTronc(GameObject go, Vector2 pos, float rayon, float hauteur)
    {
        if (DistZone(pos.x, pos.y) > 0.5f) return;        // hors des murs invisibles : décor seulement
        var cc = go.AddComponent<CapsuleCollider>();
        cc.radius = rayon;
        cc.height = hauteur;
        cc.center = new Vector3(0f, hauteur / 2f, 0f);
    }

    static void ArbreZone(Transform parent, System.Random rng, Vector2 pos, List<Vector2> placed, float s)
    {
        if (!ArbreAutorise(pos.x, pos.y)) return;
        placed.Add(pos);

        var tronc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);   // le tronc garde son collider dans la zone jouable
        tronc.name = "Tronc";
        tronc.transform.SetParent(parent, false);
        tronc.transform.position = new Vector3(pos.x, 1.5f * s, pos.y);
        tronc.transform.localScale = new Vector3(0.36f * s, 1.5f * s, 0.36f * s);
        tronc.GetComponent<MeshRenderer>().sharedMaterial = matEcorce;
        if (DistZone(pos.x, pos.y) > 0.5f) Object.DestroyImmediate(tronc.GetComponent<Collider>());   // hors des murs invisibles : décor seulement
        tronc.isStatic = true;

        var feu = new GameObject("Feuillage");
        feu.transform.SetParent(parent, false);
        feu.transform.position = new Vector3(pos.x, 0f, pos.y);
        feu.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
        feu.transform.localScale = Vector3.one * s;
        feu.AddComponent<MeshFilter>().sharedMesh = FoliageMesh();
        feu.AddComponent<MeshRenderer>().sharedMaterials = new[] { matPinForet, matPinForet, matPinForet, matNeigeBlanche, matNeigeBlanche, matNeigeBlanche };
        feu.isStatic = true;
    }

    static void ArbrePin(Transform parent, System.Random rng, Vector2 pos, List<Vector2> placed)
    {
        if (!ArbreAutorise(pos.x, pos.y)) return;
        placed.Add(pos);
        float s = 0.85f + 0.5f * (float)rng.NextDouble();
        var go = Pose(parent, "Pin", meshPin, new[] { matEcorce, matPinForet, matNeigeBlanche },
                      new Vector3(pos.x, 0f, pos.y), (float)rng.NextDouble() * 360f, Vector3.one * s, true);
        CollierTronc(go, pos, 0.16f, 3f);
    }

    static void ArbreBouleau(Transform parent, System.Random rng, Vector2 pos, List<Vector2> placed)
    {
        if (!ArbreAutorise(pos.x, pos.y)) return;
        placed.Add(pos);
        float s = 0.8f + 0.5f * (float)rng.NextDouble();
        var go = Pose(parent, "Bouleau", meshBouleau, new[] { matBouleau, matBranche },
                      new Vector3(pos.x, 0f, pos.y), (float)rng.NextDouble() * 360f, Vector3.one * s, true);
        CollierTronc(go, pos, 0.14f, 3f);
    }

    static void ArbreMort(Transform parent, System.Random rng, Vector2 pos, List<Vector2> placed)
    {
        if (!ArbreAutorise(pos.x, pos.y)) return;
        placed.Add(pos);
        float s = 0.8f + 0.5f * (float)rng.NextDouble();
        var go = Pose(parent, "Arbre_mort", meshMort, new[] { matBoisMort, matNeigeBlanche },
                      new Vector3(pos.x, 0f, pos.y), (float)rng.NextDouble() * 360f, Vector3.one * s, true);
        CollierTronc(go, pos, 0.2f, 3f);
    }

    // Sous-bois : herbes sèches, fougères, buissons, houx, rochers, troncs tombés, souches
    static void BuildSousBois(Transform forest, System.Random rng, List<Vector2> arbres)
    {
        var sousBois = new GameObject("Sous_bois").transform;
        sousBois.SetParent(forest, false);
        var plantes = new List<Vector2>();
        float xa = LX0 - MARGE_ZONE, xb = TUNNEL_X - 3f, za = LZ0 - MARGE_ZONE, zb = LZ1 + MARGE_ZONE;
        int count = 0;
        for (int tries = 0; tries < 70000 && count < 1100; tries++)
        {
            float x = Mathf.Lerp(xa, xb, (float)rng.NextDouble());
            float z = Mathf.Lerp(za, zb, (float)rng.NextDouble());
            if (!PlanteAutorisee(x, z)) continue;
            bool libre = true;
            foreach (var q in arbres)
                if ((q.x - x) * (q.x - x) + (q.y - z) * (q.y - z) < 1.0f) { libre = false; break; }
            if (!libre) continue;
            foreach (var q in plantes)
                if ((q.x - x) * (q.x - x) + (q.y - z) * (q.y - z) < 1.6f) { libre = false; break; }
            if (!libre) continue;

            Vector2 pos = new Vector2(x, z);
            Vector3 p3 = new Vector3(x, 0f, z);
            float yaw = (float)rng.NextDouble() * 360f;
            float s = 0.8f + 0.6f * (float)rng.NextDouble();
            double r = rng.NextDouble();
            bool dansZone = DistZone(x, z) <= 0.5f;
            GameObject go;
            if (r < 0.40) go = Pose(sousBois, "Herbes_seches", meshTouffe, new[] { matHerbeSeche }, p3, yaw, Vector3.one * s, false);
            else if (r < 0.54) go = Pose(sousBois, "Fougere", meshFougere, new[] { matHerbeSeche }, p3, yaw, Vector3.one * s, false);
            else if (r < 0.68) go = Pose(sousBois, "Buisson", meshBuisson, new[] { matPinForet, matNeigeBlanche }, p3, yaw, Vector3.one * s, true);
            else if (r < 0.75) go = Pose(sousBois, "Houx", meshHoux, new[] { matPinForet, matNeigeBlanche, matBaies }, p3, yaw, Vector3.one * s, true);
            else if (r < 0.84)
            {
                go = Pose(sousBois, "Rocher", meshRochers[rng.Next(meshRochers.Length)], new[] { matRoche, matNeigeBlanche }, p3, yaw, Vector3.one * (0.7f + 0.8f * (float)rng.NextDouble()), true);
                if (dansZone) { var sc = go.AddComponent<SphereCollider>(); sc.radius = 0.55f; sc.center = new Vector3(0f, 0.3f, 0f); }
            }
            else if (r < 0.92)
            {
                go = Pose(sousBois, "Tronc_tombe", meshTronc, new[] { matEcorce, matNeigeBlanche }, p3, yaw, Vector3.one * s, true);
                if (dansZone) { var bc = go.AddComponent<BoxCollider>(); bc.center = new Vector3(0f, 0.26f, 0f); bc.size = new Vector3(3.4f, 0.5f, 0.5f); }
            }
            else
            {
                go = Pose(sousBois, "Souche", meshSouche, new[] { matEcorce, matNeigeBlanche }, p3, yaw, Vector3.one * s, true);
                if (dansZone) { var cc = go.AddComponent<CapsuleCollider>(); cc.radius = 0.32f; cc.height = 0.5f; cc.center = new Vector3(0f, 0.25f, 0f); }
            }
            plantes.Add(pos);
            count++;
        }
    }
}
