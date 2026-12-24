# Contributing to WindowShelf

## Report a bug

Please include your Windows version, display resolutions and scaling, the app you tried to dock, and steps that reproduce the problem. Describe what happened and what you expected. Remove private window titles, URLs and account details from screenshots.

## Submit a change

1. Fork the repository and create a branch for one change.
2. Follow the [build instructions](README.md#build-and-test) on Windows. Run the smoke test from an interactive desktop.
3. Dock a disposable window, switch tabs, change edges, pause, resume and release. Confirm the original desktop area returns on exit.
4. For toolbar changes, check both narrow and wide layouts and include the display scale in your pull request.

Keep the embedded interface separate from website content. Only the bundled interface should send commands to the Windows host. Do not commit browser profiles, settings, credentials or build outputs.
