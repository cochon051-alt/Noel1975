using System.Collections.Generic;
using UnityEngine;

/// <summary>Liste des sons du jeu (voir SonsProcedural).</summary>
public enum Son
{
    PasBois, PasTuile, PasDalle, PasNeige,
    PorteOuvre, PorteFerme, PorteVerrouillee,
    TrappeOuvre, TrappeFerme, Raclement, CachettePorte, Echelle,
    Ramasse, Clic, Portiere, MoteurVoiture, PassageVoiture,
    TelSonnerie, TelTonalite, TelAttente, TelOccupe, TelDecroche, TelRaccroche, Parasites,
    Scie, Musique, CleCasse
}

/// <summary>
/// Tous les sons du jeu sont fabriqués par le code au premier usage (aucun fichier audio à importer) :
/// pas (bois, carrelage, pierre, neige), portes, trappe, voiture, téléphone à cadran, musique de la radio.
/// Les sons sont mis en mémoire : ils ne sont calculés qu'une seule fois.
/// </summary>
public static class SonsProcedural
{
    const int SR = 22050;
    static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
    static System.Random rng = new System.Random(1975);

    // ------------------------------------------------------------------ Accès aux sons
    public static AudioClip Get(Son s, int variante = 0)
    {
        string cle = s + "_" + variante;
        AudioClip c = EnCache(cle);
        if (c != null) return c;
        // Vrai enregistrement : si le fichier Assets/Resources/Sons/<Nom>_<variante>.wav existe (ex. PasNeige_0.wav), il remplace le son fabriqué
        AudioClip reel = Resources.Load<AudioClip>("Sons/" + cle);
        if (reel != null) { cache[cle] = reel; return reel; }
        float[] d;
        switch (s)
        {
            case Son.PasBois: d = PasBois(variante, false); break;
            case Son.PasTuile: d = PasBois(variante, true); break;
            case Son.PasDalle: d = PasDalle(variante); break;
            case Son.PasNeige: d = PasNeige(variante); break;
            case Son.PorteOuvre: d = GrincementDoux(0.6f, 110f, 150f, 21); break;
            case Son.PorteFerme: d = Choc(50f, 0.5f, 0.35f, 22, 0.03f, 0f, 900f, 0.6f); break;
            case Son.PorteVerrouillee: d = Verrouillee(); break;
            case Son.TrappeOuvre: d = GrincementDoux(0.9f, 70f, 100f, 23); break;
            case Son.TrappeFerme: d = Choc(38f, 0.8f, 0.5f, 24, 0.05f, 0f, 700f, 0.7f); break;
            case Son.Raclement: d = Raclement(); break;
            case Son.CachettePorte: d = GrincementDoux(0.45f, 130f, 170f, 25); break;
            case Son.Echelle: d = Echelle(); break;
            case Son.Ramasse: d = Ramasse(); break;
            case Son.Clic: d = Clic(); break;
            case Son.Portiere: d = Choc(70f, 0.6f, 0.9f, 26, 0.05f, 0.15f, 2500f, 0.8f); break;
            case Son.MoteurVoiture: d = Moteur(); break;
            case Son.PassageVoiture: d = PassageVoiture(); break;
            case Son.TelSonnerie: d = TelSonnerie(); break;
            case Son.TelTonalite: d = Tonalite(1f, 1f, 1f, 0f); break;
            case Son.TelAttente: d = Tonalite(3f, 1f, 1f, 0f); break;
            case Son.TelOccupe: d = Tonalite(0.7f, 0.35f, 0.35f, 0f); break;
            case Son.TelDecroche: d = Clac(0.18f, 900f, 0.5f, 31); break;
            case Son.TelRaccroche: d = Clac(0.25f, 700f, 0.7f, 32); break;
            case Son.Parasites: d = Parasites(); break;
            case Son.Scie: d = Scie(); break;
            case Son.Musique: d = Musique(); break;
            case Son.CleCasse: d = Clac(0.4f, 3400f, 0.9f, 33); break;
            default: d = new float[SR / 10]; break;
        }
        return Stocker(cle, d);
    }

