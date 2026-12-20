# HOLLOW LIVING architecture

The runtime is composed by LivingExperience on the apartment root. The editor creates the XR rig and scene through BuildQuest.

- Living and Builder own the apartment plan, generated geometry and structure editing.
- Furniture owns catalog definitions, placement and preview objects. Catalog entries may reference custom prefabs.
- VR owns tracked poses and locomotion. Input uses Unity Input System and OpenXR.
- Avatar and Simulation own one replaceable procedural companion and bounded activity selection.
- AI/Providers owns provider contracts and adapters. ConversationController handles commands and short session history.
- AI/Memory stores explicit user-approved memories independently of the apartment and avatar.
- Voice handles push-to-talk capture, transcription requests and Android text-to-speech.
- SaveSystem stores separate JSON documents under Unity persistent data.
- UI provides world-space menus and a controller-operated text keyboard.

The optional Python adapter is outside Assets and is never included in the APK.