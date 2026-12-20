// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.SourceGeneratorToolkit.Test;

using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using ktsu.CodeBlocker;
using ktsu.CodeBlocker.Templates;
using Microsoft.CodeAnalysis;

/// <summary>
/// A metadata shape, standing in for the domain models a real generator deserializes.
/// </summary>
public sealed class ThingsMetadata
{
	public List<ThingDefinition> Things { get; set; } = [];
}

/// <summary>One entry in <see cref="ThingsMetadata"/>.</summary>
public sealed class ThingDefinition
{
	public string Name { get; set; } = string.Empty;

	public string Kind { get; set; } = string.Empty;
}

/// <summary>The other metadata shape, so multi-file loading has something to load.</summary>
public sealed class OthersMetadata
{
	public List<ThingDefinition> Others { get; set; } = [];
}

/// <summary>
/// An interface-typed metadata shape. Modelling "one of several variant kinds" this way is an
/// ordinary choice, and <c>System.Text.Json</c> refuses it with <see cref="System.NotSupportedException"/>
/// rather than <see cref="System.Text.Json.JsonException"/> — a sibling type, not a subclass.
/// </summary>
public interface IThingsMetadata
{
	public List<ThingDefinition> Things { get; }
}

/// <summary>
/// A thing whose constructor guards its argument, the way an ordinary domain model does.
/// <c>System.Text.Json</c> does not wrap what the constructor throws, so a missing property surfaces
/// as the guard's own <see cref="System.ArgumentNullException"/>.
/// </summary>
public sealed record GuardedThing
{
	public GuardedThing(string name) => Name = name ?? throw new System.ArgumentNullException(nameof(name));

	public string Name { get; }
}

/// <summary>A metadata shape whose entries are <see cref="GuardedThing"/>.</summary>
public sealed class GuardedThingsMetadata
{
	public List<GuardedThing> Things { get; set; } = [];
}

/// <summary>
/// The other shape <c>System.Text.Json</c> refuses the same way: two public parameterized
/// constructors and no <c>[JsonConstructor]</c> to pick between them.
/// </summary>
public sealed class AmbiguousMetadata
{
	public AmbiguousMetadata(string name) => Name = name;

	public AmbiguousMetadata(string name, string kind)
	{
		Name = name;
		Kind = kind;
	}

	public string Name { get; }

	public string Kind { get; } = string.Empty;
}

/// <summary>
/// A metadata shape whose two properties claim the same JSON name. <c>System.Text.Json</c> cannot
/// build a contract for it and reports that as <see cref="System.InvalidOperationException"/> — the
/// third way deserialization fails without throwing <see cref="System.Text.Json.JsonException"/>.
/// </summary>
public sealed class ConflictingNamesMetadata
{
	[JsonPropertyName("name")]
	public string Name { get; set; } = string.Empty;

	[JsonPropertyName("name")]
	public string AlsoName { get; set; } = string.Empty;
}

/// <summary>
/// A metadata shape that opts back out of rejecting unknown keys, the way a consumer whose files
/// carry extra keys does.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Skip)]
public sealed class LenientThingsMetadata
{
	public List<ThingDefinition> Things { get; set; } = [];
}

/// <summary>
/// The diagnostics the test generators report, allocated the way a consuming repository allocates
/// its own: one catalogue, one prefix, one category.
/// </summary>
internal static class TestDiagnostics
{
	internal const string Copyright = "Copyright (c) 2023-2026 ktsu-dev contributors";

	internal static DiagnosticCatalog Catalog { get; } = new("TST", "SourceGeneratorToolkit.Test");

	internal static DiagnosticDescriptor MetadataFileMissing { get; } = Catalog.Warning(
		1,
		"A metadata file is missing from the compilation",
		"Metadata file '{0}' was not supplied as an AdditionalFile.");

	internal static DiagnosticDescriptor MetadataParseFailed { get; } = Catalog.Error(
		2,
		"A metadata file could not be parsed",
		"Metadata file '{0}' could not be parsed: {1}");
}

