# Conceito de Jogo — Dino Dash: Fuga do Meteoro (2.5D Cinematográfico)

## 1. Visão Geral (High Concept)

**Dino Dash: Fuga do Meteoro** é um *endless runner* **3D em 3 pistas estilo *Subway Surfers***, projetado **mobile-first** para partidas intensas de 1 a 3 minutos. Um meteoro colossal rasga o céu pré-histórico à frente enquanto o **Apex Alpha** e a onda de choque vulcânica perseguem logo atrás do jogador. Com a câmera posicionada atrás do dinossauro olhando para frente, o jogador alterna entre **3 pistas (esquerda, centro, direita)**, salta sobre troncos, sobe em rampas de pontes elevadas, desliza sob pterodáctilos e ativa Investidas (Dash) para sobreviver através de 4 biomas pré-históricos.

- **Gênero:** Endless Runner 3D em 3 Pistas (estilo *Subway Surfers*)
- **Visual e Câmera:** **Câmera 3D traseira olhando para frente (+Z)** — modelos 3D esculpidos (Hunyuan 3D + PBR estilizado), 3 pistas nítidas e cenários jurássicos em perspectiva profunda.
- **Plataforma-alvo:** Mobile (Android / iOS) — jogável com uma mão (gestos) ou dois polegares (botões opcionais).
- **Público-alvo:** Jogadores casuais e mid-core (8+ anos) que buscam reflexos ágeis, espetáculo visual e coleção/evolução de dinossauros.
- **Sessão média:** 60–180 segundos com reinício instantâneo (zero telas de loading entre tentativas).

---

## 2. Pilares de Design (O que torna o jogo memorável)

1. **Legibilidade 2D, Espetáculo 3D:** O jogador nunca tem dúvida sobre onde pular ou deslizar, mas sente o mundo desabando em profundidade (vulcões explodindo ao fundo, árvores caindo para a pista, cinzas cruzando a frente da câmera).
2. **Tensão Real de Perseguição (Onda de Choque):** Obstáculos menores (raízes, lama, galhos) causam *tropeço* em vez de morte instantânea, reduzindo a velocidade e aproximando a onda de choque à esquerda. Combos e Investidas recuperam distância; um segundo tropeço seguido ou um impacto frontal encerra a corrida.
3. **Rotas em Múltiplas Alturas (*High Road / Low Road*):** O cenário oferece platôs de rocha, troncos suspensos e esqueletos gigantes acima do solo. A rota alta recompensa com mais Âmbares e Ovos Raros, exigindo domínio de pulo duplo e queda rápida.
4. **Game Feel Responsivo no Toque:** *Coyote time* (90ms), *jump buffer* (110ms), *hitstop* de 35ms ao esmagar rochas e câmera reativa.

---

## 3. Core Loop (Ciclo Principal)

```text
[Escolher Dinossauro & Missões]
              │
              ▼
[Correr em 2.5D (Fuga da Onda de Choque)]
   ├── Escolher rotas (Solo seguro vs. Rota alta recompensadora)
   ├── Desviar (Pulo, Pulo Duplo, Deslize, Fast-Fall)
   ├── Coletar Âmbares & Ovos ──► Combos + Encher Barra de Fúria
   └── Ativar Investida (Dash) ──► Esmagar obstáculos & afastar a Onda de Choque
              │
              ▼
[Transitar por Biomas com Set-Pieces] (Selva → Cânion → Caldeira → Cratera)
              │
              ▼
[Fim de Corrida] ──► Recorde + Âmbar + Ovos ──► Evoluir / Desbloquear Dinos & Skins
```

---

## 4. Câmera, Direção de Arte 2.5D e UI Mobile

