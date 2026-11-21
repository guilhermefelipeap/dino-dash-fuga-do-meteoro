package com.w10m.settings.domain

import android.provider.Settings
import java.text.Normalizer

data class SettingsSubItem(
    val title: String,
    val subtitle: String,
    val systemAction: String? = null,
    val inAppRoute: String? = null
)

data class SettingsCategory(
    val id: String,
    val title: String,
    val subtitle: String,
    val items: List<SettingsSubItem>
)

object SettingsCategoryRegistry {

    const val ROUTE_PERSONALIZATION: String = "personalization"

    val categories: List<SettingsCategory> = listOf(
        SettingsCategory(
            id = "system",
            title = "Sistema",
            subtitle = "Tela, som, bateria, armazenamento, aplicativos, sobre",
            items = listOf(
                SettingsSubItem(
                    title = "Tela",
                    subtitle = "Brilho, taxa de atualização, tempo limite",
                    systemAction = Settings.ACTION_DISPLAY_SETTINGS
                ),
                SettingsSubItem(
                    title = "Som e notificações",
                    subtitle = "Volume, toques, vibração",
                    systemAction = Settings.ACTION_SOUND_SETTINGS
                ),
                SettingsSubItem(
                    title = "Bateria",
                    subtitle = "Economia de bateria, consumo por aplicativo",
                    systemAction = Settings.ACTION_BATTERY_SAVER_SETTINGS
                ),
                SettingsSubItem(
                    title = "Armazenamento",
                    subtitle = "Espaço interno, arquivos, cache",
                    systemAction = Settings.ACTION_INTERNAL_STORAGE_SETTINGS
                ),
                SettingsSubItem(
                    title = "Aplicativos",
                    subtitle = "Gerenciar aplicativos instalados e padrões",
                    systemAction = Settings.ACTION_APPLICATION_SETTINGS
                ),
                SettingsSubItem(
                    title = "Sobre",
                    subtitle = "Informações do dispositivo, versão do Android e GSI",
                    systemAction = Settings.ACTION_DEVICE_INFO_SETTINGS
                )
            )
        ),
        SettingsCategory(
            id = "devices",
            title = "Dispositivos",
            subtitle = "Bluetooth, NFC, transmitir tela",
            items = listOf(
                SettingsSubItem(
                    title = "Bluetooth",
                    subtitle = "Parear fones, alto-falantes e acessórios",
                    systemAction = Settings.ACTION_BLUETOOTH_SETTINGS
                ),
                SettingsSubItem(
                    title = "NFC e pagamentos",
                    subtitle = "Compartilhamento por aproximação",
                    systemAction = Settings.ACTION_NFC_SETTINGS
                ),
                SettingsSubItem(
                    title = "Transmitir tela",
                    subtitle = "Conectar a telas sem fio",
                    systemAction = Settings.ACTION_CAST_SETTINGS
                )
            )
        ),
        SettingsCategory(
            id = "network",
            title = "Rede e sem fio",
            subtitle = "Wi-Fi, rede celular e eSIM, modo avião, VPN",
            items = listOf(
                SettingsSubItem(
                    title = "Wi-Fi",
                    subtitle = "Redes sem fio, preferências de conexão",
                    systemAction = Settings.ACTION_WIFI_SETTINGS
                ),
                SettingsSubItem(
                    title = "Rede celular e eSIM",
                    subtitle = "Operadora, SIM, roaming de dados",
                    systemAction = Settings.ACTION_NETWORK_OPERATOR_SETTINGS
                ),
                SettingsSubItem(
                    title = "Modo avião",
                    subtitle = "Desativar todas as conexões sem fio",
                    systemAction = Settings.ACTION_AIRPLANE_MODE_SETTINGS
                ),
                SettingsSubItem(
                    title = "Mais redes e VPN",
                    subtitle = "VPN, DNS privado, ponto de acesso",
                    systemAction = Settings.ACTION_WIRELESS_SETTINGS
                )
            )
        ),
        SettingsCategory(
            id = "personalization",
            title = "Personalização",
            subtitle = "Cores, tema escuro, opacidade dos blocos, tela inicial",
            items = listOf(
                SettingsSubItem(
                    title = "Cores e tema",
                    subtitle = "Modo escuro ou claro, cor de destaque W10M",
                    inAppRoute = ROUTE_PERSONALIZATION
                ),
                SettingsSubItem(
                    title = "Tela inicial e blocos",
                    subtitle = "Opacidade dos blocos, mostrar mais blocos (4/6 colunas)",
                    inAppRoute = ROUTE_PERSONALIZATION
                ),
                SettingsSubItem(
                    title = "Botão Pesquisar",
                    subtitle = "Alvo da lupa na barra de navegação",
                    inAppRoute = ROUTE_PERSONALIZATION
                )
            )
        ),
        SettingsCategory(
            id = "accounts",
            title = "Contas",
            subtitle = "Suas contas, email, sincronização",
            items = listOf(
                SettingsSubItem(
                    title = "Contas e sincronização",
                    subtitle = "Gerenciar contas sincronizadas",
                    systemAction = Settings.ACTION_SYNC_SETTINGS
                ),
                SettingsSubItem(
                    title = "Adicionar conta",
                    subtitle = "Configurar uma nova conta no dispositivo",
                    systemAction = Settings.ACTION_ADD_ACCOUNT
                )
            )
        ),
        SettingsCategory(
            id = "time_language",
            title = "Hora e idioma",
            subtitle = "Data e hora, região, idioma, teclado",
            items = listOf(
                SettingsSubItem(
                    title = "Data e hora",
                    subtitle = "Fuso horário e formato de 24 horas",
                    systemAction = Settings.ACTION_DATE_SETTINGS
                ),
                SettingsSubItem(
                    title = "Idioma e região",
                    subtitle = "Idioma de exibição do sistema",
                    systemAction = Settings.ACTION_LOCALE_SETTINGS
                ),
                SettingsSubItem(
                    title = "Teclado",
                    subtitle = "Métodos de entrada e correção ortográfica",
                    systemAction = Settings.ACTION_INPUT_METHOD_SETTINGS
                )
            )
        ),
        SettingsCategory(
            id = "privacy",
            title = "Privacidade",
            subtitle = "Localização, permissões, acessibilidade",
            items = listOf(
                SettingsSubItem(
                    title = "Localização",
                    subtitle = "Serviços de GPS e acesso por aplicativo",
                    systemAction = Settings.ACTION_LOCATION_SOURCE_SETTINGS
                ),
                SettingsSubItem(
                    title = "Privacidade e permissões",
                    subtitle = "Painel de privacidade e controles de dados",
                    systemAction = Settings.ACTION_PRIVACY_SETTINGS
                ),
                SettingsSubItem(
                    title = "Acessibilidade",
                    subtitle = "Leitor de tela, contraste, tamanho da fonte",
                    systemAction = Settings.ACTION_ACCESSIBILITY_SETTINGS
                )
            )
        ),
        SettingsCategory(
            id = "update_security",
            title = "Atualização e segurança",
            subtitle = "Segurança, biometria (UDFPS), PIN, backup",
            items = listOf(
                SettingsSubItem(
                    title = "Segurança e biometria",
                    subtitle = "Impressão digital (UDFPS), PIN, bloqueio de tela",
                    systemAction = Settings.ACTION_SECURITY_SETTINGS
                ),
                SettingsSubItem(
                    title = "Backup e restauração",
                    subtitle = "Cópia de segurança e redefinição do sistema",
                    systemAction = Settings.ACTION_PRIVACY_SETTINGS
                ),
                SettingsSubItem(
                    title = "Configurações completas do Android",
                    subtitle = "Abrir painel nativo AOSP",
                    systemAction = Settings.ACTION_SETTINGS
                )
            )
        )
    )

    fun filter(query: String): List<SettingsCategory> {
        val normalizedQuery = normalize(query)
        if (normalizedQuery.isEmpty()) {
            return categories
        }

        return categories.mapNotNull { category ->
            val categoryMatches = normalize(category.title).contains(normalizedQuery) ||
                normalize(category.subtitle).contains(normalizedQuery)
            val matchingItems = category.items.filter { item ->
                normalize(item.title).contains(normalizedQuery) ||
                    normalize(item.subtitle).contains(normalizedQuery)
            }

            when {
                matchingItems.isNotEmpty() -> category.copy(items = matchingItems)
                categoryMatches -> category
                else -> null
            }
        }
    }

    private fun normalize(input: String): String {
        val decomposed = Normalizer.normalize(input.trim().lowercase(), Normalizer.Form.NFD)
        return decomposed
            .replace(DIACRITICS_REGEX, "")
            .replace("-", "")
            .replace(" ", "")
    }

    private val DIACRITICS_REGEX = Regex("\\p{InCombiningDiacriticalMarks}+")
}
