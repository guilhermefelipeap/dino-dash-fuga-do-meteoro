# THEME_GUIDE.md — Bíblia de Tema & Direção Visual
**Projeto:** *Dino Dash: Fuga do Meteoro* (Unity 6 URP 3D — Runner 3 Pistas)  
**Audiência:** Art/UI Director · Motion/VFX Specialist · Polish QA Loop  
**Auditado contra:** [`CONCEPT.md`](./CONCEPT.md) e captura Play Mode (`final_03_jump.png`).

---

## 1. Identidade Central de Tema & Benchmarks

### Fantasia do Jogador
**"Fuga da Extinção Jurássica sobre Ponte de Cipós e Mar de Lava."**  
Você não está apenas correndo em uma pista abstrata: você é um predador jurássico sprintando por uma ponte tribal de madeira e cipós suspensa sobre um abismo de lava fervente, atravessando esqueletos colossais enquanto o meteoro da extinção rasga o céu à frente e a onda de choque vulcânica devora tudo atrás.

### Benchmarks de Referência (O que combinar)
| Referência | O que absorver | O que evitar |
|---|---|---|
| **Subway Surfers** | Leitura instantânea das **3 pistas**, contraste cromático máximo entre personagem/colecionáveis e pista, silhuetas de obstáculos legíveis em <200ms. | Estética urbana/plástica limpa demais ou UI pop genérica. |
| **Temple Run 2** | Tensão visceral de **ponte estreita sobre o abismo**, ritmo físico de tábuas/cordas, sensação de corrida desesperada sob ruína ancestral. | Paleta monocromática marrom-cinza onde tudo se mistura. |
| **DKC: Tropical Freeze / Alto's Odyssey** | **Profundidade atmosférica** (névoa separando planos), *rim lighting* quente vindo do horizonte/meteoro e espetáculo em profundidade sem poluir a área jogável. | Excesso de partículas opacas na frente da silhueta do personagem. |

### Ritmo Temático (*Pacing Cadence*)
`Construção (0–250m)` → `Escalada (250–380m)` → `Clímax de Bioma (~400m)` → `Respiro Cinematográfico (5s)`.  
A atmosfera acompanha o ritmo: quanto maior a `ShockwaveTension`, mais quente e fechada fica a vinheta, mais brasas cruzam o primeiro plano e mais forte pulsa o brilho do meteoro.

---

## 2. Hierarquia Visual em 4 Camadas (Regra de Contraste Absoluto)

Em tela mobile a 60 FPS, o olho precisa separar **4 profundidades sem esforço**. Se duas camadas disputam o mesmo valor (brilho) e frequência de detalhe, a legibilidade quebra.

| Camada | Elementos | Valor & Saturação | Paleta Alvo (Hex) | Regra de Ouro |
|---|---|---|---|---|
| **1 — Foco Principal (Pop Máximo)** | Dinossauro Jogável, Âmbares, Ovos Raros, Power-Ups | **Alta saturação**, contorno iluminado (*Rim Light* quente `#FFE380`), brilho especular controlado (nunca plástico branco). | Rexy `#2EC97A` · Velo `#2FB8E6` · Trike `#F28729` · Âmbar `#FFB800` / `#FFE380` · Escudo `#38BDF8` | Nada no cenário pode competir com a saturação do Dino ou do Âmbar. Sombra de contato firme sob as patas (`DinoStudioJuice`). |
| **2 — Superfície Jogável (Legibilidade)** | Ponte de Madeira & Cipós (3 pistas), Rampas, Obstáculos | **Valor médio-quente**, baixo ruído de textura; obstáculos com silhueta escura/quente + *highlights* de perigo claros. | Madeira `#6E472B` / `#4A2E1B` · Cipós `#3A5A32` · Trilhos de pista `#8C5E3C` · Perigo `#FF4733` / `#2A182B` | **3 pistas nítidas:** tábuas/vigas longitudinais sutis delimitando Esquerda, Centro e Direita. Obstáculos devem ter contraste de valor ≥ 35% contra a madeira. |
| **3 — Moldura Arquitetônica (Framing)** | Costelas Fósseis Gigantes, Rochas Laterais, Palmeiras | **Valor médio-frio/envelhecido**, dessaturado. **Menos densidade, mais escala.** | Osso Marfim Sombreado `#B8A892` → `#6E6052` · Folhagem `#244F3C` | Arcos fósseis devem *emoldurar* o corredor como portais monumentais espaçados (não um túnel repetitivo de ruído visual colado na ponte). |
| **4 — Fundo & Abismo (Atmosfera)** | Mar de Lava, Vulcões, Céu, Meteoro | **Escuro dominante + acentos emissivos controlados**, fundidos por **névoa atmosférica (Fog)** no horizonte. | Obsidiana `#1A1114` (75% da área) · Veios de Magma `#FF4D00` → `#FFB800` (25%) · Vulcões `#2B1B1E` (base) / `#4A2422` (pico) · Céu `#1A1024` → `#D95B26` | **Fim da lava "amarela barulhenta":** a crosta de obsidiana escura acalma o fundo e faz a ponte quente + dino vibrante saltarem imediatamente. |

