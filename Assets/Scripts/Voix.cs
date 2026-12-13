using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Voix des personnages, en russe (sous-titres en français affichés par les scripts du jeu).
/// Voix.Dire("Maman", "texte français du sous-titre") joue la réplique et renvoie sa durée en secondes.
///  1) S'il existe un fichier Assets/Resources/Voix/&lt;id&gt;.wav (ou .ogg / .mp3), c'est lui qui est joué : voir VOIX_A_ENREGISTRER.md.
///  2) Sinon, une voix de remplacement (murmure qui suit les voyelles russes du texte) fait entendre le rythme de la phrase.
/// </summary>
public static class Voix
{
    public static bool murmureDeRemplacement = true;   // false = silence quand il n'y a pas de fichier audio
    public static float volume = 1f;
    public static float vitesse = 1f;                 // 1,1 = voix 10 % plus rapide (voix sans position seulement)

    const int SR = 22050;
    static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
    static AudioSource source;

    static AudioSource Source()
    {
        if (source == null)
        {
            var go = new GameObject("Voix");
            Object.DontDestroyOnLoad(go);
            source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
        }
        return source;
    }

    /// <summary>Joue la réplique. position = null : voix dans la tête (téléphone, voiture) ; sinon voix dans l'espace (Piotrov).
    /// telephone = true : voix filtrée comme dans un combiné. Renvoie la durée en secondes (0 si la réplique est inconnue).</summary>
    public static float Dire(string locuteur, string francais, Vector3? position = null, bool telephone = false)
    {
        var r = Dialogues.Trouver(francais);
        if (r == null) return 0f;
        AudioClip clip = Charger(r, telephone);
        if (clip == null) return 0f;
        if (position.HasValue)
        {
            AudioSource.PlayClipAtPoint(clip, position.Value, volume);
        }
        else
        {
            var s = Source();
            s.Stop();
            s.clip = clip;
            s.volume = volume;
            s.pitch = vitesse;
            s.Play();
        }
        return clip.length / Mathf.Max(0.1f, position.HasValue ? 1f : vitesse);
    }

    public static void Arreter()
    {
        if (source != null) source.Stop();
    }

    static AudioClip Charger(Dialogues.Replique r, bool telephone)
    {
        string cle = r.id + (telephone ? "_tel" : "");
        AudioClip c;
        if (cache.TryGetValue(cle, out c) && c != null) return c;

        AudioClip base0 = Resources.Load<AudioClip>("Voix/" + r.id);
        if (base0 == null && murmureDeRemplacement) base0 = Murmure(r);
        if (base0 == null) return null;
        c = telephone ? FiltreTelephone(base0, r.id) : base0;
        cache[cle] = c;
        return c;
    }

    // ------------------------------------------------------------------ Voix de remplacement : murmure qui suit les voyelles russes
    static float Hauteur(string locuteur)
    {
        switch (locuteur)
        {
            case "Maman": return 210f;
            case "Papa": return 115f;
            case "Vadim": return 165f;
            case "Piotrov": return 92f;
            case "Pompiers": return 105f;
            case "Milice": return 100f;
            case "Secours": return 200f;
            case "Stepan": return 112f;
            case "Opératrice": return 195f;
        }
        return 140f;
    }

    static bool Voyelle(char c, out float f1, out float f2)
    {
        f1 = 500f; f2 = 1500f;
        switch (char.ToLowerInvariant(c))
        {
            case 'а': f1 = 750f; f2 = 1250f; return true;
            case 'я': f1 = 700f; f2 = 1700f; return true;
            case 'о': f1 = 500f; f2 = 900f; return true;
            case 'у': f1 = 330f; f2 = 800f; return true;
            case 'ю': f1 = 330f; f2 = 1200f; return true;
            case 'и': f1 = 300f; f2 = 2200f; return true;
            case 'ы': f1 = 350f; f2 = 1500f; return true;
            case 'э': f1 = 500f; f2 = 1900f; return true;
            case 'е': f1 = 480f; f2 = 1900f; return true;
            case 'ё': f1 = 500f; f2 = 1400f; return true;
        }
        return false;
    }

