# HarmonyKSP

Redistribution of the Harmony V2 modding library (currently 2.4.3) for Kerbal Space Program 1.8 to 1.12, and for KSP 1.13 on Mono and on CoreCLR

Available at : https://github.com/KSPModdingLibs/HarmonyKSP

Original distribution : https://github.com/pardeike/Harmony

Licence : MIT

### KSP PLAYERS :
This is a library used by other KSP mods. It doesn't provide any functionality in-game, but is required by some mods.

To install it, download the zip from the [GitHub releases](https://github.com/KSPModdingLibs/HarmonyKSP/releases) and extract the `000_Harmony` folder into your 
`GameData` folder.

![CKAN](https://raw.githubusercontent.com/KSP-CKAN/CKAN/master/assets/ckan-indexed.svg)\
HarmonyKSP is indexed on [CKAN](https://github.com/KSP-CKAN/CKAN), so you shouldn't need to do a manual install if you are a CKAN user.

### KSP MODDERS :
If you are using Harmony, or planning to use Harmony for your KSP modding needs, please redirect your players to this community maintained version instead of bundling the original to avoid version conflicts.

Alternatively, you can also re-bundle the `GameData\000_Harmony` folder in your mod distribution, but be sure to always bundle the latest version.

That distribution is also available on [CKAN](https://github.com/KSP-CKAN/NetKAN/blob/master/NetKAN/Harmony2.netkan) under the `Harmony2` identifer, use the following `depends` in your `*.netkan` metadata file to add the dependency :
```
"depends": [ { "name": "Harmony2" } ],
```
Or ask (nicely) the CKAN people to sort it for you : [CKAN Discord](https://discord.gg/Mb4nXQD) 

### WHAT IS IN `000_Harmony` :
No single Harmony build runs everywhere: the .Net 4.7.2 build fails on CoreCLR, and the .Net 10 build doesn't load on Mono. The folder therefore holds one build per runtime, and the game's own loader picks between them. Nothing has to be configured, and every file must stay.

| File | What it is | Loaded by |
| --- | --- | --- |
| `0Harmony.dll` | Harmony's `net472` build, unchanged | KSP 1.8 to 1.12 |
| `0Harmony.zRetooled.Mono.dll` | The same `net472` build | KSP 1.13 on Mono |
| `0Harmony.zRetooled.CoreCLR.dll` | Harmony's `net10.0` build, with the `Mono.Cecil` and `MonoMod.Utils` types public (see below) | KSP 1.13 on CoreCLR |
| `HarmonyKSP.zRetooled.dll` | No code; holds the name `0Harmony` for `KSPAssemblyDependency` | KSP 1.13 |
| `HarmonyInstallChecker.dll` | Warns about duplicate or misplaced Harmony installs | all |

All builds come from the `Harmony-Fat` zip of the [Harmony release](https://github.com/pardeike/Harmony/releases), which has Harmony's own dependencies merged in.

The three `zRetooled` files depend on KSP 1.13 through `KSPAssemblyDependency`, so older versions of KSP leave them alone and log that as warnings (`has not met dependency 'KSP' V1.13.0`). KSP 1.13 loads them instead of `0Harmony.dll`, and tells its two runtimes apart by the version of `System.Memory` it ships: 4.x on Mono, 10.x on CoreCLR. In every game exactly one assembly named `0Harmony` is loaded, and both of these keep working in a mod:
```
[assembly: KSPAssemblyDependency("0Harmony", 0, 0)]
[assembly: KSPAssemblyDependency("HarmonyKSP", 1, 0)]
```

### MONO.CECIL AND MONOMOD TYPES :
Up to Harmony 2.2.1, `0Harmony.dll` had the `Mono.Cecil` and `MonoMod.Utils` types it merges in public, and some mods use them through it. Harmony 2.4.3 merges them in as internal types. Mono doesn't check that, so those mods still work in KSP 1.8 to 1.12 and in KSP 1.13 on Mono. CoreCLR does check it and throws `MethodAccessException`, so `0Harmony.zRetooled.CoreCLR.dll` has the types that were public in 2.2.1 made public again. That is the only change to Harmony's code in this distribution.

New mods shouldn't rely on this: reference `Mono.Cecil` itself, which both games ship.

### UPDATING HARMONY :
1. Extract the `Harmony-Fat` zip of the new release.
2. Run `dotnet run --project Tools/RetooledVariants -- <extracted folder> GameData/000_Harmony`. It copies the `net472` build and writes the two `zRetooled` builds, which are the release's binaries with the `KSPAssemblyDependency` attributes added. In the CoreCLR build it also makes the types listed in `Tools/RetooledVariants/PublicTypes.txt` public (see above), and it stops if the new release no longer has one of them.
3. Set the new version in `Harmony.version`, `HarmonyInstallChecker/Properties/AssemblyInfo.cs` and `HarmonyKSP.zRetooled` (the csproj and the `KSPAssemblyVariant` in `NameHolder.cs`), then build the solution against a KSP 1.12 install (`KSPDevPath.xml`).