---

## 3. Regras de UI & Iconografia (Zero Caixas Flat Genéricas)

**Diagnóstico atual (`final_03_jump.png`):** Os painéis de pontuação, banner de bioma e os 5 botões inferiores parecem retângulos cinza semi-transparentes de app utilitário.

### Diretrizes Obrigatórias (`DinoUIManager.cs` / `DinoPalette.cs`)
1. **Materiais Temáticos de Superfície:**
   - **Pedra Vulcânica Esculpida (HUD & Botões de Ação):** Fundo basalto `#1E171D` (90% alpha) com borda chanfrada/entalhada em pedra quente `#4A3832` + micro-brilho interno `#FF7A1A` (18% alpha) quando ativo.
   - **Âmbar Incandescente (Investida / Fúria / Moeda):** Gradiente âmbar profundo `#D97706` → `#FFB800` → núcleo `#FFF3B0`, moldura de pedra/ouro envelhecido `#5C3409`, pulso luminoso quando 100% carregado.
   - **Madeira & Corda (Banner de Bioma / Cards de Hangar):** Placa rústica `#3B2416` com friso lateral de osso/âmbar e sombra projetada firme.
2. **Tipografia & Hierarquia de Leitura:**
   - Números de pontuação/distância em **fonte tabular bold** com **outline escuro espesso (2–3px `#120B1C`) + drop shadow**, nunca texto claro "solto".
   - **Proibido texto flutuante sobre o Dinossauro:** Feedbacks (`COMBO x5!`, `ESQUIVA PERFEITA!`, `OVO RARO!`) devem surgir **acima da cabeça do dino ou na lateral superior**, com escala rápida (*pop-in*), contorno escuro forte e fade limpo — nunca cobrindo o corpo do personagem.
3. **Iconografia Jurássica:**
   - Substituir triângulos/setas genéricas por ícones com silhueta orgânica/tribal: garra/pegada para *Investida*, cristal de âmbar facetado, ovo trincado, escudo de casco/osso, silhueta de vulcão/selva no indicador de bioma.
4. **Thumb-Zone Limpa:**
   - Botões inferiores compactos, semi-integrados às bordas inferiores, deixando o centro da ponte 100% desobstruído.

---

## 4. Regras de Motion & VFX (Peso Primal + Calor Vulcânico)

1. **Pisadas Pesadas (*Primal Footfalls*):**
   - Cada passada do Rexy/Trike/Ankylo gera micro-puff de poeira de madeira/cinza sob as patas e *camera bob* sutil proporcional ao peso da espécie.
   - Aterrissagem de **Pulo / Fast-Fall:** *squash & stretch* curto (80–110ms), anel de poeira + lascas de madeira/osso e micro *screen shake* (mais forte no Fast-Fall).
2. **Faíscas de Magma & Cinzas em Profundidade:**
   - Brasas ascendentes (`#FF6B1A` → `#FFE380`) subindo continuamente do abismo de lava nas laterais da ponte (baixa opacidade, sem bloquear visão central).
   - Partículas de primeiro plano ocasionais (cinzas/folhas) cruzando rapidamente nas bordas da câmera para sensação de velocidade real.
3. **Poeira de Osso & Impacto de Destruição:**
   - Esmagar obstáculos no **Dash** ou **Fast-Fall** dispara estilhaços temáticos (lascas de madeira/pedra + poeira de osso `#D9CEBC`), **hitstop de 35ms** e pulso de *Chromatic Aberration* + *Bloom* (`DinoStudioJuice`).