### Câmera Reativa
- **Ângulo 2.5D sutil (10°–15°):** Permite enxergar o volume 3D do dinossauro, a profundidade das plataformas e o horizonte à frente sem distorcer a leitura de distância.
- **Zoom dinâmico:** Afasta suavemente conforme a velocidade sobe ou o jogador entra em rotas altas, garantindo tempo de reação confortável em telas mobile.
- **Feedback cinematográfico:** Inclinação sutil (*tilt* de 2°–3°) durante o Dash, leve *screen shake* em impactos e partículas passando em **primeiro plano** (folhas, faíscas, poeira) para reforçar a imersão.

### Direção de Arte (Semi-Estilizado de Alto Contraste)
- **Por que não 3D fotorrealista?** Em telas de 6" em alta velocidade, texturas realistas misturam obstáculos com o fundo e pesam na GPU.
- **Regra dos 3 Planos de Leitura:**
  1. **Fundo 3D (Baixa saturação):** Montanhas, vulcões e vegetação suavizados por névoa atmosférica (*aerial perspective*).
  2. **Pista e Obstáculos (Alto contraste):** Silhuetas limpas, bordas bem definidas e destaques luminosos nos perigos (rachaduras incandescentes, bico amarelo do pterodáctilo, alertas de meteoro).
  3. **Personagem e Colecionáveis (Ponto focal):** Cores vibrantes + **Rim Lighting** quente (luz de contorno vinda do sol/meteoro) garantindo separação instantânea em qualquer bioma.
- **Silhuetas Distintas dos Dinossauros:** Cada espécie deve ser reconhecível até em silhueta pura — mandíbula forte do **Rexy**, postura baixa e crista de penas do **Velo**, gola e chifres do **Trike**, casco com clava caudal do **Ankylo** e envergadura de asas do **Ptera**.
- **Referências de sensação:** *Donkey Kong Country: Tropical Freeze* (dinamismo 2.5D), *Alto's Odyssey* (atmosfera e leitura limpa) e *Rayman Jungle Run* (ritmo e fluidez mobile).

### Paleta de Cores por Bioma

| Bioma | Céu (Topo → Horizonte) | Cenário / Solo | Destaque / Luz |
|---|---|---|---|
| **Selva Jurássica** | `#163042` → `#F2AE5C` | `#1F4E4A` / `#3E8A48` | `#FFE082` (raios de sol) |
| **Cânion Vermelho** | `#3E1834` → `#FF7A38` | `#9A3D2E` / `#C25C30` | `#FFB74D` (poeira dourada) |
| **Caldeira Vulcânica** | `#1A0A16` → `#B22222` | `#2C1A22` / `#6C2222` | `#FF5400` / `#FFD166` (lava) |
| **Ruína da Cratera** | `#12081F` → `#D9381E` | `#3B263D` / `#2A182B` | `#FFF3B0` (brilho do meteoro) |

*(Âmbar `#FFB800` e Escudo `#38BDF8` mantêm contraste constante em todos os 4 biomas.)*

### Galeria de Concept Art & Folhas de Textura (`concept_art/`)
As pranchas visuais de referência para modelagem 3D e pintura de texturas PBR (Blender / Substance / Unity URP) estão salvas na pasta [`concept_art/`](./concept_art/):

- **Key Visual 2.5D em Cena:** [`concept_art/01_key_visual_25d.jpg`](./concept_art/01_key_visual_25d.jpg) — Referência de câmera 2.5D (12°), regra dos 3 planos, rota alta/baixa, onda de choque e *rim lighting*.
- **Lineup dos 5 Dinossauros Jogáveis:** [`concept_art/02_playable_dinosaurs_lineup.jpg`](./concept_art/02_playable_dinosaurs_lineup.jpg) — Silhuetas e proporções de Rexy, Velo, Trike, Ankylo e Ptera.
- **Folha de Texturas PBR dos Dinossauros:** [`concept_art/03_dinosaur_pbr_textures.jpg`](./concept_art/03_dinosaur_pbr_textures.jpg) — 6 swatches ortográficos *tileable* (escamas esmeralda, escamas/penas ciano, couro/chifre laranja, placas ósseas do Ankylo, skin Magma e Fóssil).
- **Inimigos e Chefes de Perseguição:** [`concept_art/04_enemies_and_bosses.jpg`](./concept_art/04_enemies_and_bosses.jpg) — Apex Alpha (Giganotossauro), Quetzalcoatlus, Pterodáctilo comum e Meteoro/Gêiser Vulcânico.
- **Texturas de Cenário e Props do Mapa:** [`concept_art/05_map_textures_and_props.jpg`](./concept_art/05_map_textures_and_props.jpg) — Materiais de Selva, Cânion, Basalto/Lava e Costelas Fósseis + props modulares (Âmbar, Ovo Raro, Tronco, Rocha Frágil e Ponte de Cipó).

