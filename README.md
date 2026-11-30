# 🦊 Escape de la Aldea — Pathfinding en Unity

Prototipo en **Unity 6** donde un zorro intenta escapar de una aldea mientras un **cazador controlado por IA** lo persigue. El cazador usa el **sistema de navegación de Unity (NavMesh + NavMeshAgent)**, que calcula las rutas con **A\***, y una **máquina de estados** que decide a dónde ir según lo que ve y oye.

🎥 **Video del prototipo:** _(pega aquí tu enlace de YouTube o Loom)_

---

## 🎮 Cómo se juega

La salida de la aldea está **cerrada durante 30 segundos**. Sobrevive escondiéndote del cazador y, cuando se abra (luz verde), corre hacia ella.

| Tecla | Acción |
|---|---|
| W A S D | Mover al zorro |
| Mouse | Girar la cámara |
| Shift | Correr (¡hace ruido y el cazador te oye!) |
| Espacio | Saltar |
| R | Reintentar |
| M | Volver al menú |

---

## 🧠 Cómo funciona el pathfinding

1. Se **hornea un NavMesh** sobre la aldea: el suelo caminable queda como una malla de polígonos y las casas, cercas, rocas y árboles quedan como huecos.
2. El cazador tiene un **NavMeshAgent**. Cada vez que el script llama a `agent.SetDestination(punto)`, Unity ejecuta **A\*** sobre los polígonos y obtiene una ruta que esquiva los obstáculos.
3. El script `HunterAI` solo decide **a qué punto ir**, con una máquina de estados:

| Estado | Qué hace | Destino para A\* |
|---|---|---|
| **Patrol** | Recorre 5 puntos de patrulla | Siguiente punto |
| **Investigate** | Oyó al zorro correr | Lugar del ruido |
| **Chase** | Lo ve y lo persigue (recalcula cada 0.2 s) | Posición del zorro |
| **Search** | Lo perdió de vista; busca 6 s | Puntos al azar cercanos (`NavMesh.SamplePosition`) |
| **Caught** | Lo atrapó | — |

**Percepción del cazador:** visión de 18 m en un cono de 120° con línea de visión (`Physics.Raycast`), detección cercana de 2.5 m y oído de 6 m cuando el zorro corre.

---

## 📁 Scripts

| Script | Función |
|---|---|
| `FoxController.cs` | Movimiento del zorro relativo a la cámara, correr, saltar y animación |
| `ThirdPersonCamera.cs` | Cámara orbital en tercera persona con colisión contra paredes |
| `HunterAI.cs` | IA del cazador: máquina de estados, visión, oído y pathfinding con NavMeshAgent |
| `PathVisualizer.cs` | Dibuja en el juego la ruta calculada por A\* |
| `GameManager.cs` | Victoria, derrota, tiempo y HUD |
| `EscapeZone.cs` | Salida con candado de tiempo, barrera y luz roja/verde |
| `MainMenu.cs` | Menú principal (Jugar / Salir) |

---

## 🛠️ Cómo usar los scripts en tu proyecto

1. Instala el paquete **AI Navigation** (Window ▸ Package Manager ▸ Unity Registry).
2. Copia la carpeta `Scripts` dentro de `Assets/`.
3. Agrega colliders a los obstáculos, crea un **NavMesh Surface** y pulsa **Bake**.
4. Zorro: `CharacterController` + `FoxController` (capa *Player*).
5. Cámara: `ThirdPersonCamera` con el zorro como objetivo.
6. Cazador: `NavMeshAgent` + `CapsuleCollider` + `HunterAI` + `PathVisualizer` (capa *Hunter*).
7. Un objeto vacío con `GameManager` y un cubo trigger con `EscapeZone`.

---

## 📦 Recursos de terceros (no incluidos en este repositorio)

Los modelos y escenarios son de la Unity Asset Store y no se redistribuyen aquí por su licencia:
- *Toon Fox* (zorro)
- *Ashigaru* (cazador)
- *RPGPP_LT* (aldea low-poly)
- Animaciones del cazador: Mixamo

---

**Autora:** Alisson Armas — Diseño de Videojuegos
