# Design Doc — Launcher + Suíte Estilo Windows Phone para Android

**Data:** 2026-11-18  
**Status:** Pronto para aprovação do usuário

---

## 1. Intenção e Motivação

Criar uma experiência completa estilo **Windows Phone (Metro / Modern UI)** para Android que possa ser:
1. **Testada no PC** via emulador Android (Android Studio / AVD `Medium_Phone` já disponível no ambiente).
2. **Instalada no celular Android** via APK para **uso real como celular principal**.

O objetivo central é entregar a identidade visual, a fluidez e a organização do Windows Phone no dia a dia **sem sacrificar** a compatibilidade de um celular principal (WhatsApp, aplicativos de banco, câmera original, chamadas, dados móveis 4G/5G e Play Store).

---

## 2. Objetivos, Não-Objetivos e Anti-Objetivos

### Objetivos (v1)
- Substituir a tela inicial padrão do Android (`HOME` / `DEFAULT` intent) com **Start Screen** de Live Tiles dinâmicas e **Lista de Apps** alfabética.
- Exibir notificações reais do Android dentro das Live Tiles (contadores e prévias animadas) usando `NotificationListenerService`.
- Incluir uma suíte inicial de apps integrados no visual Metro: **Telefone + Pessoas**, **Configurações** e **Relógio + Clima**.
- Permitir personalização completa do visual Metro (tema escuro/claro, cor de destaque, fundo sólido ou papel de parede com tiles translúcidas).
- Compilar um APK instalável e testável tanto no emulador local quanto em aparelho físico Android.

### Não-Objetivos (v1)
- Substituir o kernel, drivers ou sistema operacional base (Android AOSP / Linux Mobile).
- Criar uma Tela de Bloqueio própria na v1 (devido à restrição do Android moderno de exigir desbloqueio duplo ao usar biometria/PIN sem root).
- Substituir apps de terceiros completos (WhatsApp, navegador, câmera do fabricante ou apps bancários).
- Criar app de SMS próprio na v1 (mensagens continuam usando o app padrão do aparelho, com notificações refletidas na Live Tile).

### Anti-Objetivos
- Quebrar apps bancários ou Play Integrity (ex.: exigir root ou bootloader desbloqueado).
- Exigir configuração complexa de chaves de API externas pagas para funcionar (clima deve usar fonte gratuita sem API key, como Open-Meteo, ou fallback manual).
- Interface lenta ou travada durante rolagem/animação de tiles em uso diário.

---

## 3. Restrições e Ambiente

- **Plataforma alvo:** Android (API 26+ / Android 8.0 Oreo até Android 15 / targetSdk 35).
- **Sem root:** Todas as integrações devem usar APIs públicas do Android com fluxos claros de solicitação de permissão em tempo de execução (`NotificationListenerService`, `READ_CONTACTS`, `READ_CALL_LOG`, `CALL_PHONE`, `ACCESS_COARSE_LOCATION` opcional para clima, e `REQUEST_DELETE_PACKAGES` para desinstalação pela lista de apps).
- **Ambiente de desenvolvimento verificado no PC:**
  - Windows com Android Studio instalado em `C:\Program Files\Android\Android Studio` (com JBR embutido).
  - Android SDK em `%LOCALAPPDATA%\Android\Sdk` (com `adb.exe`, `emulator.exe` e AVD `Medium_Phone` já criados).
  - Sem Flutter instalado no ambiente.

---

## 4. Abordagens Consideradas

1. **Launcher + Suíte estilo Windows Phone para Android em APK (Escolhida)**
   - *Prós:* Mantém 100% dos apps e serviços essenciais do celular principal funcionando, testa rápido no emulador do PC e instala via APK sem risco ao aparelho.
   - *Contras:* A barra de status do sistema e telas internas de apps de terceiros mantêm o visual padrão do Android.
2. **Custom ROM baseada em Android (AOSP)**
   - *Prós:* Altera SystemUI e sistema inteiro nativamente.
   - *Contras:* Exige centenas de GB para compilar, drivers específicos do modelo do celular e costuma bloquear apps de banco. *(Fica como plano B caso a abordagem 1 não satisfaça o usuário após o uso.)*
3. **Linux Mobile do zero (postmarketOS + shell próprio)**
   - *Prós:* Independência total de SO.
   - *Contras:* Incompatível com uso como celular principal (sem bancos, WhatsApp oficial e suporte limitado de hardware).

---

## 5. Decisões de Arquitetura e Produto