### UI & UX Mobile (*Thumb-Zone* e Zero Poluição)
- **HUD em Corrida (Minimalista):**
  - *Topo esquerdo:* Pontuação (fonte tabular), Distância (`m`), Âmbares e badge de Combo (`x2`–`x8`).
  - *Topo centro:* Indicador discreto de Bioma / aviso de Clímax e chips de power-ups ativos.
  - *Topo direito:* Pausa e Áudio (fora da área de gesto acidental).
  - *Base (Zona do Polegar):* Barra de Fúria integrada e configurável entre **Modo Gestos Limpos** (tela 100% aberta) ou **Modo Botões de Polegar** (`Deslizar`, `Investida`, `Pular`).
- **Home / Hangar Vivo em 2.5D:** O dinossauro selecionado já aparece animado em 3D no cenário de fundo, com carrossel inferior para trocar/evoluir dinos, botão principal **CORRER** em destaque e acessos limpos para *Missões*, *Incubadora* e *Desafio Diário*.
- **Tela de Fim de Corrida Ágil:** Mostra recorde, barras de progresso das missões diárias preenchidas ao vivo, opção única de anúncio recompensado (*2x Âmbar* ou *Reviver*) e botão **CORRER DE NOVO** com reinício instantâneo.

---

## 5. Controles Mobile-First (Estilo Subway Surfers — 3 Pistas)

| Gesto / Teclado | Ação | Detalhe de Game Feel |
|---|---|---|
| **Swipe ← / →** (`A`/`D` ou `←`/`→`) | Trocar de Pista (Esquerda / Centro / Direita) | Transição rápida com inclinação lateral (*banking*) e buffer de troca no ar. |
| **Swipe ↑** (`Espaço`, `W`, `↑`) | Pular / Pulo Duplo | *Coyote time* (90ms) e *jump buffer* (110ms) para saltar troncos e alcançar pontes elevadas. |
| **Swipe ↓** (`S`, `↓`) | Rolar / Deslizar / Queda Rápida | No chão, passa sob pterodáctilos em rasante. No ar, executa **Fast-Fall**, esmagando rochas frágeis ou disparando a onda sísmica do Ankylo. |
| **Toque Duplo / Botão Fúria** (`Shift`) | Investida (Dash) | Ao encher a barra de Fúria, dispara invencível destruindo obstáculos à frente e afastando o perseguidor atrás de você. |

---

## 6. Ritmo de Partida, Combos e Encontros Dinâmicos

### Curva de Ritmo em Ondas (*Pacing Waves*)
Em vez de acelerar linearmente até ficar caótico, a corrida alterna ciclos claros de **Construção → Escalada → Clímax → Respiro**:
- **Construção (0–250m):** Âmbares guiam o jogador organicamente pelos pulos, deslizes e primeiras rotas altas.
- **Escalada (250–380m):** Mistura de obstáculos terrestres, aéreos e bifurcações entre rota baixa e rota alta.
- **Clímax de Bioma (~400m, ~800m, ~1200m):** Um encontro especial de 20–25 segundos que testa o domínio do jogador.
- **Respiro Cinematográfico (5s):** Logo após sobreviver ao clímax, uma rampa de transição leva ao próximo bioma com um arco generoso de Âmbares para baixar a adrenalina antes da próxima onda.

