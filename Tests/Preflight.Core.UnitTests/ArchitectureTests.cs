using System.Runtime.CompilerServices;
using System.Xml.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Preflight.Core.UnitTests;

[TestClass]
public sealed class ArchitectureTests
{
    [TestMethod]
    public void ProductionProjectsRespectServiceBoundaries()
    {
        var root = FindSolution();
        Assert.IsNotNull(root, "The source test needs the Preflight solution.");

        var solution = XDocument.Load(Path.Combine(root.FullName, "Preflight.slnx"));
        foreach (var project in solution.Descendants("Project"))
        {
            var relative = (string)project.Attribute("Path")!;
            if (relative.StartsWith("Tests/", StringComparison.Ordinal)) continue;
            var name = Path.GetFileNameWithoutExtension(relative);
            var document = XDocument.Load(Path.Combine(root.FullName, relative));
            var references = document.Descendants("ProjectReference")
                .Select(element => Path.GetFileNameWithoutExtension((string)element.Attribute("Include")!));
            foreach (var reference in references)
                Assert.IsTrue(Allowed(name, reference), $"{name} references {reference}.");
            if (name.StartsWith("Preflight.Core.", StringComparison.Ordinal))
                Assert.IsFalse(document.Descendants("PackageReference").Any(package =>
                    ((string?)package.Attribute("Include")) is "Spectre.Console" or "System.CommandLine"), $"{name} references a CLI package.");
        }
    }

    private static DirectoryInfo? FindSolution([CallerFilePath] string sourceFile = "")
    {
        foreach (var start in new[] { Path.GetDirectoryName(sourceFile), AppContext.BaseDirectory })
        {
            if (string.IsNullOrEmpty(start)) continue;
            for (var directory = new DirectoryInfo(start); directory != null; directory = directory.Parent)
                if (File.Exists(Path.Combine(directory.FullName, "Preflight.slnx"))) return directory;
        }
        return null;
    }

    private static bool Allowed(string project, string reference)
    {
        if (reference == "Preflight.Core.Contracts") return true;
        if (project == "Preflight.Cli")
            return reference == "Preflight.Core.Composition"
                || (reference.StartsWith("Preflight.Core.", StringComparison.Ordinal) && reference.EndsWith(".Interface", StringComparison.Ordinal));
        if (project == "Preflight.Core.Composition")
            return reference.StartsWith("Preflight.Core.", StringComparison.Ordinal);
        if (!reference.EndsWith(".Interface", StringComparison.Ordinal)) return false;
        if (project.StartsWith("Preflight.Core.Manager.", StringComparison.Ordinal))
            return reference.StartsWith("Preflight.Core.", StringComparison.Ordinal);
        if (project.StartsWith("Preflight.Core.Engine.", StringComparison.Ordinal))
            return reference.StartsWith("Preflight.Core.Access.", StringComparison.Ordinal) || reference == "Preflight.Core.Engine.Execution.Interface";
        if (project.EndsWith(".Service", StringComparison.Ordinal))
            return reference == Path.ChangeExtension(project, "Interface");
        return reference.StartsWith("Preflight.Core.Access.", StringComparison.Ordinal);
    }
}