/// <summary>
/// Emits one type per entry in <c>things.json</c>. Exercises <see cref="GeneratorBase{T}"/>.
/// </summary>
internal sealed class ThingsGenerator(string @namespace = "Generated") : GeneratorBase<ThingsMetadata>("things.json")
{
	protected override DiagnosticCatalog Diagnostics => TestDiagnostics.Catalog;

	protected override DiagnosticDescriptor MetadataFileMissing => TestDiagnostics.MetadataFileMissing;

	protected override DiagnosticDescriptor MetadataParseFailed => TestDiagnostics.MetadataParseFailed;

	protected override void Generate(SourceProductionContext context, ThingsMetadata metadata, CodeBlocker codeBlocker)
	{
		SourceFileTemplate file = new()
		{
			Namespace = @namespace,
		};

		foreach (ThingDefinition thing in metadata.Things)
		{
			file.Classes.Add(new ClassTemplate
			{
				Name = thing.Name,
				Kind = ktsu.CodeBlocker.Templates.TypeKind.Class,
				Keywords = { CSharpKeywords.Public },
			});
		}

		WriteSourceFile(codeBlocker, file, TestDiagnostics.Copyright);
		context.AddSource("Things.g.cs", codeBlocker.ToString());
	}
}

/// <summary>
/// Emits one type per entry in <c>things.json</c>, read through <see cref="LenientThingsMetadata"/>.
/// </summary>
internal sealed class LenientThingsGenerator() : GeneratorBase<LenientThingsMetadata>("things.json")
{
	protected override DiagnosticCatalog Diagnostics => TestDiagnostics.Catalog;

	protected override DiagnosticDescriptor MetadataFileMissing => TestDiagnostics.MetadataFileMissing;

	protected override DiagnosticDescriptor MetadataParseFailed => TestDiagnostics.MetadataParseFailed;

	protected override void Generate(SourceProductionContext context, LenientThingsMetadata metadata, CodeBlocker codeBlocker)
	{
		SourceFileTemplate file = new()
		{
			Namespace = "Generated",
		};

		foreach (ThingDefinition thing in metadata.Things)
		{
			file.Classes.Add(new ClassTemplate
			{
				Name = thing.Name,
				Kind = ktsu.CodeBlocker.Templates.TypeKind.Class,
				Keywords = { CSharpKeywords.Public },
			});
		}

		WriteSourceFile(codeBlocker, file, TestDiagnostics.Copyright);
		context.AddSource("Things.g.cs", codeBlocker.ToString());
	}
}

/// <summary>
/// Emits one type per entry in <c>things.json</c> into a file that also carries a using, an assembly
/// attribute named through that using, and a file comment: the parts that have to stay outside a
/// block-scoped namespace.
/// </summary>
internal sealed class AttributedThingsGenerator() : GeneratorBase<ThingsMetadata>("things.json")
{
	internal const string FileComment = "// Generated from things.json";

	protected override DiagnosticCatalog Diagnostics => TestDiagnostics.Catalog;

	protected override DiagnosticDescriptor MetadataFileMissing => TestDiagnostics.MetadataFileMissing;

	protected override DiagnosticDescriptor MetadataParseFailed => TestDiagnostics.MetadataParseFailed;

	protected override void Generate(SourceProductionContext context, ThingsMetadata metadata, CodeBlocker codeBlocker)
	{
		SourceFileTemplate file = new()
		{
			Namespace = "Generated",
			Usings = { "System" },
			Attributes = { "assembly: CLSCompliant(true)" },
			Comments = { FileComment },
		};

		foreach (ThingDefinition thing in metadata.Things)
		{
			file.Classes.Add(new ClassTemplate
			{
				Name = thing.Name,
				Kind = ktsu.CodeBlocker.Templates.TypeKind.Class,
				Keywords = { CSharpKeywords.Public },
			});
		}

		WriteSourceFile(codeBlocker, file, TestDiagnostics.Copyright);
		context.AddSource("AttributedThings.g.cs", codeBlocker.ToString());
	}
}

