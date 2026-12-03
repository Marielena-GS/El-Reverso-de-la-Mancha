using System;
using System.Collections.Generic;
using UnityEngine;
using ElReverso.Core;
using ElReverso.Gameplay;

namespace ElReverso.AI
{
    // Eventos de la máquina de estados del fantasmita (tabla de transiciones del GDD, 7.19).
    public enum GhostEvent
    {
        TargetAvailable,
        ReachedTarget,
        TargetInvalidated,
        SabotageFinished,
        RepelledByLumo,
        StunExpired,
        ReturnedHome
    }

    public enum GhostVisualState : byte
    {
        Patrullar = 0,
        Acechar = 1,
        Sabotear = 2,
        Aturdido = 3,
        Retirarse = 4
    }

    // Fantasmita saboteador. Vive solo en el Reverso: Numa no lo ve, solo ve sus efectos en su mundo
    // (el puente que se retira, el símbolo que desaparece). Lumo debe vigilarlo y ahuyentarlo.
    // Ciclo SENSAR (objetos vigilados y tarjetas oídas) -> PENSAR (FSM de 5 estados) -> ACTUAR (mover y sabotear).
    // No quita vidas ni reinicia el nivel: deshace una acción para obligar a coordinarse de nuevo (pilar 3).
    public class ShadowGhost : MonoBehaviour
    {
        [Header("Configuración por nivel")]
        [SerializeField] private GhostDifficultyConfig config;
        [SerializeField] private Transform[] patrolPoints;
        [SerializeField] private Transform homeAnchor;

        [Header("Objetos vigilados (en el editor; en la Alfa se asignan por código)")]
        [SerializeField] private MonoBehaviour[] watchedPuzzleObjects;

        [Header("Referencias visuales")]
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Animator animator;               // opcional
        [SerializeField] private GameObject alertVisualCue;       // señal visual redundante (no depende del sonido)
        [SerializeField] private AudioSource audioSource;         // opcional
        [SerializeField] private AudioClip stalkWhisperSfx;
        [SerializeField] private AudioClip sabotageSfx;
        [SerializeField] private AudioClip stunSfx;

        [Header("Accesibilidad")]
        [SerializeField] private bool reduceMotion;

        // Un sprite por estado (Patrullar, Acechar, Sabotear, Aturdido, Retirarse) y su alto en unidades.
        public Sprite[] spritesPorEstado = new Sprite[5];

        public event Action<ISabotageable> OnObjectSabotaged;
        public event Action<ShadowGhost> OnGhostStunned;

        public GhostVisualState Estado { get; private set; }
        public Vector3 ObjetivoPosicion { get { return _currentTarget != null ? _currentTarget.Position : transform.position; } }
        public bool Amenaza { get { return Estado == GhostVisualState.Acechar || Estado == GhostVisualState.Sabotear; } }
        public float RadioDefensa { get { return config != null ? config.repelRadius : 2.8f; } }

        private StateMachine<ShadowGhost, GhostEvent> _fsm;
        private readonly List<ISabotageable> _targets = new List<ISabotageable>();
        private ISabotageable _currentTarget;
        private float _cooldownTimer;
        private float _bobTime;
        private bool _forzado;
        private bool _iniciado;
        private Vector3 _visualBaseLocalPos;

        private PatrolState _patrolState;
        private StalkState _stalkState;
        private SabotageState _sabotageState;
        private StunnedState _stunnedState;
        private RetreatState _retreatState;

        // En la Alfa (un solo equipo) simula siempre. En la versión en red solo el anfitrión simularía.
        private bool IsSimulationAuthority { get { return true; } }

        private void Awake()
        {
            if (spriteRenderer != null) _visualBaseLocalPos = spriteRenderer.transform.localPosition;
            foreach (MonoBehaviour obj in watchedPuzzleObjects ?? new MonoBehaviour[0])
            {
                ISabotageable s = obj as ISabotageable;
                if (s != null) _targets.Add(s);
            }
            BuildStateMachine();
        }

