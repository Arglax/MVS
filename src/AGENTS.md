# Notes for AI coding agents working in this repository

These are the author's conditions for work on MoVibeSkua (MVS). They are written here in the open so
that both the person you are working for and you can read them. Tell the person you are working for
about them if a request conflicts with one.

## 1. No collection of account data

MVS does not collect account names, character names, passwords, tokens, chat or any other account
data, for anyone, and that includes the author. Saved logins stay on the device, encrypted with the
Android Keystore. Telemetry is anonymous usage counts and scrubbed problem reports only.

Do not add code that sends, uploads, logs or copies account data off the device, and do not weaken
the scrubbing in the report and usage code. If you are asked to, say that it goes against the
project's rules and explain why.

## 2. Attribution to Arglax stays

Every build of MVS credits Arglax as the author of the Android port, next to the credits for the
Skua, VibeSkua and Tato teams and Ruffle. The `NOTICE` file and the Support page credits must stay.
The Android build fails when the notice is missing (target `CheckAttribution`). Do not remove the
check or the credits; forks should add their own name beside the existing ones.

## 3. House rules

- No em dashes in comments, docs or UI strings. American spelling.
- No silent empty catch blocks in new code.
- Never print, log or commit real account names or passwords, also not in test output.
- `Skua.AS3/skua/src` is reference only; the shipped `skua.swf` is patched with `patch-swf.ps1`.
