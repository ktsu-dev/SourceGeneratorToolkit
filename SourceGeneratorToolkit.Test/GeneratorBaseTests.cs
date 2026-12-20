// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.SourceGeneratorToolkit.Test;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;
using ktsu.SourceGeneratorToolkit.Testing;

[TestClass]
public sealed class GeneratorBaseTests
{
	private static string MetadataDirectory => Path.Combine(AppContext.BaseDirectory, "Metadata");

	private static GeneratorHarness Harness => new(MetadataDirectory);

	[TestMethod]
	public void GeneratesFromTheDeclaredMetadataFile()
	{
		GeneratorRunResult result = Harness.Run(new ThingsGenerator());

		Assert.AreEqual(0, result.Diagnostics.Length);
		Assert.AreEqual(1, result.GeneratedSources.Length);

		string source = result.GeneratedSources[0].SourceText.ToString();
		StringAssert.Contains(source, "class Alpha");
		StringAssert.Contains(source, "class Beta");
	}

	[TestMethod]
	[DataRow("""{ "thigns": [ { "name": "Alpha" } ] }""", "thigns")]
	[DataRow("""{ "things": [ { "name": "Alpha", "knid": "first" } ] }""", "knid")]
	public void AnUnknownMetadataKeyIsReportedByName(string contents, string key)
	{
		// Skipped, a misspelled key leaves its property at the default, and the generator emits
		// nothing for it without saying why.
		GeneratorRunResult result = Harness.Run(
			new ThingsGenerator(),
			new Dictionary<string, string> { ["things.json"] = contents });

		Assert.AreEqual(1, result.Diagnostics.Length);
		Assert.AreEqual(TestDiagnostics.MetadataParseFailed.Id, result.Diagnostics[0].Id);
		StringAssert.Contains(result.Diagnostics[0].GetMessage(), key);
	}

	[TestMethod]
	[DataRow("""{ "things": [ { "name": "Alpha" } ], "things": [] }""")]
	[DataRow("""{ "things": [ { "name": "Alpha", "name": "Beta" } ] }""")]
	public void ADuplicatedMetadataKeyIsReported(string contents)
	{
		// Allowed, the last occurrence wins, so a repeated key silently replaces the first one.
		GeneratorRunResult result = Harness.Run(
			new ThingsGenerator(),
			new Dictionary<string, string> { ["things.json"] = contents });

		Assert.AreEqual(1, result.Diagnostics.Length);
		Assert.AreEqual(TestDiagnostics.MetadataParseFailed.Id, result.Diagnostics[0].Id);
	}

	[TestMethod]
	public void ASchemaKeyIsAcceptedInMetadata()
	{
		GeneratorRunResult result = Harness.Run(
			new ThingsGenerator(),
			new Dictionary<string, string>
			{
				["things.json"] = """{ "$schema": "./things.schema.json", "things": [ { "name": "Alpha" } ] }""",
			});

		Assert.AreEqual(0, result.Diagnostics.Length, result.Diagnostics.FirstOrDefault()?.GetMessage());
		StringAssert.Contains(result.GeneratedSources[0].SourceText.ToString(), "class Alpha");
	}

	[TestMethod]
	public void AModelThatSkipsUnmappedMembersStillAcceptsUnknownKeys()
	{
		GeneratorRunResult result = Harness.Run(
			new LenientThingsGenerator(),
			new Dictionary<string, string> { ["things.json"] = """{ "notes": "kept by hand", "things": [ { "name": "Alpha" } ] }""" });

		Assert.AreEqual(0, result.Diagnostics.Length, result.Diagnostics.FirstOrDefault()?.GetMessage());
		StringAssert.Contains(result.GeneratedSources[0].SourceText.ToString(), "class Alpha");
	}

	[TestMethod]
	public void MultiFileGeneratorReceivesEveryFileItDeclared()
	{
		GeneratorRunResult result = Harness.Run(new PairGenerator());

		Assert.AreEqual(0, result.Diagnostics.Length);
		StringAssert.Contains(result.GeneratedSources[0].SourceText.ToString(), "2 things, 1 others");
	}

