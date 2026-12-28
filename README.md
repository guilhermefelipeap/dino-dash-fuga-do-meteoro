# Dino Dash: Fuga do Meteoro

Conceito e protótipo jogável (mobile-first) de um jogo **endless runner** com dinossauros.

## Arquivos do Projeto

- [`CONCEPT.md`](./CONCEPT.md) — Documento de conceito completo (Game Design Document): visão, controles mobile, elenco de dinossauros, biomas, obstáculos, power-ups, progressão e direção de arte/áudio.
- [`index.html`](./index.html), [`style.css`](./style.css), [`game.js`](./game.js) — Protótipo jogável em HTML5 Canvas com suporte a gestos touch (toque/swipe) e teclado, 3 dinossauros jogáveis, 3 biomas dinâmicos, power-ups, combos e efeitos sonoros sintetizados via Web Audio API.

## Como Testar o Protótipo

Abra [`index.html`](./index.html) diretamente no navegador (celular ou desktop), ou sirva a pasta localmente:

```powershell
python -m http.server 8080
```

Depois acesse `http://localhost:8080` (no desktop, ative o modo responsivo mobile do DevTools para simular uma tela de smartphone).

## Controles

| Ação | Mobile (Touch) | Desktop (Teclado) |
|---|---|---|
| **Pular / Pulo Duplo** | Toque rápido ou deslize para cima | `Espaço`, `↑` ou `W` |
| **Abaixar / Queda Rápida** | Deslize para baixo ou segure o botão inferior | `↓` ou `S` |
| **Investida (Dash)** | Deslize para a direita ou toque no botão de Fúria | `→`, `D` ou `Shift` |
| **Pausar** | Botão `⏸` no topo | `P` ou `Esc` |