### Encontros de Perseguição (*Boss Chases* em 2.5D)
Sem interromper o ritmo do runner, cada bioma culmina em uma ameaça ativa que usa a profundidade 2.5D:
- **Selva Jurássica — *Apex Alpha (Giganotossauro)*:** Corre no fundo e invade a esquerda da pista com pisadas sísmicas. Telegrafa investidas curtas; subir na rota alta ou usar o Dash derruba troncos sobre ele e o faz recuar.
- **Cânion Vermelho — *Quetzalcoatlus (Ataque Aéreo)*:** Sobrevoa o topo da tela projetando sombras de mergulho no solo. Exige desvios rápidos e permite usar rochas instáveis para levantar nuvens de poeira que o afugentam.
- **Caldeira Vulcânica — *Erupção do Colosso*:** O vulcão ao fundo dispara bombas de magma telegrafadas enquanto o chão racha em sequência, forçando saltos encadeados pelas pontes de basalto.
- **Recompensa do Clímax:** Bônus `SOBREVIVEU! +500`, **Ovo Raro garantido** e +50% na barra de Fúria.

### Eventos Climáticos e Cataclismos (12–18s)
Micro-eventos aleatórios mantêm corridas repetidas sempre frescas sem alterar os controles:
- **Rajada de Tempestade:** Folhas/areia cruzam a tela indicando vento forte que alonga levemente os saltos (ótimo para alcançar rotas altas).
- **Chuva de Cinzas:** Escurece o fundo e realça o brilho dos Âmbares e o contorno quente (*rim light*) dos obstáculos.
- **Tremor Sísmico:** Plataformas elevadas tremem e desabam 0,6s após o toque, criando sequências cinematográficas de pulo contínuo.

### Sistema de Fluxo e Combos (*Chain Flow*)
Além de coletar Âmbares em sequência, ações precisas elevam o multiplicador (`x1` → `x2` → `x3` → `x5` → `x8`):
- **Esquiva Perfeita (*Close Call*):** Pular ou deslizar raspando em um obstáculo gera faísca visual, som agudo satisfatório e `+15% Fúria`.
- **Quique Sísmico (*Slam Bounce*):** Esmagar um tronco frágil ou rocha rachada com **Fast-Fall** gera um micro-impulso vertical para emendar direto na rota alta.
- **Risco Justo:** Um tropeço zera o multiplicador e aproxima a Onda de Choque; um Dash ou sequência de Esquivas Perfeitas afasta o perigo novamente.

### Regras Anti-Frustração
- **Zero padrões impossíveis:** O gerador por *chunks* garante janela mínima de aterrissagem e sempre mantém ao menos uma rota válida sem depender de Dash ou power-up.
- **Telegraphing claro (0,4s–0,6s):** Todo perigo rápido (meteoro, rasante aéreo, pisada de chefe) tem aviso visual e sonoro antes do impacto.

---

## 7. Elenco de Dinossauros

### Iniciais / Principais
1. **Rexy (T-Rex)** — *Equilibrado*
   - **Passiva (*Rugido Sísmico*):** Dash mais longo e o dobro de pontos ao destruir obstáculos.
2. **Velo (Velociraptor)** — *Ágil*
   - **Passiva (*Instinto Caçador*):** Pulo mais alto, maior velocidade base e recarga de Fúria 30% mais rápida.
3. **Trike (Tricerátops)** — *Tanque*
   - **Passiva (*Couraça Jurássica*):** Começa com Escudo ativo (absorve 1 impacto frontal) e regenera o Escudo ao entrar em um novo bioma.

### Desbloqueáveis (Progressão)
4. **Ankylo (Anquilossauro)** — *Demolidor*
   - **Passiva (*Impacto de Clava*):** A Queda Rápida (Fast-Fall) cria uma onda de choque que quebra obstáculos próximos à aterrissagem.
5. **Ptera (Pteranodonte jovem)** — *Aéreo*
   - **Passiva (*Planagem Curta*):** Segurar o toque após o pulo duplo permite planar brevemente, ideal para manter a rota alta.