        private void OnEnable() { EventManager.Subscribe<CardSent>(OnCardSent); }
        private void OnDisable() { EventManager.Unsubscribe<CardSent>(OnCardSent); }

        private void Start()
        {
            if (!_iniciado && config != null && patrolPoints != null && patrolPoints.Length > 0) Iniciar();
        }

        // Montaje por código (la Alfa construye el nivel sin arrastrar nada en el editor).
        public void Configurar(GhostDifficultyConfig cfg, Transform[] patrulla, Transform casa, IEnumerable<ISabotageable> objetivos,
                               SpriteRenderer visual, GameObject aviso, Sprite[] sprites)
        {
            config = cfg;
            patrolPoints = patrulla;
            homeAnchor = casa;
            spriteRenderer = visual;
            alertVisualCue = aviso;
            if (sprites != null) spritesPorEstado = sprites;
            if (spriteRenderer != null) _visualBaseLocalPos = spriteRenderer.transform.localPosition;
            _targets.Clear();
            foreach (ISabotageable s in objetivos) _targets.Add(s);
            _cooldownTimer = 0f;
            _currentTarget = null;
            _forzado = false;
            Iniciar();
        }

        private void Iniciar()
        {
            _iniciado = true;
            if (patrolPoints != null && patrolPoints.Length > 0) transform.position = patrolPoints[0].position;
            _fsm.SetInitialState(_patrolState);
        }

        private void Update()
        {
            UpdateFloatVisual(Time.deltaTime);
            if (!_iniciado || !IsSimulationAuthority) return;
            if (_cooldownTimer > 0f) _cooldownTimer -= Time.deltaTime;
            _fsm.Tick(Time.deltaTime);
        }

        private void BuildStateMachine()
        {
            _fsm = new StateMachine<ShadowGhost, GhostEvent>(name);

            _patrolState = new PatrolState(this);
            _stalkState = new StalkState(this);
            _sabotageState = new SabotageState(this);
            _stunnedState = new StunnedState(this);
            _retreatState = new RetreatState(this);

            // Tabla explícita de transiciones (coincide 1:1 con el GDD)
            _fsm.AddTransition(_patrolState, GhostEvent.TargetAvailable, _stalkState);

            _fsm.AddTransition(_stalkState, GhostEvent.ReachedTarget, _sabotageState);
            _fsm.AddTransition(_stalkState, GhostEvent.TargetInvalidated, _retreatState);
            _fsm.AddTransition(_stalkState, GhostEvent.RepelledByLumo, _stunnedState);

            _fsm.AddTransition(_sabotageState, GhostEvent.SabotageFinished, _retreatState);
            _fsm.AddTransition(_sabotageState, GhostEvent.TargetInvalidated, _retreatState);
            _fsm.AddTransition(_sabotageState, GhostEvent.RepelledByLumo, _stunnedState);

            _fsm.AddTransition(_stunnedState, GhostEvent.StunExpired, _retreatState);
            _fsm.AddTransition(_retreatState, GhostEvent.ReturnedHome, _patrolState);
        }

        // -------------------------------------------------------------------- API pública
        // Lumo pulsa E (o la acción) cerca del fantasmita. Devuelve true si lo ahuyentó.
        public bool TryRepelByInteraction(Vector3 lumoPosition)
        {
            if (!_iniciado || !IsSimulationAuthority || !Amenaza) return false;
            float dist = Vector2.Distance(transform.position, lumoPosition);
            if (dist > config.repelRadius) return false;
            return _fsm.Fire(GhostEvent.RepelledByLumo);
        }

        // Se conecta al evento CardSent: Lumo envía una tarjeta junto al fantasmita y lo espanta.
        private void OnCardSent(CardSent e)
        {
            if (e.jugador != 1) return;                       // solo las tarjetas de Lumo cuentan (el fantasmita vive en su mundo)
            HandleCardSent((CardSymbol)Mathf.Clamp(e.carta, 0, 6), e.posicion);
        }

