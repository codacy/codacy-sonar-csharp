using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

namespace CodacyCSharp.Analyzer.Runner
{
    public static class CompilationHelper
    {
        // Reference the whole runtime framework (not only System.Private.CoreLib),
        // so types like System.Net.HttpStatusCode resolve and rules relying on
        // the semantic model (e.g. S1128) don't report false positives.
        private static readonly IReadOnlyList<MetadataReference> frameworkMetadataReferences =
            GetFrameworkMetadataReferences();

        private static IReadOnlyList<MetadataReference> GetFrameworkMetadataReferences()
        {
            var trustedAssemblies = AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") as string;
            var paths = string.IsNullOrEmpty(trustedAssemblies)
                ? new[] { typeof(object).Assembly.Location }
                : trustedAssemblies.Split(Path.PathSeparator);

            var frameworkDirectory = Path.GetDirectoryName(typeof(object).Assembly.Location);

            return paths
                // keep only framework assemblies, not the analyzer's own dependencies
                .Where(path => Path.GetDirectoryName(path) == frameworkDirectory)
                .Select(path => (MetadataReference)MetadataReference.CreateFromFile(path))
                .ToList();
        }

        // The same assembly name, references and options for every file. Compilations derived from it
        // with AddSyntaxTrees reuse its bound references.
        public static Compilation CreateBaseCompilation() =>
            CSharpCompilation.Create(
                "srcassembly.dll",
                references: frameworkMetadataReferences,
                options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        public static SyntaxTree ParseFile(string filePath)
        {
            using (var fileStream = File.Open(filePath, FileMode.Open, FileAccess.Read))
            {
                return CSharpSyntaxTree.ParseText(SourceText.From(fileStream), CSharpParseOptions.Default, filePath);
            }
        }
    }
}
