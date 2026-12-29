using UnityEngine;

namespace ElReverso.Gameplay
{
    // Bruma de papel que respira sobre la unión de dos ilustraciones: unas manchas suaves que se mecen despacio
    // y tapan el fundido entre los dibujos, por detrás de los personajes (nunca los esconde).
    public class BrumaMagica : MonoBehaviour
    {
        SpriteRenderer[] manchas, motas;
        Vector3[] motas0;
        Vector3[] base0;
        float[] alfa0, fase;

        // mancha de niebla: llena en el centro y se deshace suave hacia el borde (no un brillo puntual)
        static Sprite mancha;
        static Sprite Mancha
        {
            get
            {
                if (mancha != null) return mancha;
                const int n = 64;
                Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                Color[] px = new Color[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                        float r = Mathf.Sqrt(dx * dx + dy * dy);
                        px[y * n + x] = new Color(1f, 1f, 1f, 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 1f, r)));
                    }
                tex.SetPixels(px);
                tex.Apply();
                mancha = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
                return mancha;
            }
        }

        public static BrumaMagica Crear(Vector2 centro, float alto, Color tono, int orden)
        {
            GameObject g = new GameObject("BrumaMagica");
            g.transform.position = centro;
            BrumaMagica b = g.AddComponent<BrumaMagica>();
            int n = Mathf.Max(4, Mathf.RoundToInt(alto / 1.6f));
            b.manchas = new SpriteRenderer[n]; b.base0 = new Vector3[n]; b.alfa0 = new float[n]; b.fase = new float[n];
            Vector2 t = Mancha.bounds.size;
            for (int i = 0; i < n; i++)
            {
                float u = (i + 0.5f) / n;
                GameObject m = new GameObject("Mancha" + i);
                m.transform.SetParent(g.transform, false);
                b.base0[i] = new Vector3(Mathf.Sin(i * 2.3f) * 0.6f, (u - 0.5f) * alto, 0f);
                m.transform.localPosition = b.base0[i];
                float ancho = 5.5f + Mathf.Abs(Mathf.Sin(i * 1.7f)) * 1.5f, altoM = 3.4f + Mathf.Abs(Mathf.Cos(i * 1.3f)) * 1.2f;
                m.transform.localScale = new Vector3(ancho / t.x, altoM / t.y, 1f);
                SpriteRenderer sr = m.AddComponent<SpriteRenderer>();
                sr.sprite = Mancha;
                b.alfa0[i] = Mathf.Lerp(0.3f, 0.42f, Mathf.Abs(Mathf.Sin(i * 3.1f)));
                sr.color = new Color(tono.r, tono.g, tono.b, b.alfa0[i]);
                sr.sortingOrder = orden;
                b.manchas[i] = sr;
                b.fase[i] = i * 1.37f;
            }
            // motas de luz que suben despacio dentro de la bruma
            const int nm = 7;
            b.motas = new SpriteRenderer[nm]; b.motas0 = new Vector3[nm];
            Color luz = tono.grayscale > 0.5f ? new Color(1f, 0.86f, 0.5f) : new Color(0.6f, 1f, 0.9f);
            Vector2 tb = Arte.Brillo.bounds.size;
            for (int i = 0; i < nm; i++)
            {
                GameObject m = new GameObject("Mota" + i);
                m.transform.SetParent(g.transform, false);
                b.motas0[i] = new Vector3(Mathf.Sin(i * 4.1f) * 2.2f, ((i + 0.5f) / nm - 0.5f) * alto * 0.7f, 0f);
                m.transform.localScale = new Vector3(0.35f / tb.x, 0.35f / tb.y, 1f);
                SpriteRenderer sr = m.AddComponent<SpriteRenderer>();
                sr.sprite = Arte.Brillo;
                sr.color = new Color(luz.r, luz.g, luz.b, 0f);
                sr.sortingOrder = orden + 1;
                b.motas[i] = sr;
            }
            return b;
        }

        void Update()
        {
            float t = Time.time;
            for (int i = 0; i < manchas.Length; i++)
            {
                float f = fase[i];
                manchas[i].transform.localPosition = base0[i] + new Vector3(Mathf.Sin(t * 0.35f + f) * 0.45f, Mathf.Sin(t * 0.27f + f * 1.7f) * 0.25f, 0f);
                Color c = manchas[i].color;
                c.a = alfa0[i] * (0.88f + 0.12f * Mathf.Sin(t * 0.6f + f));
                manchas[i].color = c;
            }
            for (int i = 0; i < motas.Length; i++)
            {
                float ciclo = Mathf.Repeat(t * 0.12f + i * 0.37f, 1f);              // sube, brilla y se apaga
                motas[i].transform.localPosition = motas0[i] + new Vector3(Mathf.Sin(t * 0.8f + i) * 0.3f, ciclo * 2.2f, 0f);
                Color c = motas[i].color;
                c.a = Mathf.Sin(ciclo * Mathf.PI) * 0.75f;
                motas[i].color = c;
            }
        }
    }
}
