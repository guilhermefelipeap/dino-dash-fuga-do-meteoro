# Dino Dash — auditoria da HUB e plano de validação

## Escopo e referências

- Base: Unity **6000.7.0f1**, URP 17.7.0, Cinemachine 3.1.8, Input System e uGUI, conforme ProjectVersion.txt e Packages/manifest.json.
- HUB construída em runtime em DinoUIManager.cs; não é preciso reconstruir a cena para aplicar o código.
- Referências fornecidas pelo autor: imagem UI 2000 × 1125 (três telas de celular); vídeos verticais 03 (10 s) e 04 (50 s), inspecionados em quadros distribuídos ao longo dos dois vídeos.
- O vídeo apresenta corrida pelas três faixas de uma ponte sobre lava, selva/rochas/ossos, câmera atrás do dino, moedas brilhantes, barra de Fúria, botões de ação e efeitos específicos dos cinco dinos. A imagem pede placas de pedra, madeira, ouro e ferrugem, três grandes cards de dinossauros visíveis, progresso em laranja e coleção 2 × 3 com raridades.
- Mantidos sem alterações: mundo, câmera, spawners, colisões, modelos, animações, materiais, cena, configurações de render, dificuldade, custos de dino/upgrade, recompensas de conquista/oferta e controles. As mudanças no GameManager são de persistência, não de movimento.

## Auditoria e mudanças

| Área | Antes | Nesta branch |
|---|---|---|
| Layout da HUB | Dimensões fixas + CanvasScaler global; risco de corte em telas mais estreitas/baixas | Três frames em proporção 9:16, escalados pelo safe area, sem alterar o HUD da corrida |
| Loja | Cinco cards pequenos, nomes/preços competindo pelo mesmo espaço; DNA não aparecia no CTA | Retratos maiores em cards de madeira, três visíveis por vez, scroll vertical até os cinco; preços reais incluindo alternativa em DNA; compra só seleciona depois de sucesso; nível máximo e saldo controlam CTAs |
| Ofertas | Texto inicial de horário fictício e botão não renovado enquanto aberto após meia-noite | Contador local para próxima virada de dia, atualização a cada segundo e renovação automática; mantém +75 âmbar e 1 ovo |
| Conquistas | Barras indicavam progresso mínimo mesmo com zero; bônus DNA/ovo pouco claros | Medalhas, ícone de âmbar, barras proporcionais inclusive zero, contador real 4 (não os 30 fictícios da imagem), estados e extras; resgate total apenas se houver recompensa |
| Coleção | PNGs recortados com números impressos, contador sobreposto e filtros deixavam lacunas; recompensas levavam às conquistas | Cards compostos por frames e ícones existentes, nomes, raridades, barras e contadores vivos; filtros compactados; página de resgates própria, saldo de âmbar/DNA |
| Navegação | Enter/espaço podiam iniciar corrida durante a HUB | Escape volta/fecha modal e atalhos não iniciam corrida com modal aberto; modais são fechados ao entrar no gameplay |
| Persistência | Reviver contabilizava novamente distância, saldo, missão e estatísticas acumuladas; bônus 2x alterava o contador bruto; skin salva podia ser sobrescrita na inicialização | Contabilização incremental por segmento, uma corrida por partida, bônus separado da coleta, proteção de estado e restauração da skin |

### Decisões de design não especificadas na referência

O projeto não possui seis inventários independentes para a coleção. A migração DD_CollectionVersion conserva, uma única vez, o progresso anterior (inclusive proxies históricos) sem redefinir o save. Após isso, os contadores são monotônicos e limitados à meta:
- Moeda Dino: número de pickups de âmbar na corrida (não há moeda separada no gameplay).
- Gema Âmbar: quantidade de âmbar obtida durante a corrida, sem bônus 2x.
- Ovo Fóssil: ovos recebidos por gameplay, oferta, conquista etc.; chocar não reduz o contador.
- Fragmento de Meteoro: obstáculos destruídos (o evento existente não distingue o tipo de obstáculo).
- Poder Folha: pickups de PowerFrenzy (não há power-up de folha separado).
- Ímã Mágico: pickups de PowerMagnet, sem contar escudo/Fúria.
- Recompensa da coleção proposta: Âmbar, uma vez por item completo, 25 comum / 50 raro / 75 lendário. Nenhuma moeda nova nem pagamento. Valores sujeitos ao balanceamento pelo autor. As metas originais continuam 200/80/40/150/100/20.
- Preço em DNA tem prioridade quando há saldo, conforme TryUnlockDino original; alternativa em âmbar aparece na loja.
- O indicador de sobrevivência representa tempo acumulado na mesma corrida, inclusive após reviver, como na lógica existente. O bônus 2x pode ser resgatado uma vez, sobre o total coletado até aquele momento, sem duplicar estatísticas.

