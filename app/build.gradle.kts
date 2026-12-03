plugins {
    id("com.android.application")
    id("org.jetbrains.kotlin.android")
}

android {
    namespace = "audio.swtd.pfl1cht"
    compileSdk = 35
    defaultConfig {
        applicationId = "audio.swtd.pfl1cht"
        minSdk = 26
        targetSdk = 35
        versionCode = (System.getenv("VERSION_CODE") ?: "1").toInt()
        versionName = rootProject.file("VERSION").readText().trim()
    }
    // Fester Schlüssel, damit neue Versionen sich über alte installieren lassen
    signingConfigs {
        create("shared") {
            storeFile = file("pfl1cht.keystore")
            storePassword = "android"
            keyAlias = "pfl1cht"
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