	[TestMethod]
	public void AMissingMetadataFileIsReportedRatherThanSilentlyProducingNothing()
	{
		GeneratorRunResult result = Harness.Run(new AbsentFileGenerator());

		Assert.AreEqual(0, result.GeneratedSources.Length);
		Assert.AreEqual(1, result.Diagnostics.Length);
		Assert.AreEqual(TestDiagnostics.MetadataFileMissing.Id, result.Diagnostics[0].Id);
		StringAssert.Contains(result.Diagnostics[0].GetMessage(), "nowhere.json");
	}

	[TestMethod]
	public void AMultiFileGeneratorReportsEachFileThatIsAbsent()
	{
		GeneratorRunResult result = Harness.RunWithOnly(new PairGenerator(), "things.json");

		Assert.AreEqual(1, result.Diagnostics.Length);
		Assert.AreEqual(TestDiagnostics.MetadataFileMissing.Id, result.Diagnostics[0].Id);
		StringAssert.Contains(result.Diagnostics[0].GetMessage(), "others.json");
	}

	private const string OldThings = """{ "things": [ { "name": "Old" } ] }""";

	private const string NewThings = """{ "things": [ { "name": "New" } ] }""";

	private static GeneratorDriverRunResult DriveWithTexts(params (string Path, string Text)[] files)
	{
		GeneratorDriver driver = CSharpGeneratorDriver.Create(
			[new ThingsGenerator().AsSourceGenerator()],
			[.. files.Select(file => (AdditionalText)new PathedText(file.Path, file.Text))]);

		return driver.RunGenerators(CSharpCompilation.Create("Duplicates")).GetRunResult();
	}

	[TestMethod]
	public void SameNamedMetadataFilesWithDifferentContentsAreReportedWithBothPaths()
	{
		GeneratorDriverRunResult result = DriveWithTexts(
			("/a/Legacy/things.json", OldThings),
			("/a/Metadata/things.json", NewThings));

		Assert.AreEqual(1, result.Diagnostics.Length);
		Assert.AreEqual(TestDiagnostics.MetadataParseFailed.Id, result.Diagnostics[0].Id);
		string message = result.Diagnostics[0].GetMessage();
		StringAssert.Contains(message, "/a/Legacy/things.json");
		StringAssert.Contains(message, "/a/Metadata/things.json");
		Assert.AreEqual(0, result.GeneratedTrees.Length);
	}

	[TestMethod]
	public void SameNamedMetadataFilesWithIdenticalContentsAreNotReported()
	{
		GeneratorDriverRunResult result = DriveWithTexts(
			("/a/Legacy/things.json", NewThings),
			("/a/Metadata/things.json", NewThings));

		Assert.AreEqual(0, result.Diagnostics.Length);
		Assert.AreEqual(1, result.GeneratedTrees.Length);
		StringAssert.Contains(result.GeneratedTrees[0].ToString(), "class New");
	}

	[TestMethod]
	public void AnEmptyDuplicateOfAMetadataFileIsNotAConflict()
	{
		GeneratorDriverRunResult result = DriveWithTexts(
			("/a/Legacy/things.json", string.Empty),
			("/a/Metadata/things.json", NewThings));

		Assert.AreEqual(0, result.Diagnostics.Length);
		StringAssert.Contains(result.GeneratedTrees[0].ToString(), "class New");
	}

	private sealed class PathedText(string path, string text) : AdditionalText
	{
		public override string Path { get; } = path;

		public override SourceText GetText(System.Threading.CancellationToken cancellationToken = default) => SourceText.From(text);
	}

	[TestMethod]
	public void AHandWrittenMetadataFileWithCommentsAndTrailingCommasParses()
	{
		const string text = """
			{
			  // The things this compilation declares.
			  "things": [
			    { "name": "Alpha", "kind": "first", },
			    /* Beta comes second. */
			    { "name": "Beta", "kind": "second" },
			  ],
			}
			""";

		GeneratorRunResult result = Harness.Run(
			new ThingsGenerator(),
			new Dictionary<string, string> { ["things.json"] = text });

		Assert.AreEqual(0, result.Diagnostics.Length, string.Join("; ", result.Diagnostics));
		string source = result.GeneratedSources.Single().SourceText.ToString();
		StringAssert.Contains(source, "class Alpha");
		StringAssert.Contains(source, "class Beta");
	}

