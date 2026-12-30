# Dino Dash • revisão de arte e movimento

Base do PR 1 em 14150336. Comparar em Game View vertical 9:16 com vídeos 03 e 04 e imagem das três telas. Todos os testes em Play e aparelho estão pendentes. Trabalhar com perfil de teste isolado. Nunca zerar PlayerPrefs.

## Teste piloto
Abrir DinoDashUnity na branch desta revisão. Conferir Console e entrar em Play pela cena principal. Começar pelo Rexy. Verificar se DinoVisualPass aparece no GameManager. Comparar com o commit base, na mesma resolução e trecho. Capturar pelo menu Dino Dash > Capturar tela em Play Mode. Conferir o PNG em DinoReview no caminho indicado no Console. Para vídeo, gravar a Game View com o gravador local. O comando só salva fotos.

## Fichas de comparação com vídeo 04
|Personagem|Quadro aproximado|Movimento a verificar|Sinal de falha|
|---|---|---|---|
|Rexy|5 s|Acento na chegada ao solo e na fúria|Oscilação dupla com Animator|
|Trike|15 s|Cabeça baixa durante investida|Chifres atravessando a ponte|
|Velo|25 s|Giro curto e contrapeso lateral|Desvio aparente da faixa|
|Ankylo|35 s|Giro atrasado e aterrissagem pesada|Cauda escondendo moedas|
|Ptera|45 s|Inclinação suave no planeio|Asas encobrindo HUD|

Revisar corrida, salto, aterrissagem, deslize e habilidade aplicável. Para cada clipe registrar espécie, ação, instante, evidência e resultado de cada princípio (OK, ajustar ou não aplicável com motivo).

1. Compressão e extensão sem deformação permanente.
2. Antecipação sem atrasar o comando.
3. Encenação com leitura da faixa livre.
4. Ação direta e poses-chave com transições coerentes.
5. Continuidade e sobreposição de tronco e extremidades.
6. Aceleração e desaceleração sem saltos de pose.
7. Arcos naturais do centro de massa.
8. Ação secundária sem esconder o obstáculo.
9. Ritmo em velocidade inicial e máxima.
10. Exagero proporcional à habilidade.
11. Volume e apoio sólidos no contato.
12. Apelo e silhueta distintos em tela pequena.

## Cenário e menus
Conferir a lava nos dois lados, especialmente curvas visuais, rampas e queda. Malha adicional em y=-1,35 e |x| entre 4,15 e 10,40. Verificar sobreposição ao cenário, presença do shader URP Particles/Unlit no build e contraste com âmbar. Se o shader faltar, a camada é omitida. Conferir pausa, retorno ao título e reinício.

Gravar título, loja com rolagem pelos cinco cards, conquistas e coleção 2 × 3 com filtros. Comparar com a referência de madeira, pedra e metal. Usar também 20:9 e recorte de câmera. Conferir toque em aparelho Android e comparar CPU, GPU, memória e tempo por quadro com a base.

## Entrega
Organizar capturas por aparelho, versão e espécie. Separar imagens de referência e gameplay real. Registrar falhas e só aprovar após rever o clipe. Não publicar automaticamente. A versão procedural preserva os modelos. Reconstrução 3D, pintura externa, clipes esqueléticos, novos inimigos e campanha não foram realizados.
