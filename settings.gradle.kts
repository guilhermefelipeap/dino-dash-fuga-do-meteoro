pluginManagement {
    repositories {
        google {
            content {
                includeGroupByRegex("com\\.android.*")
                includeGroupByRegex("com\\.google.*")
                includeGroupByRegex("androidx.*")
            }
        }
        mavenCentral()
        gradlePluginPortal()
    }
}
dependencyResolutionManagement {
    repositoriesMode.set(RepositoriesMode.FAIL_ON_PROJECT_REPOS)
    repositories {
        google()
        mavenCentral()
    }
}

rootProject.name = "WindowsPhoneLauncher"
include(":app")
include(":apps:core-ui")
include(":apps:w10m-launcher")
include(":apps:w10m-settings")
include(":apps:w10m-phone-people")
include(":apps:w10m-messages")
include(":apps:w10m-clock-weather")
include(":apps:w10m-calculator")
include(":apps:w10m-files")
include(":apps:w10m-photos")
