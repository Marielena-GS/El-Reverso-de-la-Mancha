using System;
using System.Collections.Generic;
using UnityEngine;

namespace ElReverso.Gameplay
{
    // Compañero del modo individual para los niveles 2 y 3 (los de Nivel 1 siguen usando CompaneroBot / BotNuma).
    // No resuelve el nivel solo: hace SU mitad de cada acertijo cuando la persona hace la suya.
    //  - Estaciones: el compañero se coloca en su sitio y mantiene (ancla / alza) mientras la persona cruza.
    //  - Compuertas: huecos de su mundo que no cruza hasta que estén abiertos.
    //  - Tareas: encargos puntuales (ir a un pedestal y pulsarlo).
    //  - Si no tiene nada que hacer, camina cerca de la persona.
    public class AyudanteNiveles : MonoBehaviour
    {
        public class Estacion
        {
            public float xCompanero;            // x local (de su mundo) donde trabaja
            public float personaDesde, personaHasta;   // x local de la persona entre las que mantiene
            public Action<Personaje, bool> mantener;  // (compañero, true = mantener / false = soltar)
            public Func<bool> listo;           // condición para empezar (null = siempre)
            public Func<bool> termina;         // si se cumple, suelta; si deja de cumplirse, vuelve a empezar (null = solo por posición)
            public bool hecha;
            public bool activa;
        }
        // Hueco de su mundo: no lo cruza cerrado. Si tiene 'destino', en cuanto se abre lo cruza hasta allí aunque la
        // persona se quede quieta (la persona está sosteniendo el paso: ALZAR o anclada).
        public class Compuerta { public float x; public Func<bool> abierta; public float destino = float.NaN; }
        public class Tarea { public float x; public Action alLlegar; public float espera = 0.4f; public Func<bool> puede; }   // puede: si no, espera allí

        public Personaje yo, persona;
        public float offsetYo, offsetPersona;      // OFS del mundo de cada uno (0 o 100)
        public readonly List<Estacion> estaciones = new List<Estacion>();
        public readonly List<Compuerta> compuertas = new List<Compuerta>();
        public float xMeta = float.NaN;           // su puerta: cuando la persona llega a la suya, entra también
        public readonly List<Sello> sellos = new List<Sello>();   // las estampas de su mundo: las recoge al pasar cerca
        public readonly Queue<Tarea> tareas = new Queue<Tarea>();
        public bool activo = true;
        public bool Ocupado { get { return actual != null || tareas.Count > 0; } }

        Tarea actual;
        float llegoEn = -1f, saltoHasta = -1f;
        bool quieto;                       // ya llegó: espera con paciencia hasta que el destino se aleje de verdad
        float xAtasco, tAtasco = -1f;      // dónde y desde cuándo intenta avanzar sin moverse
        readonly RaycastHit2D[] golpes = new RaycastHit2D[4];

        public void Reiniciar()
        {
            foreach (Estacion e in estaciones) { if (e.activa && e.mantener != null) e.mantener(yo, false); e.hecha = false; e.activa = false; }
            tareas.Clear();
            actual = null;
            llegoEn = -1f;
            if (yo != null) yo.ordenBot = Vector2.zero;
        }