/// <summary>
/// Reads both metadata files. Exercises <see cref="GeneratorBase"/> directly, which is the shape
/// that used to be reimplemented per generator to get around a single-file base.
/// </summary>
internal sealed class PairGenerator : GeneratorBase
{
	protected override IReadOnlyList<string> MetadataFileNames => ["things.json", "others.json"];

	protected override DiagnosticCatalog Diagnostics => TestDiagnostics.Catalog;

	protected override DiagnosticDescriptor MetadataFileMissing => TestDiagnostics.MetadataFileMissing;

	protected override DiagnosticDescriptor MetadataParseFailed => TestDiagnostics.MetadataParseFailed;

	protected override void Generate(SourceProductionContext context, MetadataSet metadata)
	{
		ThingsMetadata? things = metadata["things.json"]?.Deserialize<ThingsMetadata>(context, MetadataParseFailed);
		OthersMetadata? others = metadata["others.json"]?.Deserialize<OthersMetadata>(context, MetadataParseFailed);

		if (things is null || others is null)
		{
			return;
		}

		using CodeBlocker codeBlocker = CreateCodeBlocker();
		WriteFileHeader(codeBlocker, TestDiagnostics.Copyright);
		codeBlocker.WriteLine($"// {things.Things.Count} things, {others.Others.Count} others");
		context.AddSource("Pair.g.cs", codeBlocker.ToString());
	}
}

/// <summary>
/// Deserializes into an interface, so the unsupported-shape path has a generator to run.
/// </summary>
internal sealed class UnsupportedShapeGenerator() : GeneratorBase<IThingsMetadata>("things.json")
{
	protected override DiagnosticCatalog Diagnostics => TestDiagnostics.Catalog;

	protected override DiagnosticDescriptor MetadataFileMissing => TestDiagnostics.MetadataFileMissing;

	protected override DiagnosticDescriptor MetadataParseFailed => TestDiagnostics.MetadataParseFailed;

	protected override void Generate(SourceProductionContext context, IThingsMetadata metadata, CodeBlocker codeBlocker) =>
		context.AddSource("Unsupported.g.cs", "// unreachable");
}

/// <summary>
/// Deserializes into a type whose constructors are ambiguous, the other unsupported shape.
/// </summary>
internal sealed class AmbiguousConstructorGenerator() : GeneratorBase<AmbiguousMetadata>("things.json")
{
	protected override DiagnosticCatalog Diagnostics => TestDiagnostics.Catalog;

	protected override DiagnosticDescriptor MetadataFileMissing => TestDiagnostics.MetadataFileMissing;

	protected override DiagnosticDescriptor MetadataParseFailed => TestDiagnostics.MetadataParseFailed;

	protected override void Generate(SourceProductionContext context, AmbiguousMetadata metadata, CodeBlocker codeBlocker) =>
		context.AddSource("Ambiguous.g.cs", "// unreachable");
}

/// <summary>
/// Deserializes into a type whose property names collide, so the converter-configuration path has a
/// generator to run.
/// </summary>
internal sealed class ConflictingNamesGenerator() : GeneratorBase<ConflictingNamesMetadata>("things.json")
{
	protected override DiagnosticCatalog Diagnostics => TestDiagnostics.Catalog;

	protected override DiagnosticDescriptor MetadataFileMissing => TestDiagnostics.MetadataFileMissing;

	protected override DiagnosticDescriptor MetadataParseFailed => TestDiagnostics.MetadataParseFailed;

	protected override void Generate(SourceProductionContext context, ConflictingNamesMetadata metadata, CodeBlocker codeBlocker) =>
		context.AddSource("Conflicting.g.cs", "// unreachable");
}

/// <summary>
/// Reads both metadata files and emits from whichever one deserialized, rather than giving up when
/// either fails.
/// </summary>
/// <remarks>
/// <see cref="PairGenerator"/> returns early unless both files parse, which cannot distinguish one
/// file failing from the whole invocation being abandoned before the second file was reached. This
/// one can: the unsupported shape is deserialized first, so output from the second file only exists
/// if the first failure stayed contained.
/// </remarks>
internal sealed class ResilientPairGenerator : GeneratorBase
{
	protected override IReadOnlyList<string> MetadataFileNames => ["things.json", "others.json"];