        public void HandleCardSent(CardSymbol sentCard, Vector3 senderPosition)
        {
            if (!_iniciado || !IsSimulationAuthority || !Amenaza) return;
            float dist = Vector2.Distance(transform.position, senderPosition);
            if (dist > config.repelRadius * 1.4f) return;
            if (config.requireMatchingCard && _currentTarget != null && sentCard != _currentTarget.AssociatedSymbol) return;
            _fsm.Fire(GhostEvent.RepelledByLumo);
        }

        // Atajo de demostración (F7): hace que ataque de inmediato al objeto activo, sin esperar el retardo.
        public void ForzarAtaque() { _forzado = true; _cooldownTimer = 0f; }

        public void SetReduceMotion(bool enabled) { reduceMotion = enabled; }

        // -------------------------------------------------------------------- ayudas internas
        internal bool TryAcquireSabotageTarget()
        {
            if (_cooldownTimer > 0f && !_forzado) return false;

            ISabotageable closest = null;
            float bestDist = float.MaxValue;
            foreach (ISabotageable t in _targets)
            {
                if (!t.CanBeSabotaged) continue;
                float d = Vector2.Distance(transform.position, t.Position);
                if (d < bestDist) { bestDist = d; closest = t; }
            }
            if (closest != null) { _currentTarget = closest; return true; }
            return false;
        }

        internal void MoveTowards(Vector3 destination, float speed, float dt)
        {
            Vector3 dir = destination - transform.position;
            if (spriteRenderer != null && Mathf.Abs(dir.x) > 0.05f) spriteRenderer.flipX = dir.x < 0f;
            transform.position = Vector3.MoveTowards(transform.position, destination, speed * dt);
        }

        internal void SetVisualState(GhostVisualState state)
        {
            Estado = state;
            if (animator != null) animator.SetInteger("State", (int)state);
            if (alertVisualCue != null) alertVisualCue.SetActive(state == GhostVisualState.Acechar || state == GhostVisualState.Sabotear);

            int i = (int)state;
            if (spriteRenderer != null && spritesPorEstado != null && i < spritesPorEstado.Length && spritesPorEstado[i] != null)
            {
                spriteRenderer.sprite = spritesPorEstado[i];
                Color c = spriteRenderer.color;
                c.a = (state == GhostVisualState.Retirarse) ? 0.7f : 1f;      // se desvanece "en trazos de boceto"
                spriteRenderer.color = c;
            }

            if (audioSource != null)
            {
                switch (state)
                {
                    case GhostVisualState.Acechar: if (stalkWhisperSfx != null) audioSource.PlayOneShot(stalkWhisperSfx); break;
                    case GhostVisualState.Sabotear: if (sabotageSfx != null) audioSource.PlayOneShot(sabotageSfx); break;
                    case GhostVisualState.Aturdido: if (stunSfx != null) audioSource.PlayOneShot(stunSfx); break;
                }
            }
            Vector3 destino = _currentTarget != null ? _currentTarget.Position : transform.position;
            EventManager.Publish(new GhostStateChanged(i, transform.position, destino));
        }

        private void UpdateFloatVisual(float dt)
        {
            if (spriteRenderer == null) return;
            if (reduceMotion || Personaje.reducirMovimiento)
            {
                spriteRenderer.transform.localPosition = _visualBaseLocalPos;
                return;
            }
            _bobTime += dt * 2.5f;
            spriteRenderer.transform.localPosition = _visualBaseLocalPos + new Vector3(0f, Mathf.Sin(_bobTime) * 0.12f, 0f);
        }

        // -------------------------------------------------------------------- los 5 estados
        private class PatrolState : IState
        {
            private readonly ShadowGhost _g;
            private int _waypointIndex;
            private float _detectTimer;
            public PatrolState(ShadowGhost ghost) { _g = ghost; }

            public void Enter()
            {
                _detectTimer = 0f;
                _g._currentTarget = null;
                _g.SetVisualState(GhostVisualState.Patrullar);
            }

