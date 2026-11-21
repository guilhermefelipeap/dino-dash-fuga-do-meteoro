# Design Doc — W10M-OS GSI (Custom ROM Android Estilo Windows 10 Mobile)

**Data:** 2026-11-21  
**Status:** Pronto para aprovação do usuário  
**Alvo principal:** Motorola Edge 60 Pro (`cybert` / `XT2507`, MediaTek Dimensity 8350 Extreme, 6.7" pOLED 2712×1220 120 Hz, Vendor stock Android 17)

---

## 1. Intenção e Motivação

Construir uma **Custom ROM Android completa** com identidade visual, navegação e experiência de sistema inteiramente baseadas no **Windows 10 Mobile** — indo além de um launcher comum. O usuário já testou a abordagem de launcher (`MetroPhone-v1.0.0.apk` presente neste repositório) e concluiu que apenas substituir a tela inicial não entrega a sensação de um sistema Windows Phone verdadeiro, pois a interface do Android padrão continua aparecendo na barra de status, central de ações, tela de bloqueio, barra de navegação, tela de apps recentes, diálogos de sistema e aplicativos nativos.

O objetivo é criar a **W10M-OS GSI**: uma imagem de sistema Android (**GSI Vanilla ARM64**, sem Google Services) baseada em **AOSP + TrebleDroid**, com modificações profundas no `SystemUI` / `Launcher3` (Recents), overlays globais do framework, boot animation e uma suíte completa de apps nativos estilo Windows 10 Mobile embutidos como apps privilegiados de sistema (`/system/priv-app`).

---

## 2. Objetivos, Não-Objetivos e Anti-Objetivos

### Objetivos (v1)
- **Sistema inteiro no estilo Windows 10 Mobile:**
  - **Tema global (Framework RROs):** preto puro `#000000` (aproveitando o painel pOLED do Edge 60 Pro) e tema claro `#FFFFFF`, cantos retos (`0dp`), paleta de cores de destaque (*Accent Colors*) aplicada globalmente e tipografia limpa estilo Segoe/Metro (fonte livre *Selawik*).
  - **Camada `SystemUI` + `Launcher3` (Recents):**
    - **Tela de bloqueio (Lockscreen):** relógio e data grandes no canto inferior esquerdo + ícones compactos de contagem de notificações, **preservando obrigatoriamente o desbloqueio por digital sob a tela (UDFPS óptico) e PIN/senha**.
    - **Barra de status + Action Center:** barra superior minimalista; deslizar para baixo abre as *Quick Actions* quadradas (grade expansível 4 colunas) + notificações agrupadas no estilo W10M.
    - **Barra de navegação:** 3 ícones clássicos W10M (**Voltar**, **Windows/Home**, **Busca**) com fundo preto sólido. O botão **Busca** aciona a **Busca Universal W10M** integrada *(decisão proposta pelo agente)*.
    - **App Switcher (Recents — `Launcher3`/Quickstep):** cartões horizontais em tela inteira com botão `X` no topo para fechar cada app.
    - **Diálogos de sistema:** barra de volume no topo da tela (expansível para toque + mídia) e menu de energia estilo "deslize para desligar".
  - **Hardware essencial no `cybert`:** manter **biometria óptica sob a tela (UDFPS)** e **chamadas 5G/VoLTE (MediaTek IMS via TrebleDroid)** habilitados na configuração da ROM.
  - **Boot Animation:** animação de inicialização minimalista estilo Windows 10 Mobile em fundo preto puro (1220×2712 pOLED).
- **Suíte completa de apps W10M embutidos em `/system/priv-app`:**
  1. **Start Screen (Live Tiles) + Lista Alfabética + Busca Universal W10M** (launcher padrão único da ROM, evoluindo o `MetroPhone` existente)
  2. **Configurações (W10M Settings)** — hub W10M nativo para personalização/preferências da ROM delegando telas profundas de hardware/operadora ao AOSP `Settings` estilizado pelo RRO preto/`0dp` *(decisão proposta pelo agente)*
  3. **Telefone & Pessoas** — Discador, Histórico, Contatos **e tela nativa de chamada ativa/recebida (`InCallService` / `ROLE_DIALER`)** no visual W10M
  4. **Mensagens (SMS puro na v1)** — app padrão de SMS (`ROLE_SMS`) em visual W10M
  5. **Relógio & Alarmes**
  6. **Clima** (via Open-Meteo, sem API key)
  7. **Calculadora** (Padrão + Científica)
  8. **Explorador de Arquivos**
  9. **Galeria / Fotos**
- **Build Vanilla (sem GApps):** imagem limpa sem Google Play Services (`arm64_bvN`), compatível com instalação de APKs Android comuns.
- **Fluxo compatível com o PC Windows do usuário:**
  - Todo o código dos apps W10M, RRO overlays, boot animation, árvore `vendor/w10m`, patches e scripts é desenvolvido, versionado e testado (apps + overlays no emulador Android local) no **Windows**.
  - A geração final da `system.img` GSI e validação dos patches de código-fonte AOSP (`SystemUI`/`Launcher3`) é preparada em scripts reproduzíveis para **Linux** (WSL2 Ubuntu ou VM Linux na nuvem).

### Não-Objetivos (v1)
- **Executar binários originais `.xap` / `.appx` (UWP/WinRT) do Windows Phone:** tecnicamente inviável no kernel Linux/Android ARM64 e proprietário da Microsoft.
- **Suporte a MMS de operadora (APN/MMSC/WAP Push) na v1:** `w10m-messages` foca em **SMS puro** na v1.
- **Portar Windows ARM (WoA):** incompatível com MediaTek Dimensity 8350 Extreme.
- **Criar Device Tree / Kernel / Vendor próprio para o `cybert`:** a ROM reaproveita a partição `vendor` original da Motorola via Project Treble.
- **Incluir GApps / Play Services / MicroG:** build estritamente **Vanilla**.

### Anti-Objetivos
- Deixar elementos visuais do Material You / Android padrão (cantos arredondados gigantes, pílulas dinâmicas) vazando na interface principal.
- Quebrar chamadas de emergência ou o posicionamento do sensor óptico UDFPS/HBM ao customizar o `InCallService` e a Lockscreen.
- Prometer uma `system.img` compilada diretamente no Windows ou patches `git apply` cegos sem etapa explícita de integração/compilação em árvore Linux AOSP sincronizada.

---

## 3. Restrições e Ambiente

- **Dispositivo alvo:** Motorola Edge 60 Pro (`cybert`, `XT2507`), MediaTek Dimensity 8350 Extreme (ARM64), Dynamic Partitions / Project Treble, tela pOLED 2712×1220 120 Hz, **Android 17 stock (Hello UI)**.
  - **Restrição crítica de compatibilidade Treble:** a API do GSI precisa ser **≥ API do vendor do aparelho**. Como o `cybert` está no **Android 17**, a compilação final da `system.img` para esse aparelho exige base **AOSP/TrebleDroid Android 17+** (compatível com o vendor 17).
  - **Hardware MediaTek em GSI:** UDFPS óptico e VoLTE/IMS serão integrados via configurações e patches **TrebleDroid MediaTek** (`persist.sys.phh.ims.*`, overlay UDFPS/dimlayer). Recursos proprietários da Motorola (câmera avançada de 3 lentes, Dolby Atmos, Smart Connect, botão Moto AI) podem ter funcionalidade parcial.
  - **Bootloader:** requer desbloqueio oficial Motorola (`fastboot`), o que apaga dados, afeta garantia e pode falhar Play Integrity.
- **Ambiente local do usuário:** PC com **Windows** (Android Studio, SDK, `adb`, `emulator` e AVD já disponíveis).
  - **Compilação AOSP:** exige **Linux (Ubuntu 22.04/24.04)**, **~350–500 GB SSD livre** e **32 GB+ RAM** (WSL2 ou VM Linux na nuvem). Portanto, o projeto maximiza cobertura visual via **RRO overlays + apps W10M** verificáveis no Windows/AVD e separa os **patches de código-fonte (`SystemUI` / `Launcher3`)** para a etapa de integração/build no Linux *(decisão proposta pelo agente)*.

---

## 4. Abordagens Consideradas

1. **Abordagem 1 — Custom ROM via GSI (AOSP + TrebleDroid) com camada W10M completa *(Escolhida)***
   - *Trade-offs:* Entrega uma Custom ROM real com todo o sistema transformado, mantendo o `vendor` da Motorola; exige ambiente Linux para compilar a `system.img` final e atenção extra à compatibilidade TrebleDroid (API ≥ 17, UDFPS óptico, MediaTek IMS).
   - *Por que foi escolhida:* O usuário quer o **sistema inteiro** em estilo Windows 10 Mobile como Custom ROM Vanilla independente.
2. **Abordagem 2 — Módulo de Sistema (Magisk/KernelSU + LSPosed + RRO Overlays) sobre a Hello UI stock**
   - *Trade-offs:* Compila 100% no Windows e preserva 100% da câmera/hardware Motorola, mas depende de hooks sobre a ROM proprietária e não é uma Custom ROM independente.
3. **Abordagem 3 — Custom ROM nativa dedicada ao `cybert` (Device Tree + Vendor do zero)**
   - *Trade-offs:* Inviável no curto prazo pela ausência de árvore LineageOS/AOSP estável para o MediaTek Dimensity 8350 Extreme.

---

## 5. Arquitetura e Design do Sistema (`W10M-OS GSI`)

### 5.1 Estrutura do Repositório (Monorepo Híbrido Windows + AOSP)

```text
/
├── apps/                          # Suíte de apps nativos W10M (compila e testa no Windows via Gradle)
│   ├── core-ui/                   # Tema W10M, tipografia Selawik, Accent Colors, Pivot/CommandBar, ThemeProvider compartilhado
│   ├── w10m-launcher/             # Start Screen (Live Tiles) + Lista Alfabética + Busca Universal W10M
│   ├── w10m-settings/             # Hub de Configurações W10M + delegação p/ AOSP Settings temado via RRO
│   ├── w10m-phone-people/         # Discador, CallLog, Hub Pessoas + InCallService (ROLE_DIALER)
│   ├── w10m-messages/             # Mensagens SMS puro (ROLE_SMS)
│   ├── w10m-clock-weather/        # Relógio/Alarmes/Cronômetro/Timer + Clima (Open-Meteo)
│   ├── w10m-calculator/           # Calculadora Padrão + Científica W10M
│   ├── w10m-files/                # Explorador de Arquivos W10M
│   └── w10m-photos/               # Galeria / Fotos W10M
├── rom/                           # Camada AOSP / TrebleDroid (consumida no build Linux)
│   ├── vendor_w10m/               # Árvore vendor/w10m para o AOSP
│   │   ├── w10m.mk                # Product makefile (priv-apps, RROs, bootanimation, props TrebleDroid/MTK IMS/UDFPS)
│   │   ├── Android.bp             # android_app_import dos APKs + runtime_resource_overlay dos RROs
│   │   ├── permissions/           # privapp-permissions-w10m.xml + default-permissions-w10m.xml
│   │   ├── overlay/               # RROs globais (framework-res, SystemUI, Settings, cantos 0dp, tema preto pOLED, ícones navbar)
│   │   ├── prebuilts/             # APKs release exportados do Gradle (Windows) + bootanimation.zip
│   │   └── media/                 # Assets de boot animation (1220x2712 pOLED)
│   ├── patches/                   # Patches Git + guia de integração por repo AOSP (aplicados no Linux)
│   │   ├── frameworks_base/       # SystemUI: Lockscreen W10M (preservando UDFPS), Action Center, Navbar Search, Volume/Power
│   │   └── packages_apps_Launcher3/ # Quickstep Recents horizontal com botão X (onde Recents realmente reside)
│   ├── manifests/                 # local_manifest.xml para AOSP + TrebleDroid (branch alvo API ≥ 17)
│   └── scripts/                   # Scripts de automação Windows/Linux
│       ├── export-apks.ps1        # Compila os APKs release no Windows e copia para rom/vendor_w10m/prebuilts/
│       ├── generate-bootanim.py   # Gera bootanimation.zip em 1220x2712 (pOLED)
│       ├── build-gsi.sh           # Script Linux: repo sync, apply TrebleDroid + W10M patches, lunch treble_arm64_bvN, m systemimage
│       └── flash-cybert.md        # Guia seguro de backup, fastbootd flash, vbmeta e restauração stock do Edge 60 Pro
└── docs/                          # Design docs e planos
```

### 5.2 Identidade Visual Global Windows 10 Mobile
- **Paleta base:**
  - Modo Escuro (padrão pOLED): `#000000` (fundo), `#1F1F1F` (superfície), `#333333` (bordas), `#FFFFFF` / `#A6A6A6` (texto).
  - Modo Claro: `#FFFFFF` (fundo), `#F2F2F2` (superfície), `#000000` (texto).
- **Accent Color global:** configurável em `Configurações -> Personalização -> Cores`, sincronizada entre todos os apps W10M via `ContentProvider` em `core-ui` e refletida nos overlays RRO do sistema.
- **Geometria e Tipografia:** cantos `0dp` em todo o sistema; fonte livre **Selawik** (métrica compatível com Segoe UI, licença SIL OFL) com cabeçalhos grandes estilo Pivot.

### 5.3 Camada de Sistema: RRO Overlays + Patches `SystemUI` / `Launcher3`
1. **RRO Overlays (compiláveis e verificáveis já no fluxo Windows/AVD + embutidos na ROM):**
   - Sobrescrevem `framework-res`, `SystemUI` e `Settings` com fundo `#000000`, cantos `0dp`, ícones vetoriais da barra de navegação (Voltar / Start / Busca) e paleta de destaque W10M.
2. **Patches `frameworks/base` (`SystemUI`) — integração na árvore Linux AOSP:**
   - **Lockscreen W10M com UDFPS preservado:** relógio e data grandes no canto inferior esquerdo + até 5 ícones compactos de notificação, **mantendo intacta a área/camada do sensor óptico sob a tela (UDFPS + HBM dimlayer do TrebleDroid)** e o teclado PIN/senha em estilo reto W10M.
   - **Action Center:** grade expansível de *Quick Actions* retangulares (`0dp`, 4 colunas, 1 linha recolhida -> 4 linhas expandidas) + notificações agrupadas sem cards arredondados.
   - **Barra de Navegação + Busca Universal:** os 3 botões clássicos; tocar na lupa dispara `ACTION_ASSIST` vinculado à **Busca Universal W10M** (apps, contatos, arquivos, configurações + encaminhamento web para o navegador instalado) *(decisão proposta pelo agente)*.
   - **Volume e Energia:** painel de volume ancorado no topo (expansível para Toque + Mídia) e diálogo "deslize para desligar".
3. **Patches `packages/apps/Launcher3` (Quickstep Recents) — integração na árvore Linux AOSP:**
   - Ajusta a tela de apps recentes para cartões horizontais em tela cheia com botão `X` no topo.
4. **Compatibilidade MediaTek `cybert` (`w10m.mk`):**
   - Inclui propriedades e pacotes TrebleDroid para **VoLTE / MediaTek IMS** (`ims-mtk`) e calibração de **UDFPS óptico** em painéis pOLED.

### 5.4 Suíte de Apps Nativos W10M (`/system/priv-app`)
- **`w10m-launcher`**: evolução do `MetroPhone` atual — Start Screen (4 ou 6 colunas, tiles 1×1 / 2×2 / 4×2, transparência configurável sobre papel de parede, pastas de tiles, Live Tiles via `NotificationListenerService` + provedores internos), Lista Alfabética A–Z e **Busca Universal W10M** (`ACTION_ASSIST`).
- **`w10m-settings`** *(decisão proposta pelo agente)*: tela inicial em categorias clássicas W10M + busca; controla nativamente toda a **Personalização W10M** (tema, Accent Color, transparência, colunas de tiles, ação do botão Busca, Live Tiles) e delega fluxos profundos de hardware/operadora (Wi-Fi, Bluetooth, eSIM, cadastro de digital UDFPS/PIN, permissões) para as telas do AOSP `Settings` estilizadas pelo nosso RRO preto/`0dp`. Isso mantém o app compilável via Gradle no Windows sem quebrar APIs ocultas do Android.
- **`w10m-phone-people`**: Discador, Histórico (`CallLog`), Hub Pessoas (`ContactsContract` com avatares circulares e salto A–Z) e **`InCallService` (`ROLE_DIALER`)** completo no visual W10M — tela de chamada recebida (deslizar/atender/recusar) e chamada ativa (mudo, viva-voz, teclado DTMF, Bluetooth, espera, troca de SIM), com tratamento cuidadoso de proximidade, tela bloqueada e chamadas de emergência.
- **`w10m-messages`**: app padrão de **SMS puro** (`ROLE_SMS`) em fundo preto com balões na cor de destaque, recebimento/envio via `SmsManager`/`SmsReceiver` e integração com Live Tile (sem MMS na v1).
- **`w10m-clock-weather`**: Relógio mundial, Alarmes reais (`AlarmManager`), Cronômetro, Temporizador + Clima via Open-Meteo.
- **`w10m-calculator`**: Padrão + Científica no layout W10M.
- **`w10m-files`**: gerenciador de arquivos com armazenamento interno, categorias e *CommandBar* inferior.
- **`w10m-photos`**: galeria local (`MediaStore`) agrupada por data/álbuns + fonte para Live Tile de Fotos.

### 5.5 Fases de Entrega
- **Fase 1 — Suíte Modular de Apps W10M (100% compilável e testável no Windows / Emulador AVD):** migração para multi-módulo Gradle (`apps/core-ui` + 8 apps incluindo `InCallService`, `ROLE_SMS` e Busca Universal), testes unitários e validação visual no emulador.
- **Fase 2 — Camada ROM (`rom/vendor_w10m`):** `w10m.mk`, `Android.bp` (`android_app_import`), `privapp-permissions-w10m.xml`, RRO overlays globais (`framework-res`, `SystemUI`, `Settings`), gerador de `bootanimation.zip` (1220×2712), configs TrebleDroid (MTK IMS + UDFPS) e `export-apks.ps1`.
- **Fase 3 — Pipeline Linux GSI + Patches `SystemUI` / `Launcher3`:** `local_manifest.xml` (pinando base AOSP/TrebleDroid API ≥ 17), patches estruturados para `frameworks/base` e `packages/apps/Launcher3`, `build-gsi.sh` (`arm64_bvN` Vanilla) e `flash-cybert.md` (guia seguro de backup, `fastbootd`, `vbmeta` e restauração stock). *Nota: a aplicação e compilação final dos patches de código-fonte do `SystemUI`/`Launcher3` e da `system.img` ocorre na máquina Linux (WSL2 ou VM na nuvem) com a árvore AOSP sincronizada.*

---

## 6. Decisões em Aberto para o Implementador (Builder)

- **Commit/tag exata da base AOSP/TrebleDroid API ≥ 17** disponível no momento do sync Linux (ex.: branch `treble_experimentations` / `treble_aosp` correspondente ao Android 17).
- **Detalhes internos dos módulos Gradle** (injeção de dependência, persistência DataStore/Room, assinatura de debug/release para `android_app_import`).
- **Estratégia exata de fallback de emergência no `InCallService`** (delegação ou UI simplificada segura para números de emergência).
- **Mapeamento opcional do botão físico Moto AI** (overlay/keylayout opcional caso o keycode do `cybert` seja exposto ao framework).