	protected override DiagnosticCatalog Diagnostics => TestDiagnostics.Catalog;

	protected override DiagnosticDescriptor MetadataFileMissing => TestDiagnostics.MetadataFileMissing;

	protected override DiagnosticDescriptor MetadataParseFailed => TestDiagnostics.MetadataParseFailed;

	protected override void Generate(SourceProductionContext context, MetadataSet metadata)
	{
		IThingsMetadata? things = metadata?["things.json"]?.Deserialize<IThingsMetadata>(context, MetadataParseFailed);
		OthersMetadata? others = metadata?["others.json"]?.Deserialize<OthersMetadata>(context, MetadataParseFailed);

		if (others is null)
		{
			return;
		}

		using CodeBlocker codeBlocker = CreateCodeBlocker();
		WriteFileHeader(codeBlocker, TestDiagnostics.Copyright);
		codeBlocker.WriteLine($"// {others.Others.Count} others, things {(things is null ? "unread" : "read")}");
		context.AddSource("Others.g.cs", codeBlocker.ToString());
	}
}

/// <summary>
/// Reads both metadata files, the first into a model whose constructor throws on a missing
/// property, and emits from whichever one deserialized.
/// </summary>
internal sealed class GuardedPairGenerator : GeneratorBase
{
	protected override IReadOnlyList<string> MetadataFileNames => ["things.json", "others.json"];

	protected override DiagnosticCatalog Diagnostics => TestDiagnostics.Catalog;

	protected override DiagnosticDescriptor MetadataFileMissing => TestDiagnostics.MetadataFileMissing;

	protected override DiagnosticDescriptor MetadataParseFailed => TestDiagnostics.MetadataParseFailed;

	protected override void Generate(SourceProductionContext context, MetadataSet metadata)
	{
		GuardedThingsMetadata? things = metadata["things.json"]?.Deserialize<GuardedThingsMetadata>(context, MetadataParseFailed);
		OthersMetadata? others = metadata["others.json"]?.Deserialize<OthersMetadata>(context, MetadataParseFailed);

		if (others is null)
		{
			return;
		}

		using CodeBlocker codeBlocker = CreateCodeBlocker();
		WriteFileHeader(codeBlocker, TestDiagnostics.Copyright);
		codeBlocker.WriteLine($"// {others.Others.Count} others, things {(things is null ? "unread" : "read")}");
		context.AddSource("Guarded.g.cs", codeBlocker.ToString());
	}
}

/// <summary>
/// An entry whose constructor does what ordinary model code does with its input, and so throws
/// <see cref="System.NullReferenceException"/>, <see cref="System.FormatException"/> or
/// <see cref="System.OverflowException"/> rather than an argument exception.
/// </summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1062:Validate arguments of public methods", Justification = "The missing guard is the point: a missing name has to throw NullReferenceException.")]
public sealed class ParsedThing(string name, string size)
{
	public string Name { get; } = name.Trim();

	public string Size { get; } = size;

	public int SizeValue { get; } = int.Parse(size, System.Globalization.CultureInfo.InvariantCulture);
}

/// <summary>A metadata shape whose entries are <see cref="ParsedThing"/>.</summary>
public sealed class ParsedThingsMetadata
{
	public List<ParsedThing> Things { get; set; } = [];
}

/// <summary>
/// Reads both metadata files, the first into <see cref="ParsedThingsMetadata"/>, and emits from
/// whichever one deserialized.
/// </summary>
internal sealed class ParsedPairGenerator : GeneratorBase
{
	protected override IReadOnlyList<string> MetadataFileNames => ["things.json", "others.json"];

	protected override DiagnosticCatalog Diagnostics => TestDiagnostics.Catalog;

	protected override DiagnosticDescriptor MetadataFileMissing => TestDiagnostics.MetadataFileMissing;

	protected override DiagnosticDescriptor MetadataParseFailed => TestDiagnostics.MetadataParseFailed;