    /// <summary>Bruit d'un chiffre composé au cadran rotatif (le 0 fait 10 impulsions).</summary>
    public static AudioClip Cadran(int chiffre)
    {
        string cle = "cadran_" + chiffre;
        AudioClip c = EnCache(cle);
        if (c != null) return c;

        int impulsions = chiffre == 0 ? 10 : Mathf.Clamp(chiffre, 1, 9);
        float debut = 0.10f;
        float retour = impulsions * 0.1f;
        var d = Tampon(debut + retour + 0.15f);
        var r = new System.Random(500 + chiffre);
        // le doigt engage le disque
        for (int j = 0; j < (int)(0.02f * SR); j++)
            d[j] += Bruit(r) * Mathf.Exp(-j * 5f / (0.02f * SR)) * 0.5f;
        // ronronnement du disque qui revient
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR - debut;
            if (t > 0f && t < retour) d[i] += Bruit(r) * 0.07f;
        }
        // une impulsion (petit « tic ») toutes les 0,1 s
        for (int p = 1; p <= impulsions; p++)
        {
            int i0 = (int)((debut + p * 0.1f) * SR);
            for (int j = 0; j < (int)(0.02f * SR) && i0 + j < d.Length; j++)
            {
                float tt = j / (float)SR;
                d[i0 + j] += Mathf.Sin(2f * Mathf.PI * 1100f * tt) * Mathf.Exp(-tt * 350f) * 0.6f
                           + Bruit(r) * Mathf.Exp(-tt * 500f) * 0.5f;
            }
        }
        PasseBas(d, 4500f);
        Normaliser(d, 0.55f);
        return Stocker(cle, d);
    }

    // ------------------------------------------------------------------ Lecture
    /// <summary>Joue un son à un endroit de la scène (s'entend de moins en moins en s'éloignant).</summary>
    public static void Jouer3D(Son s, Vector3 pos, float volume = 1f, int variante = 0, float portee = 25f)
    {
        JouerClip3D(Get(s, variante), pos, volume, 1f, portee);
    }

    public static void JouerClip3D(AudioClip c, Vector3 pos, float volume, float pitch, float portee)
    {
        var go = new GameObject("Son_" + c.name);
        go.transform.position = pos;
        var a = go.AddComponent<AudioSource>();
        a.clip = c;
        a.spatialBlend = 1f;
        a.rolloffMode = AudioRolloffMode.Linear;
        a.minDistance = 1.5f;
        a.maxDistance = portee;
        a.volume = volume;
        a.pitch = pitch;
        a.Play();
        Object.Destroy(go, c.length / Mathf.Max(0.1f, pitch) + 0.3f);
    }

    /// <summary>Joue un son dans la tête du joueur (sans position).</summary>
    public static void Jouer2D(Son s, float volume = 1f, int variante = 0)
    {
        var c = Get(s, variante);
        var go = new GameObject("Son2D_" + c.name);
        var a = go.AddComponent<AudioSource>();
        a.clip = c;
        a.spatialBlend = 0f;
        a.volume = volume;
        a.Play();
        Object.Destroy(go, c.length + 0.3f);
    }

    // ------------------------------------------------------------------ Outils
    static AudioClip EnCache(string cle)
    {
        AudioClip c;
        if (cache.TryGetValue(cle, out c) && c != null) return c;
        return null;
    }

    static AudioClip Stocker(string cle, float[] d)
    {
        var c = AudioClip.Create("son_" + cle, d.Length, 1, SR, false);
        c.SetData(d, 0);
        cache[cle] = c;
        return c;
    }

    static float Bruit(System.Random r) { return (float)(r.NextDouble() * 2.0 - 1.0); }
    static float Rnd() { return (float)(rng.NextDouble() * 2.0 - 1.0); }
    static float[] Tampon(float sec) { return new float[Mathf.Max(1, (int)(sec * SR))]; }

    static void Normaliser(float[] d, float pic)
    {
        float m = 0f;
        for (int i = 0; i < d.Length; i++) { float a = Mathf.Abs(d[i]); if (a > m) m = a; }
        if (m < 1e-5f) return;
        float g = pic / m;
        for (int i = 0; i < d.Length; i++) d[i] *= g;
    }

    static void PasseBas(float[] d, float fc)
    {
        float a = 1f - Mathf.Exp(-2f * Mathf.PI * fc / SR);
        float y = 0f;
        for (int i = 0; i < d.Length; i++) { y += a * (d[i] - y); d[i] = y; }
    }

    static void PasseHaut(float[] d, float fc)
    {
        float a = 1f - Mathf.Exp(-2f * Mathf.PI * fc / SR);
        float y = 0f;
        for (int i = 0; i < d.Length; i++) { y += a * (d[i] - y); d[i] = d[i] - y; }
    }

    static void Echo(float[] d, float delaiSec, float gain)
    {
        int dl = (int)(delaiSec * SR);
        for (int i = dl; i < d.Length; i++) d[i] += d[i - dl] * gain;
    }

    // ------------------------------------------------------------------ Pas (modèle d'un vrai pas : talon, puis pointe du pied)
    // Rafale de bruit filtrée (un « tac » de semelle, un grain de neige qui casse…)
    static float[] Rafale(System.Random r, float sec, float hp, float lp, float decay)
    {
        var b = Tampon(sec);
        for (int i = 0; i < b.Length; i++)
        {
            float t = i / (float)SR;
            b[i] = Bruit(r) * Mathf.Exp(-t * decay);
        }
        if (hp > 0f) PasseHaut(b, hp);
        if (lp > 0f) PasseBas(b, lp);
        return b;
    }

    static void Ajouter(float[] d, float[] b, int debut, float gain)
    {
        for (int i = 0; i < b.Length; i++)
        {
            int k = debut + i;
            if (k < 0 || k >= d.Length) continue;
            d[k] += b[i] * gain;
        }
    }

    // Résonance qui s'éteint (le plancher ou le carrelage qui « sonne »)
    static void Resonance(float[] d, int debut, float f, float decay, float gain)
    {
        for (int i = 0; debut + i < d.Length; i++)
        {
            float t = i / (float)SR;
            float e = Mathf.Exp(-t * decay);
            if (e < 0.003f) break;
            d[debut + i] += Mathf.Sin(2f * Mathf.PI * f * t) * e * gain * (1f - Mathf.Exp(-t * 900f));
        }
    }

    static float[] PasBois(int v, bool tuile)
    {
        var r = new System.Random(100 + v * 13 + (tuile ? 70 : 0));
        var d = Tampon(tuile ? 0.5f : 0.42f);
        float jit = 0.9f + 0.2f * (float)r.NextDouble();
        int t0 = (int)(0.004f * SR);

        // 1) le talon frappe le sol
        if (!tuile)
        {
            Resonance(d, t0, 95f * jit, 38f, 0.9f);     // le plancher résonne
            Resonance(d, t0, 190f * jit, 55f, 0.35f);
            Resonance(d, t0, 420f * jit, 120f, 0.22f);  // le « toc » du talon
            Ajouter(d, Rafale(r, 0.02f, 900f, 3800f, 260f), t0, 0.55f);   // contact de la semelle
        }
        else
        {
            Resonance(d, t0, 130f * jit, 45f, 0.5f);
            Ajouter(d, Rafale(r, 0.012f, 1800f, 7000f, 420f), t0, 0.9f);  // claquement sec du talon
            Resonance(d, t0, 2300f * jit, 160f, 0.18f);                   // le carrelage sonne
        }

        // 2) la pointe du pied se pose, un peu plus faible, une dizaine de centièmes de seconde plus tard
        int t1 = (int)((0.085f + 0.025f * (float)r.NextDouble()) * SR);
        if (!tuile)
        {
            Resonance(d, t1, 110f * jit, 45f, 0.45f);
            Ajouter(d, Rafale(r, 0.015f, 700f, 3000f, 300f), t1, 0.3f);
        }
        else
        {
            Ajouter(d, Rafale(r, 0.01f, 1500f, 6000f, 450f), t1, 0.4f);
            Resonance(d, t1, 150f * jit, 50f, 0.25f);
        }

        // 3) un petit grincement de parquet sur une variante sur trois
        if (!tuile && v % 3 == 2)
        {
            int c0 = t1 + (int)(0.01f * SR);
            int cl = (int)(0.14f * SR);
            float ph = 0f;
            for (int i = 0; i < cl && c0 + i < d.Length; i++)
            {
                float f = 330f + 260f * i / cl;
                ph += 2f * Mathf.PI * f / SR;
                float env = Mathf.Sin(Mathf.PI * i / cl);
                d[c0 + i] += Mathf.Sin(ph) * (0.55f + 0.45f * Mathf.Sin(ph * 0.31f)) * env * 0.12f;
            }
        }

        // 4) un peu de réverbération de pièce
        Echo(d, tuile ? 0.018f : 0.011f, tuile ? 0.3f : 0.18f);
        if (tuile) Echo(d, 0.041f, 0.2f);
        PasseBas(d, tuile ? 9000f : 6500f);
        Normaliser(d, 0.6f);
        return d;
    }

    static float[] PasDalle(int v)
    {
        // Pierre froide de la cave : claquement sec et sourd, qui résonne dans la pièce
        float[] b = PasBois(v + 5, true);
        var d = Tampon(0.85f);
        System.Array.Copy(b, d, b.Length);
        PasseBas(d, 4500f);
        Echo(d, 0.05f, 0.35f);
        Echo(d, 0.113f, 0.22f);
        Echo(d, 0.19f, 0.12f);
        Normaliser(d, 0.6f);
        return d;
    }

    static float[] PasNeige(int v)
    {
        // Neige : une masse de petits craquements (cristaux qui cassent sous le poids), un « foump » sourd et un frottement de semelle
        var r = new System.Random(300 + v * 17);
        var d = Tampon(0.42f);
        int grains = 70 + v * 8;
        for (int k = 0; k < grains; k++)
        {
            float u = (float)r.NextDouble();
            float tpos = u * u * 0.22f;                       // plus dense au début du pas
            int debut = (int)(tpos * SR);
            var g = Rafale(r, 0.004f + 0.008f * (float)r.NextDouble(), 1500f + 1500f * (float)r.NextDouble(), 6500f, 500f);
            Ajouter(d, g, debut, (0.25f + 0.6f * (float)r.NextDouble()) * (1f - tpos * 2.5f));
        }
        Resonance(d, 0, 60f, 30f, 0.35f);                                      // le poids du pied
        Ajouter(d, Rafale(r, 0.3f, 700f, 3500f, 9f), (int)(0.02f * SR), 0.22f); // frottement de la semelle
        if (v % 2 == 1)                                                        // neige froide qui couine
        {
            int c0 = (int)(0.03f * SR);
            int cl = (int)(0.06f * SR);
            float ph = 0f;
            for (int i = 0; i < cl && c0 + i < d.Length; i++)
            {
                ph += 2f * Mathf.PI * (1900f + 200f * i / cl) / SR;
                d[c0 + i] += Mathf.Sin(ph) * Mathf.Sin(Mathf.PI * i / cl) * (0.5f + 0.5f * Bruit(r)) * 0.08f;
            }
        }
        PasseBas(d, 8000f);
        Normaliser(d, 0.6f);
        return d;
    }

    // ------------------------------------------------------------------ Portes, trappe, meubles
    // Grincement de charnière : son qui monte en hauteur, avec des à-coups, et le claquement du loquet au début
    static float[] GrincementDoux(float dur, float f0, float f1, int graine)
    {
        // Petit grincement de charnière, grave et discret, précédé d'un léger « clic » de loquet
        var r = new System.Random(graine);
        var d = Tampon(dur + 0.05f);
        float phase = 0f;
        float lp = 0f;
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            float k = Mathf.Clamp01(t / dur);
            float f = Mathf.Lerp(f0, f1, k) * (1f + 0.015f * Mathf.Sin(2f * Mathf.PI * 5f * t));
            phase += 2f * Mathf.PI * f / SR;
            float s = Mathf.Sin(phase) + 0.35f * Mathf.Sin(2f * phase) + 0.12f * Mathf.Sin(3f * phase);
            float frotte = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * (16f + 6f * k) * t);
            float e = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / dur));
            lp += 0.1f * (Bruit(r) - lp);
            d[i] = (s * 0.35f * frotte + lp * 0.8f) * e * e;
        }
        PasseBas(d, 1100f);
        int lc = (int)(0.012f * SR);
        for (int i = 0; i < lc && i < d.Length; i++)
            d[i] += Mathf.Sin(2f * Mathf.PI * 700f * i / SR) * Mathf.Exp(-i * 6f / lc) * 0.25f;
        Normaliser(d, 0.5f);
        return d;
    }

    // Coup sourd (porte qui se ferme, trappe, portière) avec le clic du loquet
    static float[] Choc(float f0, float dur, float bruit, int graine, float clic, float anneau, float coupure, float niveau)
    {
        var r = new System.Random(graine);
        var d = Tampon(dur);
        float lp = 0f;
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            lp += 0.12f * (Bruit(r) - lp);
            float attaque = 1f - Mathf.Exp(-t * 500f);
            float corps = Mathf.Sin(2f * Mathf.PI * f0 * t * (1f - 0.3f * t)) * Mathf.Exp(-t * 16f);
            float metal = Mathf.Sin(2f * Mathf.PI * 1800f * t) * Mathf.Exp(-t * 40f) * anneau;
            d[i] = (corps + lp * bruit * 5f * Mathf.Exp(-t * 30f) + metal) * attaque;
        }
        int c0 = (int)(clic * SR);
        int lc = (int)(0.01f * SR);
        for (int j = 0; j < lc && c0 + j < d.Length; j++)
            d[c0 + j] += Bruit(r) * Mathf.Exp(-j * 6f / lc) * 0.4f;
        PasseBas(d, coupure);
        Normaliser(d, niveau);
        return d;
    }

    static float[] Verrouillee()
    {
        var r = new System.Random(77);
        var d = Tampon(0.55f);
        float[] debuts = { 0f, 0.17f, 0.30f };
        foreach (float t0 in debuts)
        {
            int i0 = (int)(t0 * SR);
            for (int j = 0; j < (int)(0.2f * SR) && i0 + j < d.Length; j++)
            {
                float t = j / (float)SR;
                float anneau = Mathf.Sin(2f * Mathf.PI * 1900f * t) * 0.3f + Mathf.Sin(2f * Mathf.PI * 2730f * t) * 0.2f;
                float clic = Bruit(r) * Mathf.Exp(-t * 700f);
                float sourd = Mathf.Sin(2f * Mathf.PI * 120f * t) * Mathf.Exp(-t * 60f) * 0.5f;
                d[i0 + j] += anneau * Mathf.Exp(-t * 55f) * 0.5f + clic * 0.4f + sourd;
            }
        }
        PasseBas(d, 3000f);
        Normaliser(d, 0.45f);
        return d;
    }

    static float[] Raclement()
    {
        var r = new System.Random(55);
        var d = Tampon(1.8f);
        float lp = 0f;
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            lp += 0.05f * (Bruit(r) - lp);
            float am = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * 6f * t);
            float env = Mathf.Clamp01(t / 0.15f) * Mathf.Clamp01((1.8f - t) / 0.4f);
            d[i] = (lp * 6f + Mathf.Sin(2f * Mathf.PI * 48f * t) * 0.25f) * am * env;
        }
        Normaliser(d, 0.5f);
        return d;
    }

    // Scie à bois : va-et-vient régulier (environ 2 allers-retours par seconde), bruit granuleux
    static float[] Scie()
    {
        var r = new System.Random(77);
        float duree = 2.4f;
        var d = Tampon(duree);
        float lp = 0f;
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            lp += 0.35f * (Bruit(r) - lp);
            float course = Mathf.Abs(Mathf.Sin(2f * Mathf.PI * 2.2f * t));
            float grain = 0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * 95f * t);
            float env = Mathf.Clamp01(t / 0.1f) * Mathf.Clamp01((duree - t) / 0.25f);
            d[i] = lp * course * grain * env;
        }
        Normaliser(d, 0.5f);
        return d;
    }

    static float[] Echelle()
    {
        var r = new System.Random(66);
        var d = Tampon(0.9f);
        float[] debuts = { 0f, 0.2f, 0.42f, 0.62f };
        for (int k = 0; k < debuts.Length; k++)
        {
            int i0 = (int)(debuts[k] * SR);
            float f0 = 180f + 25f * k;
            for (int j = 0; j < (int)(0.15f * SR) && i0 + j < d.Length; j++)
            {
                float t = j / (float)SR;
                d[i0 + j] += Mathf.Sin(2f * Mathf.PI * f0 * t) * Mathf.Exp(-t * 35f) * 0.7f + Bruit(r) * Mathf.Exp(-t * 220f) * 0.2f;
            }
        }
        PasseBas(d, 1500f);
        Normaliser(d, 0.5f);
        return d;
    }

    static float[] Ramasse()
    {
        var r = new System.Random(44);
        var d = Tampon(0.22f);
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            float e = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.2f));
            d[i] = Bruit(r) * e * e * 0.5f;
        }
        PasseHaut(d, 1200f);
        PasseBas(d, 6000f);
        int c0 = (int)(0.14f * SR);
        for (int j = 0; c0 + j < d.Length; j++)
        {
            float t = j / (float)SR;
            d[c0 + j] += Mathf.Sin(2f * Mathf.PI * 1500f * t) * Mathf.Exp(-t * 200f) * 0.25f;
        }
        Normaliser(d, 0.5f);
        return d;
    }

    static float[] Clic()
    {
        var r = new System.Random(45);
        var d = Tampon(0.1f);
        float[] debuts = { 0f, 0.05f };
        for (int k = 0; k < debuts.Length; k++)
        {
            int i0 = (int)(debuts[k] * SR);
            for (int j = 0; j < (int)(0.04f * SR) && i0 + j < d.Length; j++)
            {
                float t = j / (float)SR;
                d[i0 + j] += Mathf.Sin(2f * Mathf.PI * (k == 0 ? 2200f : 1700f) * t) * Mathf.Exp(-t * 250f) * 0.6f + Bruit(r) * Mathf.Exp(-t * 600f) * 0.5f;
            }
        }
        Normaliser(d, 0.4f);
        return d;
    }

    // ------------------------------------------------------------------ Voitures
    // Moteur au ralenti, en boucle parfaite (toutes les fréquences font un nombre entier de cycles en 2 s)
    static float[] Moteur()
    {
        const float dur = 2f;
        var r = new System.Random(88);
        var d = Tampon(dur);
        int nh = 10;
        float[] ph = new float[nh];
        for (int h = 0; h < nh; h++) ph[h] = (float)(r.NextDouble() * Mathf.PI * 2f);
        int nb = 28;
        float[] fb = new float[nb];
        float[] pb = new float[nb];
        float[] ab = new float[nb];
        for (int k = 0; k < nb; k++)
        {
            fb[k] = Mathf.Round((35f + (float)r.NextDouble() * 300f) * 2f) / 2f;
            pb[k] = (float)(r.NextDouble() * Mathf.PI * 2f);
            ab[k] = 0.02f + (float)r.NextDouble() * 0.03f;
        }
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            float lump = 1f + 0.28f * Mathf.Sin(2f * Mathf.PI * 7f * t + 0.5f) + 0.12f * Mathf.Sin(2f * Mathf.PI * 3.5f * t);
            float s = 0f;
            for (int h = 1; h <= nh; h++) s += Mathf.Sin(2f * Mathf.PI * 28f * h * t + ph[h - 1]) / Mathf.Pow(h, 0.75f);
            float b = 0f;
            for (int k = 0; k < nb; k++) b += Mathf.Sin(2f * Mathf.PI * fb[k] * t + pb[k]) * ab[k];
            d[i] = s * 0.12f * lump + b;
        }
        Normaliser(d, 0.6f);
        return d;
    }

    // Une voiture qui passe dans la rue (son qui monte puis s'éloigne, effet Doppler)
    static float[] PassageVoiture()
    {
        var r = new System.Random(99);
        var d = Tampon(7f);
        float phase = 0f;
        float lp = 0f;
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            float k = t / 7f;
            float f = 34f * Mathf.Lerp(1.12f, 0.88f, Mathf.SmoothStep(0f, 1f, k));
            phase += 2f * Mathf.PI * f / SR;
            float s = 0f;
            for (int h = 1; h <= 6; h++) s += Mathf.Sin(phase * h) / Mathf.Pow(h, 0.8f);
            lp += 0.1f * (Bruit(r) - lp);
            float x = (t - 3.5f) / 1.5f;
            float env = Mathf.Exp(-x * x);
            d[i] = (s * 0.25f + lp * 1.2f) * env;
        }
        Normaliser(d, 0.6f);
        return d;
    }

    // ------------------------------------------------------------------ Téléphone
    static float[] TelSonnerie()
    {
        var d = Tampon(3f);
        float[][] salves = { new[] { 0f, 0.8f }, new[] { 1.0f, 1.8f } };
        for (int k = 0; k < salves.Length; k++)
        {
            float a = salves[k][0], b = salves[k][1];
            int i0 = (int)(a * SR), i1 = (int)(b * SR);
            for (int i = i0; i < i1 && i < d.Length; i++)
            {
                float t = (i - i0) / (float)SR;
                float marteau = Mathf.Sin(2f * Mathf.PI * 22f * t) > 0f ? 1f : 0.35f;
                float cloche = Mathf.Sin(2f * Mathf.PI * 1480f * t) * 0.5f
                             + Mathf.Sin(2f * Mathf.PI * 1960f * t) * 0.35f
                             + Mathf.Sin(2f * Mathf.PI * 2950f * t) * 0.15f;
                float env = Mathf.Clamp01(t / 0.01f) * Mathf.Clamp01((b - a - t) / 0.03f);
                d[i] = cloche * marteau * env;
            }
        }
        Normaliser(d, 0.55f);
        return d;
    }

    // Tonalité à 425 Hz : « on » secondes de son, le reste en silence (tonalité continue, attente, occupé)
    static float[] Tonalite(float total, float on, float periodeOn, float inutilise)
    {
        var d = Tampon(total);
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            float env = on >= total ? 1f : Mathf.Clamp01(t / 0.01f) * Mathf.Clamp01((on - t) / 0.01f);
            if (t > on) env = 0f;
            d[i] = Mathf.Sin(2f * Mathf.PI * 425f * t) * 0.35f * env;
        }
        return d;
    }

    // « Clac » du combiné qu'on décroche ou qu'on raccroche
    static float[] Clac(float dur, float f, float niveau, int graine)
    {
        var r = new System.Random(graine);
        var d = Tampon(dur);
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            d[i] = Bruit(r) * Mathf.Exp(-t * 260f) * 0.8f + Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Exp(-t * 70f) * 0.6f;
        }
        int i2 = (int)(0.07f * SR);
        int l2 = (int)(0.03f * SR);
        for (int j = 0; j < l2 && i2 + j < d.Length; j++)
            d[i2 + j] += Bruit(r) * Mathf.Exp(-j * 8f / l2) * 0.4f;
        Normaliser(d, niveau);
        return d;
    }

    static float[] Parasites()
    {
        var r = new System.Random(123);
        var d = Tampon(1.4f);
        float porte = 1f;
        for (int i = 0; i < d.Length; i++)
        {
            if (i % 220 == 0) porte = r.NextDouble() < 0.55 ? 1f : 0f;
            d[i] = Bruit(r) * porte;
        }
        PasseHaut(d, 600f);
        PasseBas(d, 4500f);
        Normaliser(d, 0.5f);
        return d;
    }

    // ------------------------------------------------------------------ Musique de la radio
    // Une berceuse de Noël en la mineur, jouée par une boîte à musique désaccordée, à travers un vieux poste de radio
    // (voix grave, pleurage, bande étroite, grésillements). 16 mesures à 3 temps, la boucle est parfaite.
    static float[] Musique()
    {
        // (note MIDI, durée en temps)
        int[,] m = {
            { 76, 1 }, { 74, 1 }, { 72, 1 },   { 71, 2 }, { 69, 1 },   { 72, 1 }, { 71, 1 }, { 69, 1 },   { 68, 3 },
            { 76, 1 }, { 77, 1 }, { 76, 1 },   { 74, 2 }, { 72, 1 },   { 71, 1 }, { 72, 1 }, { 71, 1 },   { 69, 3 },
            { 72, 1 }, { 74, 1 }, { 76, 1 },   { 77, 2 }, { 76, 1 },   { 74, 1 }, { 72, 1 }, { 74, 1 },   { 76, 3 },
            { 81, 1 }, { 79, 1 }, { 77, 1 },   { 76, 2 }, { 74, 1 },   { 72, 1 }, { 71, 1 }, { 68, 1 },   { 69, 3 }
        };
        int[] basses = { 45, 45, 45, 52,  45, 50, 52, 45,  41, 41, 45, 52,  41, 45, 52, 45 };

        float temps = 60f / 66f;
        int boucle = (int)(48f * temps * SR);
        var d = new float[boucle];
        float[] ratios = { 1f, 2f, 3.01f };
        float[] amps = { 1f, 0.45f, 0.2f };
        float[] chute = { 2.4f, 3.6f, 5.5f };
        int dureeNote = (int)(1.8f * SR);

        float pos = 0f;
        for (int n = 0; n < m.GetLength(0); n++)
        {
            int midi = m[n, 0];
            float len = m[n, 1];
            float freq = 440f * Mathf.Pow(2f, (midi - 69) / 12f);
            int i0 = (int)(pos * temps * SR);
            for (int voix = 0; voix < 2; voix++)
            {
                float f = freq * (voix == 0 ? 1f : 1.0065f);     // 2e voix légèrement désaccordée
                float g = voix == 0 ? 0.30f : 0.16f;
                for (int j = 0; j < dureeNote; j++)
                {
                    float t = j / (float)SR;
                    float tAbs = (i0 + j) / (float)SR;
                    float vib = 1f + 0.003f * Mathf.Sin(2f * Mathf.PI * 0.55f * tAbs);   // pleurage du poste
                    float s = 0f;
                    for (int p = 0; p < 3; p++)
                        s += Mathf.Sin(2f * Mathf.PI * f * ratios[p] * vib * t) * amps[p] * Mathf.Exp(-t * chute[p]);
                    d[(i0 + j) % boucle] += s * g * Mathf.Clamp01(t / 0.004f);
                }
            }
            pos += len;
        }

        // Basse douce, une note par mesure
        for (int b = 0; b < basses.Length; b++)
        {
            float f = 440f * Mathf.Pow(2f, (basses[b] - 69) / 12f);
            int i0 = (int)(b * 3f * temps * SR);
            int len = (int)(3.2f * temps * SR);
            for (int j = 0; j < len; j++)
            {
                float t = j / (float)SR;
                float env = Mathf.Clamp01(t / 0.15f) * Mathf.Exp(-t * 0.5f);
                float s = Mathf.Sin(2f * Mathf.PI * f * t) + 0.4f * Mathf.Sin(2f * Mathf.PI * f * 2f * t);
                d[(i0 + j) % boucle] += s * env * 0.14f;
            }
        }

        // Effet « petit poste de radio » : bande étroite, souffle et grésillements
        PasseHaut(d, 280f);
        PasseHaut(d, 280f);
        PasseBas(d, 3000f);
        PasseBas(d, 3000f);
        float crac = 0f;
        for (int i = 0; i < d.Length; i++)
        {
            if (rng.NextDouble() < 5.0 / SR) crac = ((float)rng.NextDouble() * 0.5f + 0.2f) * (rng.NextDouble() < 0.5 ? -1f : 1f);
            crac *= 0.985f;
            d[i] += Rnd() * 0.012f + crac * 0.08f;
        }
        Normaliser(d, 0.8f);
        return d;
    }
}
