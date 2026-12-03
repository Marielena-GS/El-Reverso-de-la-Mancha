using System;
using System.Collections.Generic;
using UnityEngine;

namespace ElReverso.Core
{
    // Contrato de un estado (GDD, Tabla 94): Enter al entrar, Tick en cada cuadro, Exit al salir.
    public interface IState
    {
        void Enter();
        void Tick(float dt);
        void Exit();
    }

    // Máquina de estados finitos con tabla explícita de transiciones (estado, evento) -> estado.
    // La usan el compañero (CompaneroBot) y los fantasmitas (ShadowGhost).
    public class StateMachine<TOwner, TEvent> where TEvent : Enum
    {
        public IState CurrentState { get; private set; }
        public event Action<string> OnTransitionLogged;

        private readonly Dictionary<(IState, TEvent), IState> _transitions = new Dictionary<(IState, TEvent), IState>();
        private readonly string _ownerName;

        public StateMachine(string ownerName)
        {
            _ownerName = ownerName;
        }

        public void SetInitialState(IState initialState)
        {
            string desde = CurrentState != null ? CurrentState.GetType().Name : "NONE";
            if (CurrentState != null) CurrentState.Exit();
            CurrentState = initialState;
            if (CurrentState != null) CurrentState.Enter();
            LogTransition(desde, initialState != null ? initialState.GetType().Name : "NONE", "INIT");
        }

        public void AddTransition(IState from, TEvent trigger, IState to)
        {
            _transitions[(from, trigger)] = to;
        }

        public bool Fire(TEvent trigger)
        {
            if (CurrentState == null) return false;

            if (_transitions.TryGetValue((CurrentState, trigger), out IState nextState))
            {
                string fromName = CurrentState.GetType().Name;
                CurrentState.Exit();
                CurrentState = nextState;
                CurrentState.Enter();

                LogTransition(fromName, nextState.GetType().Name, trigger.ToString());
                return true;
            }

            return false;
        }

        public void Tick(float dt)
        {
            if (CurrentState != null) CurrentState.Tick(dt);
        }

        private void LogTransition(string from, string to, string evt)
        {
            string entry = "[" + Time.time.ToString("F2") + "s] " + _ownerName + ": " + from + " --(" + evt + ")--> " + to;
            if (OnTransitionLogged != null) OnTransitionLogged(entry);
            Registro.Escribir(entry);
#if UNITY_EDITOR
            Debug.Log(entry);
#endif
        }
    }
}