	protected override void Generate(SourceProductionContext context, MetadataSet metadata)
	{
		ParsedThingsMetadata? things = metadata["things.json"]?.Deserialize<ParsedThingsMetadata>(context, MetadataParseFailed);
		OthersMetadata? others = metadata["others.json"]?.Deserialize<OthersMetadata>(context, MetadataParseFailed);

		if (others is null)
		{
			return;
		}

		using CodeBlocker codeBlocker = CreateCodeBlocker();
		WriteFileHeader(codeBlocker, TestDiagnostics.Copyright);
		codeBlocker.WriteLine($"// {others.Others.Count} others, things {(things is null ? "unread" : "read")}");
		context.AddSource("Parsed.g.cs", codeBlocker.ToString());
	}
}

/// <summary>
/// Declares a file nothing supplies, so the missing-file path has a generator to run.
/// </summary>
internal sealed class AbsentFileGenerator() : GeneratorBase<ThingsMetadata>("nowhere.json")
{
	protected override DiagnosticCatalog Diagnostics => TestDiagnostics.Catalog;

	protected override DiagnosticDescriptor MetadataFileMissing => TestDiagnostics.MetadataFileMissing;

	protected override DiagnosticDescriptor MetadataParseFailed => TestDiagnostics.MetadataParseFailed;

	protected override void Generate(SourceProductionContext context, ThingsMetadata metadata, CodeBlocker codeBlocker) =>
		context.AddSource("Nowhere.g.cs", "// unreachable");
}

/// <summary>
/// Derives its output from the compilation itself, so it recomputes on every edit: the
/// non-incremental generator the rerun check has to catch.
/// </summary>
internal sealed class CompilationBoundGenerator : IIncrementalGenerator
{
	public void Initialize(IncrementalGeneratorInitializationContext context) =>
		context.RegisterSourceOutput(
			context.CompilationProvider.Select((_, _) => new object()),
			(productionContext, _) => productionContext.AddSource("x.g.cs", "// x"));
}

/// <summary>
/// Registers no output at all, so the rerun check has nothing to prove incremental.
/// </summary>
internal sealed class SilentGenerator : IIncrementalGenerator
{
	public void Initialize(IncrementalGeneratorInitializationContext context)
	{
	}
}

/// <summary>
/// Exposes the protected header writer, so a header can be checked without a whole generator run.
/// </summary>
internal abstract class HeaderProbe : GeneratorBase
{
	internal static string Write(string? copyright)
	{
		using CodeBlocker codeBlocker = CreateCodeBlocker();
		WriteFileHeader(codeBlocker, copyright);
		codeBlocker.WriteLine("namespace Generated { }");
		return codeBlocker.ToString();
	}
}

/// <summary>
/// Exposes the protected whole-file writer, so its output can be compiled alongside a consumer.
/// </summary>
internal abstract class SourceFileProbe : GeneratorBase
{
	/// <summary>
	/// Writes <c>Generated.Thing</c> with a <c>string?</c> field and a <c>string</c> field.
	/// </summary>
	internal static string WriteThingWithNullableAndNonNullableMembers()
	{
		SourceFileTemplate file = new() { Namespace = "Generated" };
		file.Classes.Add(new ClassTemplate
		{
			Name = "Thing",
			Kind = ktsu.CodeBlocker.Templates.TypeKind.Class,
			Keywords = { CSharpKeywords.Public },
			Members =
			{
				new FieldTemplate { Name = "Description", Type = "string?", Keywords = { CSharpKeywords.Public } },
				new FieldTemplate { Name = "Name", Type = "string", DefaultValue = "\"\"", Keywords = { CSharpKeywords.Public } },
			},
		});

		using CodeBlocker codeBlocker = CreateCodeBlocker();
		WriteSourceFile(codeBlocker, file, TestDiagnostics.Copyright);
		return codeBlocker.ToString();
	}
}

/// <summary>A second catalogue, so a generator can name one its descriptors weren't allocated from.</summary>
internal static class OtherDiagnostics
{
	internal static DiagnosticCatalog Catalog { get; } = new("OTH", "Other");
}