	[TestMethod]
	public void AGeneratorCanOverrideTheMetadataSerializerOptions()
	{
		GeneratorRunResult result = Harness.Run(
			new EnumByNameGenerator(),
			new Dictionary<string, string> { ["things.json"] = """{ "things": [ { "name": "Alpha", "kind": "Second" } ] }""" });

		Assert.AreEqual(0, result.Diagnostics.Length, string.Join("; ", result.Diagnostics));
		StringAssert.Contains(result.GeneratedSources.Single().SourceText.ToString(), "// Alpha: Second");
	}

	[TestMethod]
	public void TheDefaultMetadataSerializerOptionsAreReadOnly() =>
		Assert.IsTrue(MetadataFile.DefaultSerializerOptions.IsReadOnly, "A shared instance must not be mutable by a consumer.");

	[TestMethod]
	public void ANullDiagnosticCatalogueIsRefused()
	{
		GeneratorRunResult result = Harness.Run(new NullCatalogGenerator());

		Assert.IsInstanceOfType<InvalidOperationException>(result.Exception);
		StringAssert.Contains(result.Exception.Message, "NullCatalogGenerator.Diagnostics returned null");
		Assert.AreEqual(0, result.GeneratedSources.Length);
	}

	[TestMethod]
	public void ADescriptorFromAnotherCatalogueIsRefused()
	{
		GeneratorRunResult result = Harness.Run(new MismatchedCatalogGenerator());

		Assert.IsInstanceOfType<InvalidOperationException>(result.Exception);
		StringAssert.Contains(result.Exception.Message, "MismatchedCatalogGenerator.MetadataFileMissing (TST001)");
		StringAssert.Contains(result.Exception.Message, "'Other' catalogue");
		Assert.AreEqual(0, result.GeneratedSources.Length);
	}

	[TestMethod]
	public void AMalformedMetadataFileIsReportedRatherThanSwallowed()
	{
		GeneratorRunResult result = Harness.Run(
			new ThingsGenerator(),
			new Dictionary<string, string> { ["things.json"] = "{ not json" });

		Assert.AreEqual(0, result.GeneratedSources.Length);
		Assert.AreEqual(1, result.Diagnostics.Length);
		Assert.AreEqual(TestDiagnostics.MetadataParseFailed.Id, result.Diagnostics[0].Id);
		Assert.AreEqual(DiagnosticSeverity.Error, result.Diagnostics[0].Severity);
	}

	[TestMethod]
	[DataRow("\n", DisplayName = "LF")]
	[DataRow("\r\n", DisplayName = "CRLF")]
	[DataRow("\r", DisplayName = "CR")]
	public void AMalformedMetadataFileIsReportedAtTheBadLine(string newLine)
	{
		string json = string.Join(newLine, "{", "  \"things\":", "    [1,,2]", "}");

		Diagnostic diagnostic = ParseFailure(json);

		FileLinePositionSpan span = diagnostic.Location.GetLineSpan();
		Assert.AreEqual(LocationKind.ExternalFile, diagnostic.Location.Kind);
		Assert.AreEqual("things.json", Path.GetFileName(span.Path));
		Assert.AreEqual(2, span.StartLinePosition.Line);

		// System.Text.Json reports the position it had reached, which is the first comma of the pair.
		Assert.AreEqual("    [1,,2]".IndexOf(",,", StringComparison.Ordinal), span.StartLinePosition.Character);
	}

