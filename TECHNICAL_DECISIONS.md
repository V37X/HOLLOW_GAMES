# Technical decisions

- Unity 6, URP, OpenXR and XRI are the baseline. The OpenXR Meta Quest feature is enabled by the editor build script when available.
- Apartment geometry and starter furniture are generated from serializable data. This makes editing and saving independent of scene assets.
- One procedural avatar provides a replaceable animation boundary. It does not provide AAA art or skeletal facial animation.
- Character movement uses a CharacterController and bounded goals. Complex navigation and obstacle routing remain future work.
- The local dialogue provider is deterministic and works offline. Remote providers use an HTTPS adapter and require explicit consent. Secrets stay on the server.
- Microphone capture is push-to-talk and is only available after consent and device permission. No audio is stored by the client after encoding.
- Memory is disabled by default. Saved memories can be viewed, edited and deleted. Memory files do not retain a previous-version backup.
- Quest performance and actual SDK compatibility must be validated in the Editor and on device.