Cada dinossauro pode evoluir 3 atributos com Âmbar (**Fúria**, **Agilidade**, **Bônus de Coleta**) e desbloquear skins cosméticas (*Selva Ancestral*, *Magma*, *Fóssil*).

---

## 8. Biomas Dinâmicos e Set-Pieces 2.5D

A corrida transita de forma contínua (sem cortes) a cada **400 metros**, com eventos visuais em profundidade:

1. **Selva Jurássica (0m – 399m)**
   - **Atmosfera:** Raios de sol entre copas 3D, cachoeiras ao fundo, névoa esmeralda.
   - **Rotas & Perigos:** Pontes de cipó elevadas, troncos caídos, rochas médias e pterodáctilos.
   - **Set-Piece:** Uma árvore gigante cai *do fundo para a pista*, formando uma rampa natural.
2. **Cânion Vermelho (400m – 799m)**
   - **Atmosfera:** Pôr do sol alaranjado, arcos de pedra cruzando o primeiro plano, tempestade de poeira.
   - **Rotas & Perigos:** Costelas de fósseis gigantes como plataformas altas, pilares altos e pterodáctilos em dupla altitude.
   - **Set-Piece:** Desmoronamento no fundo levanta nuvens de poeira e rochas rolantes.
3. **Caldeira Vulcânica (800m – 1199m)**
   - **Atmosfera:** Céu carmesim, vulcões em erupção ao fundo, brasas flutuando na frente da câmera.
   - **Rotas & Perigos:** Pontes de basalto sobre rios de lava, gêiseres ritmados e fragmentos de meteoro com alerta visual (`!`).
4. **Ruína da Cratera (1200m+ — Modo Extinção)**
   - **Atmosfera:** O meteoro domina o horizonte; detritos iluminados em suspensão e velocidade máxima.
   - **Ciclo:** Após 1600m, os biomas retornam em versão "Colapso" (mais rápidos e com combinações avançadas de rotas).

---

## 9. Obstáculos, Colecionáveis e Power-Ups

### Obstáculos
- **Raízes / Lama (Tropeço):** Não mata diretamente, mas reduz velocidade e aproxima a Onda de Choque.
- **Tronco Frágil / Rocha Rachada:** Pode ser pulado ou esmagado com **Fast-Fall** ou **Dash** para ganhar Fúria extra.
- **Rocha Jurássica / Pilar Vulcânico (Impacto):** Exige pulo duplo, rota alta ou destruição via Dash.
- **Pterodáctilo (Aéreo):** Voa em altura média (deslizar) ou baixa (pular).
- **Fragmento de Meteoro (Diagonal):** Anunciado por alerta visual e sombra no chão antes do impacto.

### Colecionáveis e Power-Ups
- **Âmbar Dourado:** Moeda principal; coletar em sequência aumenta o multiplicador de combo e carrega a Fúria.
- **Ovo Pré-Histórico (Raro):** Encontrado principalmente nas rotas altas; vale pontos extras e alimenta a **Incubadora**.
- **Ímã de Âmbar (7s):** Atrai todos os âmbares próximos, inclusive entre rotas.
- **Escudo Pré-Histórico:** Absorve 1 colisão letal com explosão de partículas.
- **Frenesi do Meteoro (5s):** Aura flamejante, velocidade turbo e destruição automática de qualquer obstáculo.

---

## 10. Áudio Adaptativo

- **Trilha em Camadas:** Percussão tribal + sintetizadores modernos que adicionam camadas de intensidade conforme a troca de bioma e a proximidade da Onda de Choque.
- **SFX Táteis:** Rugidos distintos por espécie, som crescente de escala musical ao coletar âmbares em combo, impacto grave no Fast-Fall/Dash e alertas claros para meteoros.

---

## 11. Economia, Progressão e Retenção