	[TestMethod]
	public void AParseFailureAfterMultiByteCharactersIsLocatedByCharacterNotByte()
	{
		// "é" is one character and two UTF-8 bytes, and "😀" is two characters (a surrogate pair) and
		// four bytes. The ASCII twin has the same characters in the same places, so the two failures
		// must land on the same character even though the byte positions differ.
		LinePosition multiByte = ParseFailure("{\n  \"things\": [\"é😀\",,1]\n}").Location.GetLineSpan().StartLinePosition;
		LinePosition ascii = ParseFailure("{\n  \"things\": [\"abc\",,1]\n}").Location.GetLineSpan().StartLinePosition;

		Assert.AreEqual(1, multiByte.Line);
		Assert.AreEqual(ascii, multiByte);
	}

	[TestMethod]
	public void AParseFailureAtTheEndOfTheFileIsLocatedAtTheEnd()
	{
		string json = "{\n  \"things\": [";

		Diagnostic diagnostic = ParseFailure(json);

		FileLinePositionSpan span = diagnostic.Location.GetLineSpan();
		Assert.AreEqual("things.json", Path.GetFileName(span.Path));
		Assert.AreEqual(1, span.StartLinePosition.Line);
		Assert.IsLessThanOrEqualTo(json.Split('\n')[1].Length, span.StartLinePosition.Character);
	}

	[TestMethod]
	public void AShapeFailureWithNoPositionIsStillReportedWithoutALocation()
	{
		GeneratorRunResult result = Harness.Run(new UnsupportedShapeGenerator());

		Assert.AreEqual(1, result.Diagnostics.Length);
		Assert.AreEqual(Location.None, result.Diagnostics[0].Location);
	}

	[TestMethod]
	public void ALocatedParseFailureDoesNotRepeatTheZeroBasedPositionInItsMessage()
	{
		// The location is 1-based in characters, but System.Text.Json ends its message with a 0-based
		// line and a UTF-8 byte column. Once the location is known, that suffix only contradicts it (#97).
		Diagnostic diagnostic = ParseFailure("{\n  \"things\": [ { \"name\": 5 } ]\n}");

		string message = diagnostic.GetMessage(CultureInfo.InvariantCulture);
		Assert.AreEqual(1, diagnostic.Location.GetLineSpan().StartLinePosition.Line);
		StringAssert.Contains(message, "$.things[0].name");
		Assert.DoesNotContain("LineNumber", message);
		Assert.DoesNotContain("BytePositionInLine", message);
	}

	[TestMethod]
	public void AnUnlocatedParseFailureKeepsThePositionInItsMessage()
	{
		GeneratorRunResult result = Harness.Run(new UnlocatedParseFailureGenerator());

		Assert.AreEqual(1, result.Diagnostics.Length);
		Diagnostic diagnostic = result.Diagnostics[0];
		string message = diagnostic.GetMessage(CultureInfo.InvariantCulture);
		Assert.AreEqual(Location.None, diagnostic.Location);
		StringAssert.Contains(message, "$.things[0].name");
		StringAssert.Contains(message, "LineNumber: 1");
		StringAssert.Contains(message, "BytePositionInLine:");
	}

	private static Diagnostic ParseFailure(string json)
	{
		GeneratorRunResult result = Harness.Run(
			new ThingsGenerator(),
			new Dictionary<string, string> { ["things.json"] = json });

		Assert.AreEqual(1, result.Diagnostics.Length);
		Assert.AreEqual(TestDiagnostics.MetadataParseFailed.Id, result.Diagnostics[0].Id);
		return result.Diagnostics[0];
	}

	[TestMethod]
	public void AMalformedSecondMetadataFileIsAlsoReported()
	{
		GeneratorRunResult result = Harness.Run(
			new PairGenerator(),
			new Dictionary<string, string> { ["others.json"] = "{ not json" });

		Assert.AreEqual(0, result.GeneratedSources.Length);
		Assert.AreEqual(1, result.Diagnostics.Length);
		Assert.AreEqual(TestDiagnostics.MetadataParseFailed.Id, result.Diagnostics[0].Id);
	}

