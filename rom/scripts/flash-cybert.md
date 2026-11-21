# Guia de Build (Linux) e Flash Seguro — Motorola Edge 60 Pro (`cybert` / `XT2507`)

Este guia cobre a compilação da imagem GSI **W10M Vanilla (`treble_arm64_bvN`)** em ambiente Linux (WSL2 ou VM na nuvem) e o procedimento seguro de instalação e recuperação stock no **Motorola Edge 60 Pro (`cybert` / `XT2507`)**.

---

## 1. Especificações do Alvo e Hardware Obrigatório (v1)

| Item | Especificação |
| --- | --- |
| **Dispositivo** | Motorola Edge 60 Pro (`cybert` / `XT2507`) |
| **SoC / Arquitetura** | MediaTek Dimensity 8350 Extreme (ARM64 / `arm64-v8a`) |
| **Tela** | pOLED `1220x2712` @ 120 Hz |
| **Particionamento** | Dynamic Partitions (`super`) / Project Treble |
| **Vendor Stock** | **Android 17** → a base GSI DEVE ser **Android 17 (API ≥ 17)** |
| **Variante GSI** | `treble_arm64_bvN` (**Vanilla**, sem GApps e sem MicroG) |
| **Hardware Obrigatório v1** | **Optical UDFPS + HBM dimlayer** (leitor biométrico óptico sob a tela) e **5G/VoLTE MediaTek IMS (`ims-mtk`)** |

---

## 2. Compilação da `system.img` (WSL2 ou VM Linux na Nuvem)

A compilação completa do AOSP 17 exige um ambiente **Linux x86_64** com:
- **Disco livre:** ≥ **350 GB** (SSD NVMe recomendado).
- **Memória RAM:** ≥ **32 GB** recomendados (mínimo absoluto 16 GB + swap).
- **Ferramentas:** `git`, `repo`, `python3`, `rsync`, `bc`, `bison`, `build-essential`, `curl`, `flex`, `libncurses5`, `unzip`, `zip`.

### Passo 2.1 — Exportar os 8 APKs W10M (no Windows)

Antes de rodar o build Linux, gere os 8 APKs Release/Signed em `rom/vendor_w10m/prebuilts/`:

```powershell
.\rom\scripts\export-apks.ps1
```

### Passo 2.2 — Executar o Pipeline de Build no Linux (WSL2 ou Cloud VM)

Se estiver usando **WSL2** no Windows 11, armazene `AOSP_DIR` dentro do sistema de arquivos nativo ext4 do WSL2 (por exemplo `$HOME/aosp-w10m`, **nunca** em `/mnt/c` ou `/mnt/f`, que é lento e case-insensitive):

```bash
export AOSP_DIR="$HOME/aosp-w10m"
export AOSP_BRANCH="android-17.0.0_r1"
export LUNCH_TARGET="treble_arm64_bvN-userdebug"

bash rom/scripts/build-gsi.sh
```

O script `rom/scripts/build-gsi.sh` executa automaticamente:
1. Verificação de disco (≥ 350 GB) e RAM.
2. `repo init` + cópia de `rom/manifests/local_manifest.xml` (TrebleDroid) + `repo sync`.
3. Cópia de `rom/vendor_w10m` para `vendor/w10m` e inclusão de `$(call inherit-product, vendor/w10m/w10m.mk)` em `device/phh/treble/base.mk`.
4. Dry-run de verificação com `git apply --check` nos patches de `rom/patches/frameworks_base` e `rom/patches/packages_apps_Launcher3` antes de aplicar qualquer alteração (veja `rom/patches/README.md` se algum patch exigir rebase).
5. Compilação de `systemimage` gerando `out/target/product/tdgsi_arm64_ab/system.img`.

---

## 3. AVISOS CRÍTICOS Antes de Desbloquear o Bootloader

> **ATENÇÃO — LEIA ANTES DE PROSSEGUIR:**
>
> 1. **Apagamento total de dados (Data Wipe):** desbloquear o bootloader executa um *factory reset* completo e apaga permanentemente todos os seus arquivos, fotos, aplicativos e contas da memória interna. Faça backup externo antes.
> 2. **Perda de garantia:** solicitar a chave OEM e desbloquear o bootloader anula a garantia oficial da Motorola.
> 3. **Play Integrity / Segurança / Streaming:** com o bootloader desbloqueado (e especialmente em uma GSI Vanilla sem Google Play Services), verificações **Play Integrity** (`MEETS_DEVICE_INTEGRITY` / `MEETS_STRONG_INTEGRITY`) falharão e o Widevine DRM pode cair de L1 para L3. Aplicativos bancários, carteiras digitais e alguns apps de streaming HD podem recusar funcionamento.

---

## 4. Pré-requisitos e Backup Obrigatório do `vbmeta.img`