        void Update()
        {
            if (!activo || yo == null || persona == null || !yo.controlBot || Time.deltaTime <= 0f) return;
            if (yo.Paralizado) { yo.ordenBot = Vector2.zero; return; }

            float miX = yo.transform.position.x - offsetYo;
            float suX = persona.transform.position.x - offsetPersona;
            float limite = float.PositiveInfinity;
            foreach (Compuerta c in compuertas)
                if (c.x > miX - 0.2f && !c.abierta()) limite = Mathf.Min(limite, c.x - 0.9f);

            float objetivo = suX - 1.2f;                       // por defecto, camina junto a la persona
            Action alLlegar = null;
            float espera = 0f;

            if (actual == null && tareas.Count > 0) { actual = tareas.Dequeue(); llegoEn = -1f; }
            Estacion est = SiguienteEstacion();
            if (actual != null) { objetivo = actual.x; alLlegar = actual.alLlegar; espera = actual.espera; }
            else if (est != null)
            {
                objetivo = est.xCompanero;
                bool cumplida = est.termina != null && est.termina();
                if (est.activa && (suX > est.personaHasta || cumplida)) { est.mantener(yo, false); est.activa = false; est.hecha = true; }
            }

            if (actual == null && (est == null || !est.activa))
                foreach (Compuerta c in compuertas)
                    if (!float.IsNaN(c.destino) && miX < c.destino - 0.4f && c.x > miX - 3f && c.abierta())
                        objetivo = Mathf.Max(objetivo, c.destino);
            if (actual == null && !float.IsNaN(xMeta) && suX >= xMeta - 3f) objetivo = xMeta;
            // la estampa de su mundo: si la tiene cerca, se desvía a buscarla y la estampa se le acerca con la magia
            foreach (Sello s in sellos)
            {
                if (s == null || s.recogido || !s.gameObject.activeInHierarchy) continue;
                Vector3 d = s.transform.position - yo.transform.position;
                bool cerca = Mathf.Abs(d.x) < 6f && Mathf.Abs(d.y) < 4f;
                if (cerca) s.atraidoPor = yo.transform;                        // aunque esté ocupado, la estampa vuela hacia él
                if (cerca && actual == null && (est == null || !est.activa)) objetivo = s.transform.position.x - offsetYo;
            }
            objetivo = Mathf.Min(objetivo, limite);
            float dx = objetivo - miX;
            if (ErizoDelante(Mathf.Sign(dx)) || GotaDelante(miX + offsetYo, Mathf.Sign(dx))) dx = 0f;      // espera al erizo apagado y a que caiga la gota
            // tolerancia: al llegar se queda quieto y no vuelve a caminar por pasitos de nada (no va y viene)
            bool llego = Mathf.Abs(dx) < (quieto ? 0.9f : 0.25f);
            quieto = llego;
            float dir = llego ? 0f : Mathf.Sign(dx);
            if (dir != 0f && yo.fuerzaSalto > 0f && yo.EnSuelo && Time.time > saltoHasta + 0.25f && DebeSaltar(dir)) saltoHasta = Time.time + 0.35f;
            Destrabar(dir, miX);
            yo.ordenBot = new Vector2(dir, Time.time < saltoHasta ? 1f : 0f);

            if (llego)
            {
                if (actual != null)
                {
                    if (llegoEn < 0f) llegoEn = Time.time;
                    if (Time.time - llegoEn >= espera && (actual.puede == null || actual.puede())) { if (alLlegar != null) alLlegar(); actual = null; llegoEn = -1f; }
                }
                else if (est != null && !est.activa && suX >= est.personaDesde && (est.listo == null || est.listo())
                         && !(est.termina != null && est.termina()) && Mathf.Abs(est.xCompanero - miX) < 0.3f)
                {
                    est.activa = true;
                    est.mantener(yo, true);
                }
            }
        }

        // Si quiere avanzar y no se mueve: al segundo prueba a saltar (quien salta); a los 3 s la magia del cuaderno lo
        // pasa con un saltito de destellos al otro lado del obstáculo, así nunca se queda trabado.
        void Destrabar(float dir, float miX)
        {
            if (dir == 0f || yo.anclado) { tAtasco = -1f; return; }
            if (tAtasco < 0f || Mathf.Abs(miX - xAtasco) > 0.15f) { xAtasco = miX; tAtasco = Time.time; return; }
            float t = Time.time - tAtasco;
            if (t > 1f && yo.fuerzaSalto > 0f && yo.EnSuelo && Time.time > saltoHasta + 0.25f) saltoHasta = Time.time + 0.45f;
            if (t < 3f) return;
            Vector2 p = yo.transform.position;
            float pies = p.y - yo.altoCapsula * 0.5f;
            for (float d = 0.8f; d <= 2.4f; d += 0.4f)
            {
                RaycastHit2D[] golpes = new RaycastHit2D[4];
                int n = Physics2D.Raycast(new Vector2(p.x + dir * d, pies + 2.2f), Vector2.down, ContactFilter2D.noFilter, golpes, 4f);
                for (int i = 0; i < n; i++)
                {
                    if (golpes[i].collider.isTrigger || golpes[i].collider.attachedRigidbody == yo.GetComponent<Rigidbody2D>()) continue;
                    PrototipoNivel1.I.DestelloEn(yo.transform.position, yo.jugador == 1);
                    yo.transform.position = new Vector3(golpes[i].point.x, golpes[i].point.y + yo.altoCapsula * 0.5f + 0.05f, 0f);
                    PrototipoNivel1.I.DestelloEn(yo.transform.position, yo.jugador == 1);
                    tAtasco = -1f;
                    return;
                }
            }
            tAtasco = Time.time - 1.5f;          // no hay dónde: lo vuelve a intentar en un momento
        }

