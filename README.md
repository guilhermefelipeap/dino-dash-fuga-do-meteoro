# Dino Dash: Fuga do Meteoro (2.5D)

Jogo **endless runner 2.5D cinematográfico** em **Unity 6 (`6000.7.0f1`, URP 3D)** com modelos 3D gerados no **Hunyuan 3D** + Blender 5.3, texturas PBR estilizadas, áudio procedural e controles mobile + desktop.

## Como Jogar Agora

1. **Build Jogável Windows (pronta para rodar):**
   - Execute [`DinoDashUnity/Builds/Windows/DinoDash.exe`](./DinoDashUnity/Builds/Windows/DinoDash.exe) diretamente.
2. **Abrir no Unity 6 (`6000.7.0f1`):**
   - Abra a pasta [`DinoDashUnity/`](./DinoDashUnity/) no Unity Editor e dê **Play** na cena [`Assets/Scenes/DinoDashMain.unity`](./DinoDashUnity/Assets/Scenes/DinoDashMain.unity).
3. **Exportar APK Android (Mobile):**
   - O perfil de build [`AndroidMobile.asset`](./DinoDashUnity/Assets/Settings/Build%20Profiles/AndroidMobile.asset) e o Bundle ID (`com.dinodash.extinctionrun`) já estão configurados no Unity 6.
4. **Protótipo Web Leve (HTML5 Canvas):**
   - Também é possível abrir [`index.html`](./index.html) direto no navegador.

## Controles

| Ação | Mobile (Touch) | Desktop (Teclado) |
|---|---|---|
| **Pular / Pulo Duplo** | Toque rápido, Swipe ↑ ou botão `▲ PULAR` | `Espaço`, `↑` ou `W` |
| **Deslizar / Queda Rápida (Slam Bounce)** | Swipe ↓ ou segurar `▼ DESLIZAR` | `↓` ou `S` |
| **Investida (Dash — Fúria 100%)** | Swipe → ou botão `⚡ INVESTIDA!` | `→`, `D` ou `Shift` |
| **Pausar / Configurações de Áudio** | Botão `\|\|` no topo direito | `P` ou `Esc` |

## Estrutura do Projeto

- [`CONCEPT.md`](./CONCEPT.md) — Game Design Document completo (2.5D, mecânicas, economia D1–D7, paleta HEX e arquitetura Unity).
- [`concept_art/`](./concept_art/) — 5 pranchas de concept art e folhas de texturas PBR + sprites isolados.
- [`assets/`](./assets/) — Modelos 3D `.glb` originais do Hunyuan 3D, modelos `.fbx` convertidos e texturas PBR extraídas.
- [`DinoDashUnity/`](./DinoDashUnity/) — Projeto completo em Unity 6 (URP 3D, Cinemachine 3.1.8, Input System, uGUI/TMP, 3 dinossauros jogáveis, 4 biomas dinâmicos, Boss Chase Apex Alpha, áudio procedural e build Windows 64-bit).