### Moedas e Ganhos por Partida
Para manter a economia clara e sem inflação confusa, o jogo usa apenas **duas moedas principais** + o sistema de **Ovos**:
- **Âmbar Dourado (Moeda Principal):** Ganho em todas as corridas e missões.
  - Corrida curta (~1 min / 300m): **30–50 Âmbares**
  - Corrida média (~2 min / 700m + 1 Clímax): **90–140 Âmbares + 1 Ovo**
  - Corrida longa (~3 min / 1200m+): **180–260 Âmbares + 2 Ovos**
  - 3 Missões Diárias concluídas: **+350 a +450 Âmbares/dia**
- **Ovos Pré-Históricos (Comum, Raro, Épico):** Coletados nas rotas altas e ao sobreviver a *Boss Chases*. Chocam na **Incubadora** (1 slot gratuito + 1 slot extra desbloqueável por marco de carreira) em **Fragmentos de DNA**, skins cosméticas ou bônus de Âmbar.
- **Fósseis Ancestrais (Moeda Rara — Opcional):** Obtidos em marcos de distância, ranking do Desafio Diário ou loja; usados apenas para skins lendárias ou acelerar incubação (nunca obrigatórios).

### Curva de Desbloqueio dos 5 Dinossauros
Projetada para dar uma grande conquista logo na primeira sessão e objetivos claros ao longo da primeira semana:

| Dinossauro | Requisito de Desbloqueio | Momento Esperado |
|---|---|---|
| **Rexy** (T-Rex) | Gratuito (inicial) | Dia 1 — Corrida 1 |
| **Velo** (Velociraptor) | **250 Âmbares** | Dia 1 (~20 min de jogo) |
| **Trike** (Tricerátops) | **750 Âmbares** *(ou 500 + vencer Clímax da Selva)* | Dia 2 |
| **Ankylo** (Anquilossauro) | **1.800 Âmbares** *ou* **15 DNA** na Incubadora | Dia 4–5 |
| **Ptera** (Pteranodonte) | **3.200 Âmbares** *ou* **25 DNA** *(ou chegar à Caldeira)* | Dia 7+ |

### Evolução de Atributos (Níveis 1 a 5 por Dinossauro)
Cada dinossauro evolui 3 atributos com ganhos controlados (+5% a +8% por nível) para recompensar dedicação sem quebrar o equilíbrio:
- **Fúria:** Carga mais rápida e maior duração da Investida.
- **Agilidade:** Salto ligeiramente mais alto e recuperação mais rápida após tropeço.
- **Coleta:** Duração estendida de power-ups e bônus percentual de Âmbar.
- **Curva de custo por nível:** `Nv 2: 80` → `Nv 3: 180` → `Nv 4: 350` → `Nv 5: 650` Âmbares.

### Jornada de Retenção (Primeiros 7 Dias)
- **Dia 1:** Tutorial orgânico na 1ª corrida → 1º upgrade do Rexy → desbloqueio rápido do **Velo** → 1º Ovo colocado na Incubadora.
- **Dia 2:** Choca o 1º Ovo + bônus de login (150 Âmbares) → desbloqueia o **Trike** e alcança o Cânion Vermelho.
- **Dia 3:** Libera o **Desafio Diário (Seed Fixa)** — mesmo percurso para todos os jogadores por 24h com ranking global.
- **Dias 4–5:** Missões acumuladas + Ovos Raros desbloqueiam o **Ankylo** e a primeira skin cosmética (*Selva Ancestral*).
- **Dias 6–7:** Recompensa de 7º dia (**Ovo Épico garantido**) + chegada à Caldeira/Cratera aproximam ou liberam o **Ptera**.

### Monetização Ética (Sem Pay-to-Win)
- **Anúncios Recompensados (100% opcionais):** 1 ressurreição por corrida (volta com escudo curto), dobrar Âmbares ao final de uma boa tentativa ou reduzir tempo da Incubadora.
- **Compras Opcionais:** Skins temáticas (*Magma*, *Fóssil Neon*, *Selva Ancestral*), rastros visuais de Dash e pacote *Remover Anúncios*. Todo personagem e melhoria de gameplay é 100% conquistável jogando.

