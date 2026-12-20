# HOLLOW LIVING — GitHub APK build

This Unity project includes a GitHub Actions workflow that builds an Android APK for Meta Quest.

## Unity editor version

Unity 6000.7.0f1

## Build on GitHub Actions

1. In the repository on GitHub open Settings > Secrets and variables > Actions and add UNITY_LICENSE, UNITY_EMAIL, and UNITY_PASSWORD. Keep these values private. UNITY_LICENSE is the contents of a valid Unity license file for your Unity account.
2. Push to the main branch to start a build, or run Build Meta Quest APK manually from the Actions tab. New runs cancel older runs for the same branch.
3. Manual runs offer a `boot_scene` choice. Use `lightweight` to build a minimal OpenXR camera scene with the boot overlay, or `full` to build the full HOLLOW LIVING scene.
4. Download the artifact named HOLLOW_LIVING_Quest3S_APK. It contains the directly named APK `HOLLOW_LIVING_Quest3S.apk`.

The workflow uses the project's Assets/Editor/BuildQuest.cs build method. The Unity build step needs a valid Unity license and access to the packages in Packages/manifest.json. If license activation fails, the Actions log will identify that step.

The workflow restores cached Unity `Library`, `Packages`, and Gradle data. Android is configured for OpenXR with Meta Quest support, Vulkan only, Linear color space, and Low managed stripping. `ProjectSettings` and XR configuration files are not ignored; generated XR loader assets are created and saved by the build method.

The boot overlay is attached to the headset camera and displays the current startup step plus the latest 12 Unity log messages. It appears after the app scene and XR camera start; it cannot replace the native Unity splash if startup stops before scene initialization. Backend requests are not made during startup; connection tests and remote replies begin only after user interaction.

The APK is currently unsigned for public store distribution. Installing for personal testing may work, while store release requires a stable signing keystore managed privately through GitHub secrets and configured for Android signing.

Do not upload Unity license data, passwords, signing keys, or service API keys to the repository. GitHub Actions stores the built APK as a downloadable artifact for 14 days.