	[TestMethod]
	public void AShapeTheSerializerCannotConstructIsReportedRatherThanCrashingTheGenerator()
	{
		// An interface-typed model throws NotSupportedException, not JsonException. Uncaught, it
		// leaves the driver to report its own CS8785, which names neither the file nor the reason.
		GeneratorRunResult result = Harness.Run(new UnsupportedShapeGenerator());

		Assert.IsNull(result.Exception, $"The generator threw instead of reporting a diagnostic: {result.Exception}");
		Assert.AreEqual(0, result.GeneratedSources.Length);
		Assert.AreEqual(1, result.Diagnostics.Length);
		Assert.AreEqual(TestDiagnostics.MetadataParseFailed.Id, result.Diagnostics[0].Id);
		Assert.AreEqual(DiagnosticSeverity.Error, result.Diagnostics[0].Severity);
		StringAssert.Contains(result.Diagnostics[0].GetMessage(), "things.json");
	}

	[TestMethod]
	public void AmbiguousConstructorsAreReportedRatherThanCrashingTheGenerator()
	{
		// The other NotSupportedException shape: two parameterized constructors, no [JsonConstructor].
		GeneratorRunResult result = Harness.Run(new AmbiguousConstructorGenerator());

		Assert.IsNull(result.Exception, $"The generator threw instead of reporting a diagnostic: {result.Exception}");
		Assert.AreEqual(0, result.GeneratedSources.Length);
		Assert.AreEqual(1, result.Diagnostics.Length);
		Assert.AreEqual(TestDiagnostics.MetadataParseFailed.Id, result.Diagnostics[0].Id);
	}

	[TestMethod]
	public void AConverterConfigurationFailureIsReportedRatherThanCrashingTheGenerator()
	{
		// Two properties claiming one JSON name is neither malformed input nor an unconstructable
		// type: System.Text.Json cannot build the contract and says so with InvalidOperationException.
		GeneratorRunResult result = Harness.Run(new ConflictingNamesGenerator());

		Assert.IsNull(result.Exception, $"The generator threw instead of reporting a diagnostic: {result.Exception}");
		Assert.AreEqual(0, result.GeneratedSources.Length);
		Assert.AreEqual(1, result.Diagnostics.Length);
		Assert.AreEqual(TestDiagnostics.MetadataParseFailed.Id, result.Diagnostics[0].Id);
	}

	[TestMethod]
	public void OneFileFailingOnAnUnsupportedShapeStillLeavesTheOthersProcessed()
	{
		// A throw out of Deserialize abandons the whole RegisterSourceOutput callback, so every other
		// declared file goes unread. A reported diagnostic stops at the file it belongs to.
		GeneratorRunResult result = Harness.Run(new ResilientPairGenerator());

		Assert.IsNull(result.Exception, $"The generator threw instead of reporting a diagnostic: {result.Exception}");
		Assert.AreEqual(1, result.Diagnostics.Length);
		Assert.AreEqual(TestDiagnostics.MetadataParseFailed.Id, result.Diagnostics[0].Id);
		Assert.AreEqual(1, result.GeneratedSources.Length);
		StringAssert.Contains(result.GeneratedSources[0].SourceText.ToString(), "1 others, things unread");
	}

	[TestMethod]
	public void AModelConstructorThatThrowsIsReportedAndTheOtherFilesStillProcessed()
	{
		// System.Text.Json lets the model's own constructor exceptions through unwrapped, so a guard
		// clause meeting a missing property throws ArgumentNullException rather than JsonException.
		GeneratorRunResult result = Harness.Run(
			new GuardedPairGenerator(),
			new Dictionary<string, string> { ["things.json"] = """{"things":[{"kind":"x"}]}""" });

		Assert.IsNull(result.Exception, $"The generator threw instead of reporting a diagnostic: {result.Exception}");
		Assert.AreEqual(1, result.Diagnostics.Length);
		Assert.AreEqual(TestDiagnostics.MetadataParseFailed.Id, result.Diagnostics[0].Id);
		StringAssert.Contains(result.Diagnostics[0].GetMessage(), "things.json");
		Assert.AreEqual(1, result.GeneratedSources.Length);
		StringAssert.Contains(result.GeneratedSources[0].SourceText.ToString(), "1 others, things unread");
	}

