#!/usr/bin/env bash
# Crea el repositorio con main/develop/feature/* y la etiqueta v0.9-alpha. Usa TU identidad de git.
set -e
git init -b main
git add .gitignore .gitattributes LEEME.md Packages ProjectSettings
git commit -m "chore: estructura base del proyecto Unity 6"
git checkout -b develop
git add Assets/ElReverso/Resources
git commit -m "art: sprites de Numa, Lumo y fantasmitas"
git checkout -b feature/movimiento-camara
git add Assets/ElReverso/Scripts/Personaje.cs Assets/ElReverso/Scripts/Entrada.cs Assets/ElReverso/Scripts/Gameplay
git commit -m "feat: salto variable, coyote, buffer, plataforma movil, zonas de peligro"
git checkout develop && git merge --no-ff feature/movimiento-camara -m "merge: movimiento y entorno"
git checkout -b feature/eventos-guardado
git add Assets/ElReverso/Scripts/Core
git commit -m "feat: EventManager, StateMachine, SaveSystem, pooling, A*"
git checkout develop && git merge --no-ff feature/eventos-guardado -m "merge: nucleo"
git checkout -b feature/ia-fantasmitas
git add Assets/ElReverso/Scripts/AI Assets/ElReverso/Scripts/CompaneroBot.cs
git commit -m "feat: fantasmita saboteador y companero con FSM"
git checkout develop && git merge --no-ff feature/ia-fantasmitas -m "merge: IA"
git add -A
git diff --cached --quiet || git commit -m "feat: nivel 1 integrado con todos los sistemas"
git checkout main && git merge --no-ff develop -m "release: alfa"
git tag -a v0.9-alpha -m "Version alfa estable"
git branch -a; git tag
