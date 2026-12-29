using UnityEngine;

namespace ElReverso.Gameplay
{
    // El soplo mágico hecho visible: un orbe (de luz para Numa, de agua para Lumo) que sale disparado hacia delante,
    // gira un poco, crece y se desvanece. Se crea al soplar y se destruye solo.
    public class OrbeMagico : MonoBehaviour
    {
        const float Vida = 0.75f;
        float dir, nace, escala;
        SpriteRenderer sr;

        public static void Lanzar(Sprite sp, Vector3 desde, float dir, float alto, int orden)
        {
            if (sp == null) return;
            GameObject g = new GameObject("Orbe");
            OrbeMagico o = g.AddComponent<OrbeMagico>();
            o.sr = g.AddComponent<SpriteRenderer>();
            o.sr.sprite = sp;
            o.sr.sortingOrder = orden;
            o.sr.flipX = dir < 0f;                       // los dibujos miran a la derecha
            o.dir = dir;
            o.nace = Time.time;
            o.escala = alto / Mathf.Max(0.01f, sp.bounds.size.y);
            g.transform.position = desde;
            g.transform.localScale = Vector3.one * o.escala * 0.4f;
        }

        void Update()
        {
            float u = (Time.time - nace) / Vida;
            if (u >= 1f) { Destroy(gameObject); return; }
            transform.position += new Vector3(dir * 7f * (1f - u * 0.6f) * Time.deltaTime, Mathf.Sin(u * 9f) * 0.4f * Time.deltaTime, 0f);
            float crece = Mathf.Lerp(0.4f, 1.15f, Mathf.Sqrt(u));
            transform.localScale = Vector3.one * escala * crece;
            sr.color = new Color(1f, 1f, 1f, u < 0.65f ? 1f : 1f - (u - 0.65f) / 0.35f);
        }
    }
}
