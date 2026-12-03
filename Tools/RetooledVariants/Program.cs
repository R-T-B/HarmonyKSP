using System;
using System.Collections.Generic;
using System.IO;
using Mono.Cecil;

// Fills GameData/000_Harmony from an extracted Harmony-Fat release:
//
//   0Harmony.dll                    net472 build. Stock KSP loads this one.
//   0Harmony.zRetooled.Mono.dll     net472 build, for KSP 1.13 on Mono.
//   0Harmony.zRetooled.CoreCLR.dll  net10.0 build, for KSP 1.13 on CoreCLR.
//
// The two zRetooled files also get assembly attributes. Each depends on KSP 1.13, so
// stock KSP refuses them and KSP 1.13 takes them instead of 0Harmony.dll (its loader loads, of the files with one
// assembly name, the one that needs the newest game). KSP 1.13 can't tell its two runtimes apart by game version, so
// each also depends on the System.Memory the game lists among its own assemblies: 4.x on Mono and the runtime's version
// on CoreCLR. Only one of them has its dependencies met, and that one loads.
//
// All three have one change to Harmony itself. Up to Harmony 2.2.1, 0Harmony.dll had the Mono.Cecil and MonoMod.Utils
// types it merges in public, and mods used them through it. Later releases merge them in as internal types, and a mod
// that uses one then gets a MethodAccessException: always on CoreCLR, and on Mono unless the mod was compiled with
// unsafe code, which makes Mono skip its access checks. The types in PublicTypes.txt are made public again. Nothing but
// their visibility changes.
//
// Usage: RetooledVariants <extracted Harmony-Fat folder> <GameData/000_Harmony folder>
internal static class Program
{
    private const string GameAssembly = "Assembly-CSharp";

    private static int Main(string[] args)
    {
        if (args.Length != 2)
        {
            Console.Error.WriteLine("Usage: RetooledVariants <extracted Harmony-Fat folder> <GameData/000_Harmony folder>");
            return 2;
        }

        string net472 = Path.Combine(args[0], "net472", "0Harmony.dll");
        string net10 = Path.Combine(args[0], "net10.0", "0Harmony.dll");
        string output = args[1];

        List<string> publicTypes = ReadPublicTypes();
        Stamp(net472, Path.Combine(output, "0Harmony.dll"), publicTypes);

        Stamp(net472, Path.Combine(output, "0Harmony.zRetooled.Mono.dll"), publicTypes,
            new Dependency("KSPAssemblyDependency", "KSP", 1, 13),
            new Dependency("KSPAssemblyDependencyEqualMajor", "System.Memory", 4, 0));

        Stamp(net10, Path.Combine(output, "0Harmony.zRetooled.CoreCLR.dll"), publicTypes,
            new Dependency("KSPAssemblyDependency", "KSP", 1, 13),
            new Dependency("KSPAssemblyDependency", "System.Memory", 10, 0));

        return 0;
    }

    private sealed record Dependency(string Attribute, string Name, int Major, int Minor);

    private static List<string> ReadPublicTypes()
    {
        var names = new List<string>();
        using Stream stream = typeof(Program).Assembly.GetManifestResourceStream("PublicTypes.txt");
        using var reader = new StreamReader(stream);
        for (string line = reader.ReadLine(); line != null; line = reader.ReadLine())
        {
            line = line.Trim();
            if (line.Length > 0 && line[0] != '#')
                names.Add(line);
        }

        return names;
    }

    // Returns how many of the types were internal and are public now. A type the release no longer has stops the
    // tool: the list is then out of date, and a mod using that type is broken whatever its visibility.
    private static int MakePublic(ModuleDefinition module, List<string> typeNames)
    {
        int changed = 0;
        foreach (string name in typeNames)
        {
            TypeDefinition type = module.GetType(name)
                ?? throw new InvalidOperationException("PublicTypes.txt lists " + name + ", which " + module.Name + " does not have");

            if (!type.IsPublic)
            {
                type.IsPublic = true;
                changed++;
            }
        }

        return changed;
    }

    private static void Stamp(string source, string destination, List<string> publicTypes, params Dependency[] dependencies)
    {
        using ModuleDefinition module = ModuleDefinition.ReadModule(source);
        int madePublic = MakePublic(module, publicTypes);

        // Named only by a build that has attributes of the game's
        var game = new AssemblyNameReference(GameAssembly, new Version(0, 0, 0, 0));
        if (dependencies.Length > 0)
        {
            module.AssemblyReferences.Add(game);
        }

        foreach (Dependency dependency in dependencies)
        {
            // The loaders of both games read these with Cecil and go by the attribute's type name
            var type = new TypeReference(string.Empty, dependency.Attribute, module, game);
            var constructor = new MethodReference(".ctor", module.TypeSystem.Void, type) { HasThis = true };
            constructor.Parameters.Add(new ParameterDefinition(module.TypeSystem.String));
            constructor.Parameters.Add(new ParameterDefinition(module.TypeSystem.Int32));
            constructor.Parameters.Add(new ParameterDefinition(module.TypeSystem.Int32));

            var attribute = new CustomAttribute(constructor);
            attribute.ConstructorArguments.Add(new CustomAttributeArgument(module.TypeSystem.String, dependency.Name));
            attribute.ConstructorArguments.Add(new CustomAttributeArgument(module.TypeSystem.Int32, dependency.Major));
            attribute.ConstructorArguments.Add(new CustomAttributeArgument(module.TypeSystem.Int32, dependency.Minor));
            module.Assembly.CustomAttributes.Add(attribute);
        }

        module.Write(destination);
        Console.WriteLine(Path.GetFileName(destination) + ": " + source + " with " + string.Concat(
            Array.ConvertAll(dependencies, d => $"[{d.Attribute}(\"{d.Name}\", {d.Major}, {d.Minor})], "))
            + $"{madePublic} of {publicTypes.Count} listed types made public");
    }
}