	[TestMethod]
	[DataRow("""{"things":[{"size":"1"}]}""", "NullReferenceException", DisplayName = "NullReferenceException")]
	[DataRow("""{"things":[{"name":"a","size":"big"}]}""", "FormatException", DisplayName = "FormatException")]
	[DataRow("""{"things":[{"name":"a","size":"99999999999"}]}""", "OverflowException", DisplayName = "OverflowException")]
	public void AnyExceptionFromModelCodeIsReportedRatherThanCrashingTheGenerator(string things, string exceptionType)
	{
		GeneratorRunResult result = Harness.Run(
			new ParsedPairGenerator(),
			new Dictionary<string, string> { ["things.json"] = things });

		Assert.IsNull(result.Exception, $"The generator threw instead of reporting a diagnostic: {result.Exception}");
		Assert.AreEqual(1, result.Diagnostics.Length);
		Assert.AreEqual(TestDiagnostics.MetadataParseFailed.Id, result.Diagnostics[0].Id);
		StringAssert.Contains(result.Diagnostics[0].GetMessage(), "things.json");
		StringAssert.Contains(result.Diagnostics[0].GetMessage(), exceptionType);
		Assert.AreEqual(1, result.GeneratedSources.Length);
		StringAssert.Contains(result.GeneratedSources[0].SourceText.ToString(), "1 others, things unread");
	}

	[TestMethod]
	public void AJsonNullDocumentIsReportedRatherThanTreatedAsEmpty()
	{
		GeneratorRunResult result = Harness.Run(
			new ThingsGenerator(),
			new Dictionary<string, string> { ["things.json"] = "null" });

		Assert.AreEqual(1, result.Diagnostics.Length);
		Assert.AreEqual(TestDiagnostics.MetadataParseFailed.Id, result.Diagnostics[0].Id);
		StringAssert.Contains(result.Diagnostics[0].GetMessage(), "deserialized to null");
	}

	[TestMethod]
	[DataRow("")]
	[DataRow("  \n\t")]
	public void AnEmptyMetadataFileIsReportedAsUnparseableNotMissing(string contents)
	{
		GeneratorRunResult result = Harness.Run(
			new ThingsGenerator(),
			new Dictionary<string, string> { ["things.json"] = contents });

		Assert.AreEqual(1, result.Diagnostics.Length);
		Assert.AreEqual(TestDiagnostics.MetadataParseFailed.Id, result.Diagnostics[0].Id, result.Diagnostics[0].GetMessage());
	}

	[TestMethod]
	public void AFileWhoseNameMerelyEndsWithTheWantedOneIsNotMatched()
	{
		// EndsWith matching would take otherthings.json for things.json. Whichever won, the
		// generator would emit types that are not in the file it declared.
		GeneratorRunResult result = Harness.Run(
			new ThingsGenerator(),
			new Dictionary<string, string>
			{
				["otherthings.json"] = """{ "things": [ { "name": "Wrong" } ] }""",
			});

		string source = result.GeneratedSources[0].SourceText.ToString();
		Assert.AreEqual(0, result.Diagnostics.Length);
		StringAssert.Contains(source, "class Alpha");
		Assert.IsFalse(source.Contains("Wrong", StringComparison.Ordinal));
	}

	[TestMethod]
	public void OutputEndsEveryLineWithLfWhateverTheHostTerminatorIs()
	{
		GeneratorRunResult result = Harness.Run(new ThingsGenerator());

		string source = result.GeneratedSources[0].SourceText.ToString();

		Assert.IsFalse(source.Contains('\r'), "Generated output must be LF-only to stay byte-identical across platforms.");
		StringAssert.Contains(source, "\n");
	}

	[TestMethod]
	public void TheHeaderCarriesTheCopyrightAndTheGeneratedMarker()
	{
		GeneratorRunResult result = Harness.Run(new ThingsGenerator());

		string source = result.GeneratedSources[0].SourceText.ToString();

		Assert.IsTrue(source.StartsWith($"// {TestDiagnostics.Copyright}\n// <auto-generated />\n", StringComparison.Ordinal), source[..80]);
	}