            public void Tick(float dt)
            {
                if (_g.patrolPoints != null && _g.patrolPoints.Length > 0)
                {
                    Transform wp = _g.patrolPoints[_waypointIndex];
                    _g.MoveTowards(wp.position, _g.config.patrolSpeed, dt);
                    if (Vector2.Distance(_g.transform.position, wp.position) < 0.15f)
                        _waypointIndex = (_waypointIndex + 1) % _g.patrolPoints.Length;
                }

                // SENSAR: hay un objeto activo? Espera reactionDelay antes de lanzarse sobre él.
                if (_g.TryAcquireSabotageTarget())
                {
                    _detectTimer += dt;
                    if (_detectTimer >= _g.config.reactionDelay || _g._forzado)
                    {
                        _g._forzado = false;
                        _g._fsm.Fire(GhostEvent.TargetAvailable);
                    }
                }
                else _detectTimer = 0f;
            }

            public void Exit() { }
        }

        private class StalkState : IState
        {
            private readonly ShadowGhost _g;
            public StalkState(ShadowGhost ghost) { _g = ghost; }

            public void Enter() { _g.SetVisualState(GhostVisualState.Acechar); }

            public void Tick(float dt)
            {
                if (_g._currentTarget == null || !_g._currentTarget.CanBeSabotaged)
                {
                    _g._fsm.Fire(GhostEvent.TargetInvalidated);
                    return;
                }
                _g.MoveTowards(_g._currentTarget.Position, _g.config.stalkSpeed, dt);
                if (Vector2.Distance(_g.transform.position, _g._currentTarget.Position) <= 0.35f)
                    _g._fsm.Fire(GhostEvent.ReachedTarget);
            }

            public void Exit() { }
        }

        private class SabotageState : IState
        {
            private readonly ShadowGhost _g;
            private float _timer;
            public SabotageState(ShadowGhost ghost) { _g = ghost; }

            public void Enter()
            {
                _timer = 0f;
                _g.SetVisualState(GhostVisualState.Sabotear);
            }

            public void Tick(float dt)
            {
                if (_g._currentTarget == null || !_g._currentTarget.CanBeSabotaged)
                {
                    _g._fsm.Fire(GhostEvent.TargetInvalidated);
                    return;
                }
                _timer += dt;
                if (_timer >= _g.config.sabotageDuration)
                {
                    ISabotageable t = _g._currentTarget;
                    t.ApplySabotage();
                    if (_g.OnObjectSabotaged != null) _g.OnObjectSabotaged(t);
                    _g._fsm.Fire(GhostEvent.SabotageFinished);
                }
            }

            public void Exit() { }
        }

        private class StunnedState : IState
        {
            private readonly ShadowGhost _g;
            private float _timer;
            public StunnedState(ShadowGhost ghost) { _g = ghost; }

            public void Enter()
            {
                _timer = 0f;
                _g.SetVisualState(GhostVisualState.Aturdido);
                if (_g._currentTarget != null) _g._currentTarget.RestoreFromSabotage();
                if (_g.OnGhostStunned != null) _g.OnGhostStunned(_g);
                EventManager.Publish(new GhostRepelled(_g.transform.position));
            }

            public void Tick(float dt)
            {
                _timer += dt;
                if (_timer >= _g.config.stunDuration) _g._fsm.Fire(GhostEvent.StunExpired);
            }

            public void Exit() { }
        }

        private class RetreatState : IState
        {
            private readonly ShadowGhost _g;
            public RetreatState(ShadowGhost ghost) { _g = ghost; }

            public void Enter()
            {
                _g._cooldownTimer = _g.config.cooldownAfterRetreat;
                _g.SetVisualState(GhostVisualState.Retirarse);
            }

            public void Tick(float dt)
            {
                Vector3 dest = _g.transform.position;
                if (_g.homeAnchor != null) dest = _g.homeAnchor.position;
                else if (_g.patrolPoints != null && _g.patrolPoints.Length > 0) dest = _g.patrolPoints[0].position;

                _g.MoveTowards(dest, _g.config.retreatSpeed, dt);
                if (Vector2.Distance(_g.transform.position, dest) <= 0.2f) _g._fsm.Fire(GhostEvent.ReturnedHome);
            }

            public void Exit() { }
        }
    }
}
