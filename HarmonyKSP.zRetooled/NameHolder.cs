using System;

// KSP 1.13 loads Harmony from one of two files, 0Harmony.zRetooled.Mono.dll or 0Harmony.zRetooled.CoreCLR.dll, and
// neither is called "0Harmony" there. Mods name Harmony in [KSPAssemblyDependency("0Harmony", 0, 0)], so this assembly
// takes that name in KSP 1.13. It has no code.
//
// The two files can't take the name themselves: the one for the other runtime is listed with unmet dependencies, and
// a mod whose dependency found that one would be dropped with it.
//
// Stock KSP refuses this file for its dependency on KSP 1.13, and there 0Harmony.dll has the name.
[assembly: KSPAssemblyVariant("0Harmony", 2, 4, 3)]
[assembly: KSPAssemblyDependency("KSP", 1, 13, 0)]

// The game's loader reads these attributes from the file and goes by their type names, so the assembly declares its
// own and needs no reference to the game.
[AttributeUsage(AttributeTargets.Assembly)]
internal sealed class KSPAssemblyVariant : Attribute
{
    public KSPAssemblyVariant(string name, int versionMajor, int versionMinor, int versionRevision)
    {
    }
}

[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
internal sealed class KSPAssemblyDependency : Attribute
{
    public KSPAssemblyDependency(string name, int versionMajor, int versionMinor, int versionRevision)
    {
    }
}