        // Quien salta (Lumo) salta si delante hay una pared o un escalón, o si el suelo se acaba y hay dónde caer al otro lado.
        bool DebeSaltar(float dir)
        {
            Vector2 p = yo.transform.position;
            float pies = p.y - yo.altoCapsula * 0.5f;
            for (float h = 0.25f; h < yo.altoCapsula; h += 0.4f)                                       // pared o escalón, a cualquier altura del cuerpo
                if (Choca(new Vector2(p.x, pies + h), new Vector2(dir, 0f), 0.75f)) return true;
            if (TintaDelante(new Vector2(p.x + dir * 0.55f, pies + 0.2f))) return true;                   // charco o zarzas: se saltan justo al borde
            Vector2 delante = new Vector2(p.x + dir * 0.7f, pies + 0.2f);
            if (Choca(delante, Vector2.down, 1.4f)) return false;                                      // sigue habiendo suelo
            for (float d = 1.2f; d <= 2.4f; d += 0.4f)                                                 // hueco: ¿hay suelo al otro lado?
                if (Choca(new Vector2(p.x + dir * d, pies + 1.2f), Vector2.down, 2.6f)) return true;
            return false;
        }

        readonly Collider2D[] cerca = new Collider2D[8];

        bool GotaDelante(float x, float dir)
        {
            if (dir == 0f) return false;
            foreach (GoteoTinta g in GoteoTinta.Activas)
            {
                float d = (g.transform.position.x - x) * dir;
                if (d > 0.2f && d < 1.6f && g.Cayendo) return true;
            }
            return false;
        }
        bool TintaDelante(Vector2 punto)
        {
            int n = Physics2D.OverlapCircle(punto, 0.2f, ContactFilter2D.noFilter, cerca);
            for (int i = 0; i < n; i++) if (cerca[i] != null && cerca[i].GetComponent<ZonaTinta>() != null) return true;
            return false;
        }

        bool Choca(Vector2 desde, Vector2 dir, float largo)
        {
            int n = Physics2D.Raycast(desde, dir, ContactFilter2D.noFilter, golpes, largo);
            for (int i = 0; i < n; i++)
            {
                Collider2D c = golpes[i].collider;
                if (c == null || c.isTrigger || c.attachedRigidbody == yo.GetComponent<Rigidbody2D>()) continue;
                return true;
            }
            return false;
        }

        // Un erizo encendido justo delante (los demás bichos se apartan solos del compañero).
        bool ErizoDelante(float dir)
        {
            Vector3 p = yo.transform.position;
            foreach (EnemigoPatrulla e in EnemigoPatrulla.Activos)
            {
                if (!e.EsErizo || !e.Peligroso) continue;
                float d = (e.transform.position.x - p.x) * dir;
                if (d > 0f && d < 1.3f && Mathf.Abs(e.transform.position.y - p.y) < 2f) return true;
            }
            return false;
        }

        // La primera estación pendiente. Una ya hecha que deja de cumplirse (un fantasmita borró la marca) se repite.
        Estacion SiguienteEstacion()
        {
            foreach (Estacion e in estaciones)
            {
                if (e.hecha && e.termina != null && !e.termina()) { e.hecha = false; e.activa = false; }
                if (!e.hecha) return e;
            }
            return null;
        }
    }
}
