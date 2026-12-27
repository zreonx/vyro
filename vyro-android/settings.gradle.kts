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

rootProject.name = "vyro-android"

include(":app")
include(":core:common")
include(":core:model")
include(":core:designsystem")
include(":core:network")
include(":core:database")
include(":core:datastore")
include(":core:navigation")
include(":core:player")
include(":feature:home")
include(":feature:explore")
include(":feature:shorts")
include(":feature:subscriptions")
include(":feature:library")
include(":feature:search")
include(":feature:settings")
include(":feature:authentication")
include(":feature:watch")
include(":feature:channel")
include(":feature:upload")
include(":feature:notifications")
include(":feature:profile")
