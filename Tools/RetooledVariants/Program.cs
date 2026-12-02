using System;
using System.IO;
using Mono.Cecil;

// Fills GameData/000_Harmony from an extracted Harmony-Fat release:
//
//   0Harmony.dll                    net472 build, unchanged. Stock KSP loads this one.
//   0Harmony.zRetooled.Mono.dll     net472 build, for KSP 1.13 on Mono.
//   0Harmony.zRetooled.CoreCLR.dll  net10.0 build, for KSP 1.13 on CoreCLR.
//
// The two zRetooled files are the release's own binaries with assembly attributes added, and nothing else changed.
// Each depends on KSP 1.13, so stock KSP refuses them and KSP 1.13 takes them instead of 0Harmony.dll (its loader
// loads, of the files with one assembly name, the one that needs the newest game). KSP 1.13 can't tell its two runtimes
// apart by game version, so each also depends on the System.Memory the game lists among its own assemblies: 4.x on
// Mono and the runtime's version on CoreCLR. Only one of them has its dependencies met, and that one loads.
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

        File.Copy(net472, Path.Combine(output, "0Harmony.dll"), overwrite: true);
        Console.WriteLine("0Harmony.dll: copied from " + net472);

        Stamp(net472, Path.Combine(output, "0Harmony.zRetooled.Mono.dll"),
            new Dependency("KSPAssemblyDependency", "KSP", 1, 13),
            new Dependency("KSPAssemblyDependencyEqualMajor", "System.Memory", 4, 0));

        Stamp(net10, Path.Combine(output, "0Harmony.zRetooled.CoreCLR.dll"),
            new Dependency("KSPAssemblyDependency", "KSP", 1, 13),
            new Dependency("KSPAssemblyDependency", "System.Memory", 10, 0));

        return 0;
    }

    private sealed record Dependency(string Attribute, string Name, int Major, int Minor);

    private static void Stamp(string source, string destination, params Dependency[] dependencies)
    {
        using ModuleDefinition module = ModuleDefinition.ReadModule(source);
        var game = new AssemblyNameReference(GameAssembly, new Version(0, 0, 0, 0));
        module.AssemblyReferences.Add(game);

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
        Console.WriteLine(Path.GetFileName(destination) + ": " + source + " with " + string.Join(", ",
            Array.ConvertAll(dependencies, d => $"[{d.Attribute}(\"{d.Name}\", {d.Major}, {d.Minor})]")));
    }
}