## Assets e fidelidade futura do gameplay (não alterados neste PR)

- Assets/Resources/UI já contém placas, botões, medalhas, molduras e cinco retratos. Inspecionados visualmente exemplos de original: wood card (444 × 313), frame lendário (384 × 384), retrato Rex (256 × 256), cabeçalho Loja (246 × 82), placa Rex (284 × 128), moeda (239 × 248) e card com contador impresso (230 × 202). A reutilização evita recriar a identidade do autor; os cards antigos continuam no repositório para preservação.
- Assets/Art/Models tem os cinco dinos (Rexy, Velo, Trike, Ankylo e Ptera), ponte, obstáculos, ambiente e bosses. A SceneBuilder configura explicitamente Animator para Rexy; em Assets/Art/Animations há apenas Rexy_Animator.controller. Priorizar rig/clipes de corrida, pulo, aterrissagem, derrapagem e habilidades dos demais como nos vídeos.
- Modelos maiores em disco: Boss_ApexAlpha.fbx ~20,7 MB, Prop_Egg.fbx ~20,1 MB, Boss_Quetzalcoatlus.fbx ~18,8 MB, Prop_Bridge.fbx ~7,4 MB. Texturas do ovo ~14,1/13,6/8,0 MB e bosses ~12 MB. Tamanho de arquivo não é memória GPU: medir no Profiler, avaliar LOD, malhas simplificadas, atlas, dimensão de importação e ASTC/ETC2 no Android antes de modificar.
- Prioridade de arte para próxima etapa: (1) testar câmera e profundidade da ponte com comparativos dos vídeos; (2) animar todos os dinos com antecipação/impacto/cauda e efeitos de habilidade por espécie; (3) ganhar profundidade visual com camadas de selva, vulcão e ossos, iluminação quente da lava sem sacrificar contraste dos obstáculos; (4) calibrar brilho e trilhas de coleta, impacto de Fúria e legibilidade do HUD. Medir frame rate/frametime em aparelho real, draw calls, memória e overdraw. Não alterar gameplay até ter captura real comparável.

## Validação sem Unity

Executado: `python3 tools/check_dino_hub.py` com os scripts editados e o manifesto real dos PNGs obtido pelo GitHub; 14 verificações estáticas PASS. Verificadas 35 referências de sprites, presença das guardas/persistência, layout teórico das três telas e 6 cenários de safe area (incluindo notch, 20:9 e landscape). Também revisados diffs e referências dos scripts relacionados. Essas verificações não executam C#, não renderizam UI e não provam compilação.

### Checklist para Unity Editor / Android

- [ ] Abrir na versão Unity do projeto (6000.7.0f1), aguardar importação, Console sem erros. Abrir a cena original e entrar em Play, sem executar SceneBuilder se não for necessário.
- [ ] Com o Device Simulator em 1080×1920, 720×1280, 1080×2400 e aparelho com notch/gestos, conferir texto, bordas, recortes, espaçamento e clique/scroll/teste de fontes TMP; comparar screenshot a screenshot com a imagem.
- [ ] Loja: abrir as 3 abas, rolar até Ankylo/Ptera; testar saldo insuficiente sem trocar dino, comprar por âmbar/DNA, equipar, sair/reabrir, elevar a níveis 2 e 5, trocar skin e reiniciar jogo. Testar oferta grátis duas vezes e na mudança de dia (relógio local).
- [ ] Conquistas: testar 0%, progresso intermediário e completo; resgatar cada uma, extras de combo (5 DNA) e sobrevivência (1 ovo), resgatar tudo e repetir sem crédito extra.
- [ ] Coleção: testar filtros Tudo/Moedas/Itens/Raro, todas as seis metas, ovos não diminuírem após incubação, voltar da página de recompensas e persistência após reiniciar. Conferir resgate 25/50/75 e bloqueio de duplicidade.
- [ ] Testar save existente em uma cópia de perfil, conferir que os seis valores anteriores persistem, não apagar PlayerPrefs do usuário.
- [ ] Corrida normal/diária com cada dino; pular, deslizar, fúria, rédea de câmera, colisão, som e pausa. Modal + Enter/Escape e fechar modal por botão. Reviver com 10 âmbar e coletar mais 3: saldo de corridas +13, progresso de missão/lifetime +13, número de corridas +1. Com bônus 2x antes de reviver, saldo +23, contagem bruta +13, sem segundo bônus. Repetir revive/bônus em outra partida.
- [ ] Medir CPU/GPU, memória e GC no Android; registrar screenshots e comparar visualmente as três telas com referência. Nenhuma validação visual em Unity foi executada neste ambiente.
