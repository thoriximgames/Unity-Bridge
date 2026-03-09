---
name: unity-bridge
description: The "Oracle Bridge" for high-performance Unity Editor interaction. Mandatory for all MMO-Client tasks requiring compilation, domain reload, or data audits.
---

# Unity Bridge (The Oracle Bridge)

The Unity Bridge enables Gemini CLI to interact with a running Unity Editor session using a high-performance .exe toolchain and mandatory "Iron Law" verification loops.

## The Iron Law: Focus-Wait-Check (FWC)
**"Code is not real until it passes the Oracle."** 
After EVERY code modification in the Unity project, you MUST execute this loop:

1. **Focus:** Run `.gemini/bin/FocusUnity.exe` to bring Unity to the foreground.
2. **Wait:** `Start-Sleep -Seconds 20` to allow for domain reload.
3. **Check (Oracle):** Run `.gemini/bin/AnalyzeLog.exe` or `check_compilation.ps1` to verify compilation state.
4. **Audit (Inspector):** If data parity is involved, run `audit_usage.ps1` to ensure references are intact.

## Core Toolchain
Located in `.gemini/bin/`:
- **AnalyzeLog.exe**: Ground truth status (Compiling, Error, Ready).
- **FocusUnity.exe**: Safe focus using Windows messages.
- **BridgeClient.exe**: Command dispatcher for in-editor actions.

## Operational Workflows

### 1. Verification (Oracle Pass)
Before declaring a task done:
```powershell
.gemini/bin/AnalyzeLog.exe
```
- If **Status: Error**: You MUST fix the C# errors before proceeding.

### 2. Inspector Audits (Data Parity)
Used to ensure the Unity Scene/Prefabs match the Server's authoritative rules:
- **Find GUID:** `powershell -File .gemini/skills/unity-bridge/scripts/find_guid.ps1 -ScriptName "MyScript.cs"`
- **Audit Usage:** `powershell -File .gemini/skills/unity-bridge/scripts/audit_usage.ps1 -Guid "GUID"`

### 3. Editor Commands
Use `BridgeClient.exe <command> [json]` for:
- `assets.refresh`: Force re-import/recompile.
- `app.play`: Toggle Play Mode.
- `scene.open`: Load a specific world scene.

## Troubleshooting
- **Stale State:** If `AnalyzeLog` reports fixed errors, run `assets.refresh`.
- **Modal Block:** If Unity times out, a modal dialog (Crash/Import) is likely blocking the main thread.
