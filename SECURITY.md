# Security Policy

## Protecting local data

MeshCo3D stores its browser profile and application data locally under %LOCALAPPDATA%\MeshCo3D\. Depending on usage, this data can include cookies, browsing history, local website storage, saved settings, rig data and logs.

Do not share the profile directory or upload it to source control. Never post cookies, passwords, access tokens, API keys, authorization headers, private URLs or personal files in public issues.

## Logs

The logging code applies best-effort redaction to common credential patterns and sanitizes URL query strings. Logs can still contain diagnostic metadata and should be reviewed before sharing.

## Browser and network behavior

MeshCo3D uses Microsoft Edge WebView2 to load websites. Sites visited through the application receive the normal requests and data associated with those visits. Only visit sites you trust and review permissions before granting them.

## Reporting a vulnerability

Please use GitHub's private vulnerability reporting feature for this repository when it is available. Do not disclose exploitable details or sensitive user data in a public issue. If private reporting is unavailable, contact the repository maintainer through GitHub before publishing technical details.