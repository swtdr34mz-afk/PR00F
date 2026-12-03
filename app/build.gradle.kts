plugins {
    id("com.android.application")
    id("org.jetbrains.kotlin.android")
}

android {
    namespace = "audio.swtd.pr00f"
    compileSdk = 35
    defaultConfig {
        applicationId = "audio.swtd.pr00f"
        minSdk = 26
        targetSdk = 35
        versionCode = (System.getenv("VERSION_CODE") ?: "1").toInt()
        versionName = rootProject.file("VERSION").readText().trim()
    }
    // Fester Schlüssel, damit neue Versionen sich über alte installieren lassen
    signingConfigs {
        create("shared") {
            storeFile = file("pr00f.keystore")
            storePassword = "android"
            keyAlias = "pr00f"
            keyPassword = "android"
        }
    }
    buildTypes {
        getByName("release") {
            isMinifyEnabled = false
            signingConfig = signingConfigs.getByName("shared")
        }
        getByName("debug") { signingConfig = signingConfigs.getByName("shared") }
    }
    compileOptions {
        sourceCompatibility = JavaVersion.VERSION_17
        targetCompatibility = JavaVersion.VERSION_17
    }
    kotlinOptions { jvmTarget = "17" }
}