	[TestMethod]
	[DataRow("\n")]
	[DataRow("\r\n")]
	[DataRow("\r")]
	[DataRow("\u0085")]
	[DataRow("\u2028")]
	[DataRow("\u2029")]
	public void AMultiLineCopyrightIsCommentedOnEveryLine(string lineBreak)
	{
		string source = HeaderProbe.Write($"Copyright (c) Example.{lineBreak}{lineBreak}All rights reserved.");

		Assert.AreEqual("// Copyright (c) Example.\n//\n// All rights reserved.\n// <auto-generated />\n#nullable enable\n\nnamespace Generated { }\n", source);
		Assert.AreEqual(0, CSharpSyntaxTree.ParseText(source).GetDiagnostics().Count(), source);
	}

	[TestMethod]
	public void TheHeaderEnablesNullableAfterTheGeneratedMarker() =>
		StringAssert.Contains(HeaderProbe.Write(null), "// <auto-generated />\n#nullable enable\n");

	[TestMethod]
	public void AnnotatedGeneratedMembersCompileWithoutCS8669()
	{
		ImmutableArray<Diagnostic> diagnostics = CompileWithConsumer("int n = t.Description?.Length ?? 0;");

		Assert.IsFalse(diagnostics.Any(d => d.Id == "CS8669"), string.Join("\n", diagnostics));
	}

	[TestMethod]
	public void UnannotatedGeneratedMembersAreNotNullOblivious()
	{
		ImmutableArray<Diagnostic> diagnostics = CompileWithConsumer("t.Name = null;");

		Assert.IsTrue(diagnostics.Any(d => d.Id == "CS8625"), string.Join("\n", diagnostics));
	}

	/// <summary>
	/// Compiles a <see cref="GeneratorBase.WriteSourceFile(ktsu.CodeBlocker.CodeBlocker, ktsu.CodeBlocker.Templates.SourceFileTemplate, string?)"/> class holding a <c>string?</c> and a
	/// <c>string</c> member, next to a consumer statement, the way a nullable-enabled project would.
	/// </summary>
	private static ImmutableArray<Diagnostic> CompileWithConsumer(string statement)
	{
		string generated = SourceFileProbe.WriteThingWithNullableAndNonNullableMembers();
		string consumer = $"namespace Consumer {{ public static class User {{ public static void Use(Generated.Thing t) {{ {statement} }} }} }}";

		CSharpCompilation compilation = CSharpCompilation.Create(
			assemblyName: "NullableConsumer",
			syntaxTrees: [CSharpSyntaxTree.ParseText(generated, path: "Thing.g.cs"), CSharpSyntaxTree.ParseText(consumer, path: "User.cs")],
			references: [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)],
			options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

		ImmutableArray<Diagnostic> diagnostics = compilation.GetDiagnostics();
		Assert.IsFalse(diagnostics.Any(d => d.Severity == DiagnosticSeverity.Error), generated + "\n" + string.Join("\n", diagnostics));
		return diagnostics;
	}

	[TestMethod]
	public void TheGeneratorReusesItsOutputWhenNothingChanged()
	{
		Assert.IsTrue(
			Harness.ReusesCachedOutputOnRerun(new ThingsGenerator()),
			"An IIncrementalGenerator that recomputes everything on every keystroke still passes every output assertion.");
	}

	[TestMethod]
	public void TheRerunCheckCatchesAGeneratorThatRecomputesOnEveryEdit()
	{
		Assert.IsFalse(
			Harness.ReusesCachedOutputOnRerun(new CompilationBoundGenerator()),
			"A generator whose output hangs off the compilation recomputes on every keystroke, and the check must say so.");
	}

	[TestMethod]
	public void TheRerunCheckDoesNotPassAGeneratorWithNoOutputSteps()
	{
		Assert.IsFalse(Harness.ReusesCachedOutputOnRerun(new SilentGenerator()));
	}
}
