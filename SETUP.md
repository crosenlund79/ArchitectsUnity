# Workstation setup (Windows 11)

Verified 2026-12-14 on Windows 11, NVIDIA RTX 2000 Ada.

## Tools

| Tool | Verified | Install |
| --- | --- | --- |
| Git for Windows + LFS | LFS 3.8.1 | `winget install Git.Git` |
| GitHub CLI | | `winget install GitHub.cli`, then `gh auth login` |
| Unity Hub + CLI | CLI 1.3.0 | `winget install Unity.UnityHub Unity.CLI`, then `unity auth login` |
| Unity Editor | 6000.7.0f1 | `unity install 6000.7.0f1 -m windows-il2cpp visualstudio` |
| Claude Code plugin | | `unity setup claude --yes` |

Mono builds work with the Editor alone. IL2CPP also needs the Visual Studio C++ workload (`.vsconfig`).

## Clone

```powershell
git lfs install
gh repo clone crosenlund79/ArchitectsUnity C:\git-repositories\ArchitectsUnity
cd C:\git-repositories\ArchitectsUnity
```

Smart merge for scenes and prefabs (per clone; `.gitattributes` already routes YAML assets to it):

```powershell
git config merge.unityyamlmerge.name "Unity SmartMerge"
git config merge.unityyamlmerge.driver "'C:/Program Files/Unity/Hub/Editor/6000.7.0f1/Editor/Data/Tools/UnityYAMLMerge.exe' merge -p %O %B %A %A"
git config merge.unityyamlmerge.recursive binary
```

## Open and verify

```powershell
unity open .
unity status --until-ready --project-path .
unity command --project-path . editor set_auto_tick --enabled true
unity command --project-path . console status
```

`com.unity.pipeline` is in the manifest, so the CLI connects without further installation. The build command is in `CLAUDE.md`.

## Pinned settings

Force Text, Visible Meta Files, Run In Background, Linear colour, D3D12 then D3D11, Mono for Standalone (consider IL2CPP for release). Auto Refresh is a per-user Editor preference and is on by default.