/// <summary>Names a null catalogue, which <see cref="GeneratorBase"/> must refuse.</summary>
internal sealed class NullCatalogGenerator() : GeneratorBase<ThingsMetadata>("things.json")
{
	protected override DiagnosticCatalog Diagnostics => null!;

	protected override DiagnosticDescriptor MetadataFileMissing => TestDiagnostics.MetadataFileMissing;

	protected override DiagnosticDescriptor MetadataParseFailed => TestDiagnostics.MetadataParseFailed;

	protected override void Generate(SourceProductionContext context, ThingsMetadata metadata, CodeBlocker codeBlocker) =>
		context.AddSource("Things.g.cs", "// generated");
}

/// <summary>
/// Names a catalogue its descriptors weren't allocated from: the prefix drift
/// <see cref="DiagnosticCatalog"/> exists to prevent.
/// </summary>
internal sealed class MismatchedCatalogGenerator() : GeneratorBase<ThingsMetadata>("things.json")
{
	protected override DiagnosticCatalog Diagnostics => OtherDiagnostics.Catalog;

	protected override DiagnosticDescriptor MetadataFileMissing => TestDiagnostics.MetadataFileMissing;

	protected override DiagnosticDescriptor MetadataParseFailed => TestDiagnostics.MetadataParseFailed;

	protected override void Generate(SourceProductionContext context, ThingsMetadata metadata, CodeBlocker codeBlocker) =>
		context.AddSource("Things.g.cs", "// generated");
}

/// <summary>How a <see cref="KindedThing"/> is read from its string name.</summary>
public enum ThingKind
{
	First,
	Second,
}

/// <summary>An entry whose kind is an enum, which needs a converter the defaults don't carry.</summary>
public sealed class KindedThing
{
	public string Name { get; set; } = string.Empty;

	public ThingKind Kind { get; set; }
}

/// <summary>A metadata shape with an enum member.</summary>
public sealed class KindedThingsMetadata
{
	public List<KindedThing> Things { get; set; } = [];
}

/// <summary>
/// Overrides <see cref="GeneratorBase{T}.MetadataSerializerOptions"/> to read enums by name, and
/// emits one class per entry named for its kind.
/// </summary>
internal sealed class EnumByNameGenerator() : GeneratorBase<KindedThingsMetadata>("things.json")
{
	private static readonly JsonSerializerOptions Options = new(MetadataFile.DefaultSerializerOptions)
	{
		Converters = { new JsonStringEnumConverter() },
	};

	protected override JsonSerializerOptions MetadataSerializerOptions => Options;

	protected override DiagnosticCatalog Diagnostics => TestDiagnostics.Catalog;

	protected override DiagnosticDescriptor MetadataFileMissing => TestDiagnostics.MetadataFileMissing;

	protected override DiagnosticDescriptor MetadataParseFailed => TestDiagnostics.MetadataParseFailed;

	protected override void Generate(SourceProductionContext context, KindedThingsMetadata metadata, CodeBlocker codeBlocker)
	{
		foreach (KindedThing thing in metadata.Things)
		{
			codeBlocker.WriteLine($"// {thing.Name}: {thing.Kind}");
		}

		context.AddSource("Kinds.g.cs", codeBlocker.ToString());
	}
}

/// <summary>
/// Deserializes a malformed file that has no <see cref="Microsoft.CodeAnalysis.Text.SourceText"/>, so its
/// parse failure cannot be located and is reported at <see cref="Location.None"/>.
/// </summary>
internal sealed class UnlocatedParseFailureGenerator : IIncrementalGenerator
{
	internal const string Json = "{\n  \"things\": [ { \"name\": 5 } ]\n}";

	public void Initialize(IncrementalGeneratorInitializationContext context) =>
		context.RegisterSourceOutput(
			context.CompilationProvider.Select((_, _) => 0),
			(productionContext, _) =>
				new MetadataFile("things.json", Json, sourceText: null, "/repo/things.json")
					.Deserialize<ThingsMetadata>(productionContext, TestDiagnostics.MetadataParseFailed));
}
