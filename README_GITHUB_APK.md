# HOLLOW LIVING — GitHub APK build

This Unity project includes a GitHub Actions workflow that builds an Android APK for Meta Quest.

## Unity editor version

Unity 6000.7.0f1

## Publish to GitHub

1. Extract the project ZIP into a folder.
2. In GitHub Desktop choose File > Add Local Repository and select the extracted project folder. If it is not a repository yet, choose the option to create one there.
3. Publish the repository. Private visibility is a suitable default.
4. In the repository on GitHub open Settings > Secrets and variables > Actions and add UNITY_LICENSE, UNITY_EMAIL, and UNITY_PASSWORD. Keep these values private. UNITY_LICENSE is the contents of a valid Unity license file for your Unity account.
5. Push to the main branch. GitHub Actions starts the workflow automatically. It can also be started from the repository's Actions tab using Build Meta Quest APK > Run workflow.
6. When the run finishes, open it and download the artifact named HOLLOW_LIVING_Quest3S_APK. It contains HOLLOW_LIVING_Quest3S.apk.

The workflow uses the project's Assets/Editor/BuildQuest.cs build method. The Unity build step needs a valid Unity license and access to the packages in Packages/manifest.json. If license activation fails, the Actions log will identify that step.

The APK is currently unsigned for public store distribution. Installing for personal testing may work, while store release requires a stable signing keystore managed privately through GitHub secrets and configured for Android signing.

Do not upload Unity license data, passwords, signing keys, or service API keys to the repository. GitHub Actions stores the built APK as a downloadable artifact for 14 days.