4. **Rastros de Âmbar & Velocidade:**
   - Coletar Âmbares gera estalo dourado (*sparkle burst*) e micro-rastro que voa em direção à barra de Fúria/contador.
   - Durante **Dash / Frenesi**, o `SpeedTrail` assume gradiente flamejante (`#FFE380` → `#FF4733` → transparente) com leve inclinação (*tilt* de 2°–3°) da câmera.
5. **Calor do Meteoro & Onda de Choque:**
   - O meteoro no horizonte deve ter **cauda incandescente alongada + halo de Bloom** cortando o céu em diagonal, crescendo visualmente conforme o jogador avança nos biomas.
   - Quando a `ShockwaveTension` sobe, intensificar pulso avermelhado na base/bordas da tela (vinheta quente) + distorção/tremor sutil de calor.

---

## 5. Top 5 Prioridades Acionáveis — Polish QA Loop

Lista priorizada por impacto visual imediato a partir da auditoria de `final_03_jump.png`:

1. **[P0 — Fundo & Atmosfera] Reconstruir Céu, Horizonte, Vulcões e Mar de Lava (`DinoWorldManager.cs` / `DinoPalette.cs` / `DinoSceneBuilder.cs`)**
   - **Problema atual:** Céu azul-cinza default, corte seco no horizonte, vulcões cones lisos bege e lava amarela excessivamente brilhante/ruidosa.
   - **Ação:** Trocar para gradiente de céu dramático por bioma + **Exponential Fog** fundindo o mar de lava ao horizonte; escurecer a crosta da lava para **obsidiana 75% escura (`#1A1114`)** com veios emissivos laranja-fogo; escurecer e variar silhueta dos vulcões (basalto `#2B1B1E`, cratera com brilho de magma e pluma de fumaça) e transformar o meteoro em um astro flamejante grande com cauda diagonal clara no céu.

2. **[P0 — Camada 1 & Legibilidade] Limpar Textos Flutuantes sobre o Dino & Ajustar Material do Rexy (`DinoUIManager.cs` / `DinoPlayerController.cs`)**
   - **Problema atual:** Popups (`OVO RARO`, `COMBO x5!`, `ESQUIVA PERFEITA!`) cobrem o corpo do Rexy e o material do dino tem brilho especular branco plastificado.
   - **Ação:** Reposicionar o âncora de popups para zona segura acima/lateral (com outline escuro 3px e fila/stack máximo de 2 mensagens); reduzir `Smoothness` do material do Rexy e adicionar **Rim Light quente (`#FFE380`)** para recortar a silhueta contra a ponte.

3. **[P1 — Camada 3 / Framing] Reduzir Poluição dos Ossos Fósseis & Demarcar as 3 Pistas da Ponte (`DinoWorldManager.cs` / `DinoSceneBuilder.cs`)**
   - **Problema atual:** Costelas fósseis muito juntas e da mesma cor bege da ponte/lava criam ruído visual; pistas Esquerda/Centro/Direita pouco diferenciadas.
   - **Ação:** Espaçar os arcos fósseis em **portais monumentais** (maior escala, menor frequência, tom marfim mais frio/sombreado `#B8A892` → `#6E6052`); adicionar **3 trilhos/tábuas longitudinais sutis** na ponte de madeira para leitura periférica instantânea das 3 pistas.

4. **[P1 — UI Temática] Substituir Caixas Flat Cinzas por Pedra Vulcânica & Âmbar (`DinoUIManager.cs` / `DinoPalette.cs`)**
   - **Problema atual:** HUD superior e 5 botões inferiores são retângulos cinza genéricos.
   - **Ação:** Aplicar visual de **pedra vulcânica entalhada** com bordas chanfradas quentes nos painéis e botões, transformar o botão `INVESTIDA!` em **bloco de âmbar incandescente** com barra de progresso integrada e pulso ao encher, e estilizar o banner de bioma como placa tribal de madeira/pedra.

5. **[P2 — Motion & VFX] Adicionar Brasas do Abismo, Poeira de Patas e Feedback de Impacto (`DinoStudioJuice.cs` / `DinoPlayerController.cs`)**
   - **Problema atual:** Cena estática em atmosfera (poucas partículas ligando lava, ponte e corrida).
   - **Ação:** Ativar emissor contínuo de **brasas ascendentes** nas laterais da ponte, **puffs de poeira/lascas** no pulo/aterrissagem/fast-fall, **rastro flamejante** de Dash bem legível e reforço de *hitstop* + *Bloom/Chromatic* ao destruir obstáculos.