    static AudioClip Murmure(Dialogues.Replique r)
    {
        string t = r.ru;
        var rnd = new System.Random(Graine(r.id));
        float f0 = Hauteur(r.locuteur);

        // 1) durée totale
        float total = 0.2f;
        for (int i = 0; i < t.Length; i++)
        {
            float a, b;
            if (Voyelle(t[i], out a, out b)) total += 0.17f;
            else if (t[i] == ',' || t[i] == '-') total += 0.16f;
            else if (t[i] == '.' || t[i] == '!' || t[i] == '?' || t[i] == '…') total += 0.3f;
            else if (t[i] != ' ') total += 0.045f;
        }
        var d = new float[(int)(total * SR) + SR / 5];

        // 2) syllabes
        int pos = (int)(0.05f * SR);
        float contour = 1f;
        bool question = t.EndsWith("?");
        for (int i = 0; i < t.Length; i++)
        {
            char ch = t[i];
            float a, b;
            float progress = i / (float)Mathf.Max(1, t.Length);
            contour = 1.08f - 0.16f * progress + (question && progress > 0.8f ? 0.2f : 0f);
            if (Voyelle(ch, out a, out b))
            {
                int len = (int)((0.13f + 0.07f * (float)rnd.NextDouble()) * SR);
                Syllabe(d, pos, len, f0 * contour * (0.96f + 0.08f * (float)rnd.NextDouble()), a, b);
                pos += (int)(len * 0.9f);
            }
            else if (ch == ',' || ch == '-') pos += (int)(0.16f * SR);
            else if (ch == '.' || ch == '!' || ch == '?' || ch == '…') pos += (int)(0.3f * SR);
            else if (ch != ' ')
            {
                // consonne : chuintante (ш, с, ж, щ, ч, х, ф, з) ou courte explosion
                bool frotte = "шсжщчхфз".IndexOf(char.ToLowerInvariant(ch)) >= 0;
                int len = (int)((frotte ? 0.05f : 0.02f) * SR);
                for (int k = 0; k < len && pos + k < d.Length; k++)
                {
                    float e = Mathf.Sin(Mathf.PI * k / len);
                    d[pos + k] += ((float)rnd.NextDouble() * 2f - 1f) * e * (frotte ? 0.12f : 0.18f);
                }
                pos += len;
            }
            if (pos >= d.Length - 100) break;
        }

        // 3) normalisation
        float m = 0f;
        for (int i = 0; i < d.Length; i++) { float v = Mathf.Abs(d[i]); if (v > m) m = v; }
        if (m > 1e-4f) for (int i = 0; i < d.Length; i++) d[i] *= 0.45f / m;

        var clip = AudioClip.Create("voix_" + r.id, d.Length, 1, SR, false);
        clip.SetData(d, 0);
        return clip;
    }

    static int Graine(string s)
    {
        int h = 17;
        for (int i = 0; i < s.Length; i++) h = h * 31 + s[i];
        return h;
    }

    // Une voyelle : source glottique (dent de scie) passée dans trois résonateurs (formants)
    static void Syllabe(float[] d, int debut, int len, float f0, float f1, float f2)
    {
        float y1a = 0f, y2a = 0f, y1b = 0f, y2b = 0f, y1c = 0f, y2c = 0f;
        float ra = Mathf.Exp(-Mathf.PI * 90f / SR), rb = Mathf.Exp(-Mathf.PI * 110f / SR), rc = Mathf.Exp(-Mathf.PI * 160f / SR);
        float a1a = -2f * ra * Mathf.Cos(2f * Mathf.PI * f1 / SR), a2a = ra * ra;
        float a1b = -2f * rb * Mathf.Cos(2f * Mathf.PI * f2 / SR), a2b = rb * rb;
        float a1c = -2f * rc * Mathf.Cos(2f * Mathf.PI * 2800f / SR), a2c = rc * rc;
        float phase = 0f;
        for (int i = 0; i < len && debut + i < d.Length; i++)
        {
            float t = i / (float)SR;
            float f = f0 * (1f + 0.02f * Mathf.Sin(2f * Mathf.PI * 5f * t));   // léger vibrato naturel
            phase += f / SR;
            phase -= Mathf.Floor(phase);
            float x = 2f * phase - 1f;
            float ya = (1f - ra) * x - a1a * y1a - a2a * y2a; y2a = y1a; y1a = ya;
            float yb = (1f - rb) * x - a1b * y1b - a2b * y2b; y2b = y1b; y1b = yb;
            float yc = (1f - rc) * x - a1c * y1c - a2c * y2c; y2c = y1c; y1c = yc;
            float env = Mathf.Sin(Mathf.PI * i / len);
            env = Mathf.Pow(env, 0.7f);
            d[debut + i] += (ya + 0.6f * yb + 0.25f * yc) * env * 6f;
        }
    }

    // ------------------------------------------------------------------ Voix de combiné : on ne garde que 300 à 3400 Hz, avec un léger souffle
    static AudioClip FiltreTelephone(AudioClip c, string id)
    {
        var d = new float[c.samples * c.channels];
        if (!c.GetData(d, 0)) return c;
        int ch = c.channels;
        var mono = new float[c.samples];
        for (int i = 0; i < mono.Length; i++) mono[i] = d[i * ch];
        int sr = c.frequency;
        float ah = 1f - Mathf.Exp(-2f * Mathf.PI * 300f / sr);
        float al = 1f - Mathf.Exp(-2f * Mathf.PI * 3400f / sr);
        float yh1 = 0f, yh2 = 0f, yl1 = 0f, yl2 = 0f;
        var rnd = new System.Random(Graine(id));
        for (int i = 0; i < mono.Length; i++)
        {
            float x = mono[i];
            yh1 += ah * (x - yh1); x -= yh1;
            yh2 += ah * (x - yh2); x -= yh2;
            yl1 += al * (x - yl1); x = yl1;
            yl2 += al * (x - yl2); x = yl2;
            mono[i] = Mathf.Clamp(x * 1.6f + ((float)rnd.NextDouble() * 2f - 1f) * 0.012f, -1f, 1f);
        }
        var out2 = AudioClip.Create("tel_" + id, mono.Length, 1, sr, false);
        out2.SetData(mono, 0);
        return out2;
    }
}