### 5.1 Stack Técnica *(decisão técnica proposta pelo agente)*
- **Linguagem e UI:** Kotlin + Jetpack Compose (Android nativo), aproveitando diretamente o Android Studio/SDK instalados e garantindo acesso direto e sem atrito às APIs de Launcher, Telecom, Contatos e Notificações.
- **Persistência local:** DataStore / JSON ou Room para salvar posição, tamanho e personalização das tiles e preferências visuais.
- **Clima sem chave:** Open-Meteo API (gratuita, sem API key) com cache local para a Live Tile de Clima e app de Clima.

### 5.2 Navegação Principal (Start Screen <-> Lista de Apps)
- `HorizontalPager` em tela cheia com duas páginas principais:
  - **Página 0 — Start Screen:**
    - Grade vertical com suporte a 3 tamanhos de tile (grade base de 4 unidades de largura, suportando **Pequena 1x1**, **Média 2x2** e **Larga 4x2**).
    - Modo de edição (toque longo em uma tile): permite redimensionar entre os 3 tamanhos, mover/reordenar na grade e desafixar.
    - **Live Tiles:** tiles conectadas a dados reais (notificações ativas do Android por pacote, ligações perdidas, clima atual, hora/próximo alarme) alternam suavemente (animação de flip/slide vertical estilo Metro) entre ícone+contador e prévia de texto.
    - Botão de seta circular (`->`) no final da lista ou gesto de deslize para ir à Lista de Apps.
  - **Página 1 — Lista de Apps:**
    - Barra de busca instantânea no topo + botão de voltar para Start Screen.
    - Lista alfabética de todos os apps instalados com `LAUNCHER` intent, agrupados por letra inicial (com quadrado na cor de destaque).
    - Tocar em qualquer cabeçalho de letra abre uma grade overlay A–Z para salto rápido até a letra desejada (clássico do Windows Phone).
    - Toque longo em um app abre opções: **Fixar na Tela Inicial**, **Informações do App**, **Desinstalar**.

### 5.3 Identidade Visual Metro
- **Temas:** Escuro (fundo `#000000`, texto `#FFFFFF`) e Claro (fundo `#FFFFFF`, texto `#000000`).
- **Paleta de Cores de Destaque (Accent Colors):** presets clássicos (Cobalt, Emerald, Crimson, Amber, Violet, Cyan, Magenta, Lime).
- **Fundo da Start Screen:** opção entre **Fundo Sólido** (tiles com cor de destaque cheia) ou **Papel de Parede** (imagem de fundo escolhida pelo usuário + tiles translúcidas com opacidade ajustável).
- **Tipografia:** estilo Segoe WP / sans-serif leve com títulos grandes em caixa baixa nos cabeçalhos de Hub/Pivot.

### 5.4 Apps Integrados na v1
Todos seguem o padrão visual Metro (cabeçalhos grandes com navegação horizontal por abas estilo Pivot/Hub):
1. **Telefone & Pessoas:**
   - Hub unificado ou com acesso direto entre si: abas **histórico** (chamadas recentes via `CallLog`), **teclado** (discador numérico com busca rápida) e **contatos** (agenda via `ContactsContract` com salto alfabético).
   - Realiza chamadas usando `ACTION_CALL` (com permissão) ou fallback para `ACTION_DIAL`.
2. **Configurações:**
   - Lista limpa agrupada para configurar o ambiente Metro (tema, cor de destaque, fundo/translucidez, tamanho da grade, ativar permissão de Live Tiles/notificações, definir como Launcher padrão) + atalhos para as telas nativas do Android (Wi-Fi, Bluetooth, Som, Bateria, Rede Móvel).
3. **Relógio & Clima:**
   - **Relógio (integrado ao sistema):** exibição de hora/data em estilo Metro e visualização do próximo alarme agendado no aparelho (`AlarmManager.getNextAlarmClock()`), com atalhos rápidos via `AlarmClock` intents (`ACTION_SET_ALARM`, `ACTION_SHOW_ALARMS`) para criar alarmes ou abrir a lista no Relógio padrão do Android (sem motor próprio de alarmes na v1).
   - **Clima:** previsão atual e próximos dias via Open-Meteo (por localização aproximada ou cidade escolhida), alimentando automaticamente a Live Tile de Clima na Start Screen.

---

## 6. O que fica a cargo do implementador (Builder)
- Estrutura de pacotes e módulos Gradle do projeto Android.
- Biblioteca exata de persistência (Room vs Proto/JSON DataStore) e cliente HTTP leve (Ktor/OkHttp/HttpURLConnection) para o clima.
- Algoritmo de posicionamento/empacotamento das tiles na grade durante drag-and-drop e redimensionamento.
- Estados de fallback elegantes quando o usuário ainda não concedeu alguma permissão (ex.: mostrar banner discreto ou tile de aviso para ativar acesso a notificações/contatos).