---

## 12. Arquitetura Técnica em Unity e Plano de MVP

### Stack Alvo (Unity 6 + URP Mobile)
- **Engine e Pipeline:** **Unity 6 (Template 3D URP)** configurado para mobile — aproveita iluminação, sombras e profundidade 3D reais com jogabilidade travada no plano XY (`Z = 0`).
- **Metas de Performance:** **60 FPS** estáveis em Android intermediário (IL2CPP / ARM64), zero quedas de *Garbage Collector* durante a corrida e build inicial **< 150 MB**.
- **Pacotes Principais (UPM):**
  - **Universal RP (URP):** Perfil mobile leve + *Shader Graph* para *Rim Lighting*, névoa atmosférica por bioma e materiais de lava/âmbar + pós-processamento sutil (Bloom/Tonemapping).
  - **Cinemachine:** Câmera 2.5D (ângulo 10°–15°), zoom dinâmico por velocidade/altura, *tilt* no Dash e *Cinemachine Impulse* para tremores de impacto.
  - **Input System:** Gestos touch (toque/swipe), botões opcionais na zona do polegar e teclado para testes rápidos no Editor.
  - **uGUI + TextMeshPro (ou UI Toolkit):** HUD minimalista com suporte automático a *Safe Area* (notch/bordas arredondadas).
  - **Serviços (Fases finais):** **Unity Gaming Services (UGS)** para Save na Nuvem e Ranking do Desafio Diário; **LevelPlay** e **Unity IAP** para anúncios recompensados opcionais e cosméticos.

### Arquitetura Modular (Data-Driven)
- **Chunk Generator + Object Pooling:** Pistas montadas em tempo real a partir de módulos pré-desenhados (*Prefabs* + `ChunkDataSO`) categorizados por bioma, dificuldade e rota (alta/baixa). Tudo reciclado via *object pooling* para eliminar travamentos no mobile.
- **DinoController:** Movimento responsivo com *coyote time* (90ms), *jump buffer* (110ms), pulo duplo, deslize, Fast-Fall com *Slam Bounce* e Dash.
- **Pacing Director:** Gerencia a curva de ondas (Construção → Escalada → Clímax → Respiro), dispara eventos climáticos, controla a Onda de Choque e ativa os *Boss Chases*.
- **Balanceamento via ScriptableObjects:** `DinoProfileSO`, `BiomeConfigSO`, `UpgradeCurveSO` e `MissionSO` permitem ajustar velocidade, custos e paletas direto no Inspector.

### Plano de MVP em 4 Fases

| Fase | Escopo Principal | Critério de Validação |
|---|---|---|
| **Fase 1 — Vertical Slice** | 1 dino (**Rexy**), 1 bioma (**Selva Jurássica**), câmera 2.5D Cinemachine, controles touch, rotas alta/baixa, Onda de Choque e reinício instantâneo. | Corrida fluida a 60 FPS no celular e sensação de controle impecável. |
| **Fase 2 — Ritmo e Clímax** | **Velo** e **Trike**, *Chain Flow* (Esquiva Perfeita + Quique Sísmico), 1º *Boss Chase* (**Apex Alpha**), eventos climáticos e **Cânion Vermelho**. | Partidas de 2 min com pico de adrenalina claro e alta vontade de jogar de novo. |
| **Fase 3 — Metajogo Completo** | **Caldeira Vulcânica**, **Ruína da Cratera**, **Ankylo** e **Ptera**, Upgrades Nv 1–5, Incubadora de Ovos e Missões Diárias. | Ciclo de progressão D1–D7 completo e balanceado. |
| **Fase 4 — Polimento & Launch** | Áudio adaptativo, Desafio Diário (Seed Fixa + Leaderboard UGS), otimização de draw calls/memória, monetização ética (LevelPlay/IAP) e beta fechado. | Build < 150 MB pronto para Google Play / TestFlight. |