1. Instale o **Android SDK Platform-Tools** (`adb` e `fastboot` atualizados — versão 34+ recomendada para suporte completo a `fastbootd`) e os **Drivers USB Motorola**.
2. Baixe previamente a ROM Stock oficial exata do seu **Motorola Edge 60 Pro (`cybert` / `XT2507`)** usando o **Lenovo/Motorola Software Fix (RSA — Rescue and Smart Assistant)** no Windows.
3. **Copie e guarde em local seguro o arquivo `vbmeta.img`** (e o pacote completo da ROM stock) da pasta de download do Software Fix (RSA) antes de executar qualquer comando `fastboot`. Você precisará desse `vbmeta.img` stock tanto para desabilitar AVB quanto para eventual restauração.
4. No celular: **Configurações → Sobre o telefone** → toque 7 vezes em *Número da versão* → **Opções do desenvolvedor** → ative **Desbloqueio de OEM** e **Depuração USB**.

---

## 5. Desbloqueio do Bootloader e Flash Seguro via `fastbootd`

### Passo 5.1 — Entrar no Bootloader e Desbloquear (apenas na primeira vez)

```bash
adb reboot bootloader
fastboot oem get_unlock_data
```

Envie a string retornada no portal oficial de desbloqueio da Motorola para obter sua chave `<CHAVE_OEM>` e execute:

```bash
fastboot oem unlock <CHAVE_OEM>
fastboot oem unlock <CHAVE_OEM>
```

*(O aparelho apagará todos os dados e reiniciará com o bootloader desbloqueado.)*

### Passo 5.2 — Desabilitar Verificação AVB/dm-verity (`vbmeta`)

Com o aparelho novamente no modo bootloader (`adb reboot bootloader`) e usando o `vbmeta.img` do backup da ROM stock:

```bash
fastboot flash --disable-verity --disable-verification vbmeta_a vbmeta.img
fastboot flash --disable-verity --disable-verification vbmeta_b vbmeta.img
```

### Passo 5.3 — Entrar em `fastbootd` e Flashear a GSI `system.img`

Em dispositivos com **Dynamic Partitions (`super`)**, o flash da partição lógica `system` DEVE ocorrer no modo **`fastbootd`** (userspace fastboot), nunca no bootloader legado:

```bash
fastboot reboot fastboot
```

Aguarde a tela exibir **`fastbootd`**. Em seguida, libere espaço na partição dinâmica `super` removendo `product_a` (se o slot ativo for `_b`, remova `product_b` conforme indicado por `fastboot getvar current-slot`):

```bash
fastboot delete-logical-partition product_a
```

Flasheie a imagem compilada `system.img` e limpe a partição de dados (`userdata`):

```bash
fastboot flash system system.img
fastboot -w
fastboot reboot
```

O primeiro boot pode levar de 2 a 4 minutos. Você verá a **boot animation pOLED `1220x2712` do W10M** seguida pela tela inicial do W10M Launcher.

---

## 6. Checklist Pós-Boot (UDFPS + 5G/VoLTE MediaTek IMS)

Após o primeiro boot:

1. **Optical UDFPS + HBM dimlayer:**
   - Cadastre sua digital em **W10M Settings → Segurança / Impressão digital**.
   - Valide que o ícone óptico UDFPS acende com brilho máximo (HBM) sobre o sensor sem deslocamento e sem sobreposição do relógio inferior esquerdo na tela de bloqueio.
   - Se necessário, ajuste em **Phh Treble Settings → Misc features** (`persist.sys.phh.fod.mediatek=true` e `persist.sys.phh.backlight.scale=0` já vêm pré-configurados em `vendor/w10m/w10m.mk`).
2. **5G / VoLTE MediaTek IMS (`ims-mtk`):**
   - As propriedades `persist.sys.phh.ims.floss=true`, `persist.sys.phh.ims.mtk=true` e `persist.dbg.ims_volte_enable=1` já vêm pré-configuradas em `w10m.mk`.
   - Abra **Phh Treble Settings → IMS features** e confirme **Request IMS network** + **Force the presence of 4G Calling setting** (e instale o APK IMS MediaTek se o dispositivo solicitar).
   - Teste uma chamada de voz em 4G/5G (VoLTE) e dados móveis 5G.

---

## 7. Recuperação para ROM Stock (Unbrick / Rollback via Software Fix / RSA)

Caso ocorra bootloop ou você queira voltar à ROM Stock Android 17 da Motorola:

1. No Windows, abra o **Lenovo/Motorola Software Fix (RSA — Rescue and Smart Assistant)**.
2. Coloque o Motorola Edge 60 Pro (`cybert` / `XT2507`) em modo bootloader (segure **Volume Menos + Power** com o aparelho desligado) e conecte via USB.
3. No **Software Fix (RSA)**, selecione **Rescue (Resgate)** → confirme o modelo **`XT2507` / Edge 60 Pro** → clique em **Download** e depois em **Rescue**.
4. O Software Fix (RSA) recriará automaticamente a tabela de partições dinâmicas (`super`, incluindo `product_a`/`product_b`), restaurará `vbmeta` original e reinstalará o sistema stock Android 17 completo.
5. **NUNCA** execute `fastboot oem lock` enquanto a GSI estiver instalada — isso causará *hard brick* por falha de AVB. Só rebloqueie o bootloader após restaurar 100% do firmware stock oficial pelo Software Fix (RSA) e confirmar que o sistema stock inicializa normalmente.
