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
    //  - Si no tiene nada que hacer, acompaña a la persona: avanza con ella y también regresa con ella.
    //  - Si se retrasa, corre; si aun así queda muy lejos, la magia del cuaderno lo trae.
    public class AyudanteNiveles : MonoBehaviour
    {
        public class Estacion
        {
            public float xCompanero;            // x local (de su mundo) donde trabaja
            public float personaDesde, personaHasta = float.PositiveInfinity;   // entre qué x locales de la persona hace falta
            public Action<Personaje, bool> mantener;  // (compañero, true = mantener / false = soltar)
            public Func<bool> listo;           // condición para empezar (null = siempre)
            public Func<bool> termina;         // se cumple: ya no hace falta; si deja de cumplirse, vuelve a empezar (null = según la persona)
            public bool activa;
        }
        // Hueco de su mundo, de 'x' a 'fin': no lo cruza cerrado, ni al avanzar ni al regresar. Si es 'sostenido', solo está
        // abierto mientras la persona lo sostiene: en cuanto se abre, lo cruza hasta la otra orilla.
        public class Compuerta
        {
            public float x, fin;
            public Func<bool> abierta;
            public bool sostenido;
            internal bool antes;                  // abierta el cuadro anterior
            internal float cruzoEn = -10f;        // cuándo terminó de cruzarlo
            internal int cruza;                   // 1 avanza, -1 regresa, 0 nada
        }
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
        bool regresa;                      // la persona va hacia atrás
        float tope = float.NegativeInfinity;   // hasta dónde llegó en ese sentido
        float tLejos = -1f;                // desde cuándo está lejos de donde debería
        readonly RaycastHit2D[] golpes = new RaycastHit2D[8];

        const float Detras = 1.2f, Delante = 6.5f;   // la acompaña un paso atrás; si va por delante, la espera hasta esta distancia

        void Update()
        {
            if (!activo || yo == null || persona == null || Time.deltaTime <= 0f) return;
            if (!yo.controlBot) { foreach (Estacion e in estaciones) Soltar(e); yo.prisa = 1f; return; }
            if (yo.Paralizado) { yo.ordenBot = Vector2.zero; return; }

            float miX = yo.transform.position.x - offsetYo;
            float suX = persona.transform.position.x - offsetPersona;
            tope = regresa ? Mathf.Min(tope, suX) : Mathf.Max(tope, suX);
            if (Mathf.Abs(suX - tope) > 0.8f) { regresa = !regresa; tope = suX; }      // cambió de sentido de verdad, no un pasito
            float minimo = float.NegativeInfinity, maximo = float.PositiveInfinity;      // hasta dónde puede ir: los pasos cerrados
            Compuerta cruce = null;
            foreach (Compuerta c in compuertas)
            {
                bool abierta = c.abierta();
                if (c.sostenido) Cruce(c, abierta, miX);
                if (c.cruza != 0) cruce = c;
                if (abierta) continue;
                if (miX < c.x + 0.2f) maximo = Mathf.Min(maximo, c.x - 0.9f);
                else if (c.sostenido && miX > c.fin - 0.2f) minimo = Mathf.Max(minimo, c.fin + 0.9f);
            }

            if (actual == null && tareas.Count > 0) { actual = tareas.Dequeue(); llegoEn = -1f; }
            if (actual != null && (actual.x > maximo || actual.x < minimo)) actual = null;   // al otro lado de un paso cerrado: ya se lo pedirán
            Estacion est = EstacionQueToca(suX);
            if (cruce != null && est != null) { Soltar(est); est = null; }      // primero cruza: la persona le sostiene el paso
            if (est != null && est.activa && Mathf.Abs(est.xCompanero - miX) > 0.6f) Soltar(est);   // un tropiezo lo movió de su sitio

            float objetivo = Mathf.Clamp(Destino(est, cruce, miX, suX, minimo, maximo), minimo, maximo);
            float dx = objetivo - miX;
            bool exacto = actual != null || est != null;                     // en su puesto se coloca bien; al acompañar, basta con estar cerca
            yo.prisa = Mathf.Abs(dx) > 3f ? Mathf.Clamp(persona.velMax * 1.25f / Mathf.Max(0.5f, yo.velMax), 1f, 1.6f) : 1f;
            if (Alcanzar(dx, objetivo)) return;
            if (ErizoDelante(Mathf.Sign(dx)) || GotaDelante(miX + offsetYo, Mathf.Sign(dx))) dx = 0f;      // espera al erizo apagado y a que caiga la gota
            // tolerancia: al llegar se queda quieto y no vuelve a caminar por pasitos de nada (no va y viene)
            bool llego = Mathf.Abs(dx) < (quieto ? (exacto ? 0.3f : 0.9f) : 0.25f);
            quieto = llego;
            float dir = llego ? 0f : Mathf.Sign(dx);
            if (dir != 0f && yo.fuerzaSalto > 0f && yo.EnSuelo && Time.time > saltoHasta + 0.25f && DebeSaltar(dir)) saltoHasta = Time.time + 0.35f;
            Destrabar(dir, miX);
            yo.ordenBot = new Vector2(dir, Time.time < saltoHasta ? 1f : 0f);

            if (actual != null)
            {
                if (Mathf.Abs(actual.x - miX) > 0.5f) return;
                if (llegoEn < 0f) llegoEn = Time.time;
                if (Time.time - llegoEn < actual.espera || (actual.puede != null && !actual.puede())) return;
                Action hacer = actual.alLlegar;
                actual = null; llegoEn = -1f;
                if (hacer != null) hacer();
            }
            else if (est != null)
            {
                if (!est.activa && Mathf.Abs(est.xCompanero - miX) < 0.3f && (est.listo == null || est.listo())) est.activa = true;
                if (est.activa) est.mantener(yo, true);                      // cada cuadro: si aún no pudo sujetarse, lo vuelve a intentar
            }
        }

        // Cada vez que la persona le abre el paso lo cruza una vez, hacia el lado en que no está: así también puede regresar a
        // pisar lo que le faltó. Soltar y volver a sostener enseguida no cuenta.
        static void Cruce(Compuerta c, bool abierta, float miX)
        {
            if (!abierta) c.cruza = 0;
            else if (!c.antes && Time.time - c.cruzoEn > 1.5f)
            {
                if (miX < c.x + 0.2f && miX > c.x - 6f) c.cruza = 1;
                else if (miX > c.fin - 0.2f && miX < c.fin + 6f) c.cruza = -1;
            }
            c.antes = abierta;
            if ((c.cruza > 0 && miX > c.fin + 0.9f) || (c.cruza < 0 && miX < c.x - 0.9f)) { c.cruza = 0; c.cruzoEn = Time.time; }
        }

        void Soltar(Estacion e)
        {
            if (!e.activa) return;
            e.activa = false;
            e.mantener(yo, false);
        }

        // Adónde ir ahora: su encargo, su puesto, el paso que le sostienen, su puerta, una estampa cercana o junto a la persona.
        float Destino(Estacion est, Compuerta cruce, float miX, float suX, float minimo, float maximo)
        {
            // la estampa de su mundo: si la tiene cerca, se desvía a buscarla y la estampa se le acerca con la magia
            float estampa = float.NaN;
            foreach (Sello s in sellos)
            {
                if (s == null || s.recogido || !s.gameObject.activeInHierarchy) continue;
                Vector3 d = s.transform.position - yo.transform.position;
                if (Mathf.Abs(d.x) >= 6f || Mathf.Abs(d.y) >= 4f) continue;
                s.atraidoPor = yo.transform;                                  // aunque esté ocupado, la estampa vuela hacia él
                float x = s.transform.position.x - offsetYo;
                if (x > minimo && x < maximo) estampa = x;
            }
            if (actual != null) return actual.x;
            if (cruce != null) return cruce.cruza > 0 ? cruce.fin + 1.2f : cruce.x - 1.2f;
            if (est != null && est.activa) return est.xCompanero;
            if (!float.IsNaN(estampa)) return estampa;
            if (est != null) return est.xCompanero;
            if (!float.IsNaN(xMeta) && suX >= xMeta - 3f) return xMeta;
            if (miX < suX - Detras) return suX - Detras;
            return miX > suX + Delante ? suX + 1f : miX;                      // la persona regresó: vuelve con ella
        }

        // El puesto que la persona necesita ahora. Uno terminado que se deshace (un fantasmita borró la marca) vuelve a tocar.
        Estacion EstacionQueToca(float suX)
        {
            Estacion toca = null;
            foreach (Estacion e in estaciones)
                if (toca == null && (e.termina == null || !e.termina()) && HaceFalta(e, suX)) toca = e; else Soltar(e);
            return toca;
        }

        // Hace falta si la persona está antes del final de su paso, o justo después pero regresando.
        bool HaceFalta(Estacion e, float suX)
        {
            if (suX < e.personaDesde - (e.activa ? 1f : 0f)) return false;
            return suX < e.personaHasta || (regresa && suX < e.personaHasta + 3f);
        }

        // Muy lejos de donde debería estar y sin llegar: aparece allí entre destellos.
        bool Alcanzar(float dx, float objetivo)
        {
            float d = Mathf.Abs(dx);
            if (d < 6f || yo.anclado) { tLejos = -1f; return false; }
            if (tLejos < 0f) tLejos = Time.time;
            if (Time.time - tLejos < (d > 12f ? 1.2f : 4f)) return false;
            tLejos = -1f;
            for (int i = 0; i < 7; i++)
                if (Aparecer(objetivo + offsetYo + (i % 2 == 0 ? -0.6f : 0.6f) * ((i + 1) / 2), 9f, 18f)) return true;
            return false;
        }

        // Lo pone de pie en el suelo que haya bajo ese punto (nunca sobre tinta). Falso si no hay dónde.
        bool Aparecer(float x, float yDesde, float largo)
        {
            int n = Physics2D.Raycast(new Vector2(x, yDesde), Vector2.down, ContactFilter2D.noFilter, golpes, largo);
            for (int i = 0; i < n; i++)
            {
                Collider2D c = golpes[i].collider;
                if (c.isTrigger || c.GetComponent<Personaje>() != null) continue;
                Vector2 p = golpes[i].point;
                if (TintaDelante(p + new Vector2(-0.5f, 0.2f)) || TintaDelante(p + new Vector2(0.5f, 0.2f))) return false;
                PrototipoNivel1.I.DestelloEn(yo.transform.position, yo.jugador == 1);
                yo.Teletransportar(p + Vector2.up * (yo.altoCapsula * 0.5f + 0.05f));
                PrototipoNivel1.I.DestelloEn(yo.transform.position, yo.jugador == 1);
                yo.ordenBot = Vector2.zero;
                return true;
            }
            return false;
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
                if (Aparecer(p.x + dir * d, pies + 2.2f, 4f)) { tAtasco = -1f; return; }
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
    }
}
