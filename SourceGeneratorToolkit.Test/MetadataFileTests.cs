// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.SourceGeneratorToolkit.Test;

using System;
using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

[TestClass]
public sealed class MetadataFileTests
{
	private const string Json = """
		{
		  "things": [
		    { "name": "Alpha" },
		    { "name": "Beta" }
		  ]
		}
		""";

	[TestMethod]
	[DataRow(
		"The JSON value could not be converted to System.Int32. Path: $.Count | LineNumber: 2 | BytePositionInLine: 14.",
		"The JSON value could not be converted to System.Int32. Path: $.Count.")]
	[DataRow(
		"'n' is an invalid start of a value. Path: $ | LineNumber: 0 | BytePositionInLine: 2.",
		"'n' is an invalid start of a value. Path: $.")]
	[DataRow(
		"'n' is an invalid start of a value. LineNumber: 0 | BytePositionInLine: 2.",
		"'n' is an invalid start of a value.")]
	[DataRow("A message with no position.", "A message with no position.")]
	[DataRow("Mentions LineNumber: 3 but no byte position.", "Mentions LineNumber: 3 but no byte position.")]
	public void WithoutPositionDropsOnlySystemTextJsonsPositionSuffix(string message, string expected) =>
		Assert.AreEqual(expected, MetadataFile.WithoutPosition(message));

	private static MetadataFile Create(string text = Json, bool withSourceText = true) =>
		new("things.json", text, withSourceText ? SourceText.From(text) : null, "/repo/Metadata/things.json");

	[TestMethod]
	public void TwoFilesWithTheSameNamePathAndTextAreEqual()
	{
		// Roslyn compares incremental step outputs with default equality, so without value equality a
		// fresh AdditionalText with identical contents re-runs the whole generator.
		MetadataFile first = Create();
		MetadataFile second = Create();

		Assert.IsTrue(first.Equals(second));
		Assert.IsTrue(Equals(first, second));
		Assert.AreEqual(first.GetHashCode(), second.GetHashCode());
	}

	[TestMethod]
	public void FilesDifferingInTextNameOrPathAreNotEqual()
	{
		MetadataFile file = Create();

		Assert.IsFalse(file.Equals(Create(Json + " ")));
		Assert.IsFalse(file.Equals(new MetadataFile("others.json", Json, SourceText.From(Json), "/repo/Metadata/things.json")));
		Assert.IsFalse(file.Equals(new MetadataFile("things.json", Json, SourceText.From(Json), "/elsewhere/things.json")));
		Assert.IsFalse(file.Equals(null));
	}

	[TestMethod]
	public void FindLocationPointsAtTheFirstOccurrence()
	{
		MetadataFile file = Create();

		Location location = file.FindLocation("Beta");

		Assert.AreNotEqual(Location.None, location);
		Assert.AreEqual("/repo/Metadata/things.json", location.GetLineSpan().Path);
		Assert.AreEqual(3, location.GetLineSpan().StartLinePosition.Line);
	}

	[TestMethod]
	public void FindLocationSpansExactlyTheNeedle()
	{
		MetadataFile file = Create();

		Location location = file.FindLocation("Alpha");

		Assert.AreEqual("Alpha".Length, location.SourceSpan.Length);
		Assert.AreEqual("Alpha", Json.Substring(location.SourceSpan.Start, location.SourceSpan.Length));
	}

	[TestMethod]
	public void FindLocationReturnsNoneWhenTheNeedleIsAbsent()
	{
		MetadataFile file = Create();

		Assert.AreEqual(Location.None, file.FindLocation("Gamma"));
	}

	[TestMethod]
	public void FindLocationReturnsNoneForAnEmptyNeedle()
	{
		MetadataFile file = Create();

		Assert.AreEqual(Location.None, file.FindLocation(""));
	}

	[TestMethod]
	public void FindLocationReturnsNoneWithoutASourceText()
	{
		MetadataFile file = Create(withSourceText: false);

		Assert.AreEqual(Location.None, file.FindLocation("Alpha"));
	}

	[TestMethod]
	public void ScopedFindLocationPicksTheOccurrenceAfterTheAnchor()
	{
		const string text = """
			{
			  "a": { "unit": "meter" },
			  "b": { "unit": "meter" }
			}
			""";
		MetadataFile file = new("units.json", text, SourceText.From(text), "/repo/units.json");

		Location unscoped = file.FindLocation("meter");
		Location scoped = file.FindLocation("\"b\"", "meter");

		Assert.AreEqual(1, unscoped.GetLineSpan().StartLinePosition.Line);
		Assert.AreEqual(2, scoped.GetLineSpan().StartLinePosition.Line);
	}

	private const string CompoundNames = """
		{"units":[
		{"name":"SquareMeter","base":"Second"},
		{"name":"Meter","base":"Second"}
		]}
		""";

	[TestMethod]
	public void FindLocationSkipsALongerNameThatContainsTheNeedle()
	{
		MetadataFile file = new("units.json", CompoundNames, SourceText.From(CompoundNames), "/repo/units.json");

		Location location = file.FindLocation("Meter");

		Assert.AreEqual(2, location.GetLineSpan().StartLinePosition.Line);
		Assert.AreEqual("Meter", CompoundNames.Substring(location.SourceSpan.Start, location.SourceSpan.Length));
		Assert.AreEqual('"', CompoundNames[location.SourceSpan.Start - 1]);
	}

	[TestMethod]
	public void ScopedFindLocationSkipsALongerNameThatContainsTheAnchor()
	{
		MetadataFile file = new("units.json", CompoundNames, SourceText.From(CompoundNames), "/repo/units.json");

		Location location = file.FindLocation("Meter", "Second");

		Assert.AreEqual(2, location.GetLineSpan().StartLinePosition.Line);
		Assert.AreEqual("Second", CompoundNames.Substring(location.SourceSpan.Start, location.SourceSpan.Length));
	}

	[TestMethod]
	public void FindLocationStillFindsTextThatIsNotAWholeString()
	{
		const string text = """{"things":[{"name":"Alpha","size":12345}]}""";
		MetadataFile file = new("things.json", text, SourceText.From(text), "/repo/things.json");

		Location location = file.FindLocation("2345");

		Assert.AreEqual("2345", text.Substring(location.SourceSpan.Start, location.SourceSpan.Length));
	}

	[TestMethod]
	public void ScopedFindLocationFallsBackWhenTheAnchorIsAbsent()
	{
		MetadataFile file = Create();

		Location scoped = file.FindLocation("no such anchor", "Alpha");

		Assert.AreEqual(file.FindLocation("Alpha"), scoped);
	}

	[TestMethod]
	public void ScopedFindLocationFallsBackWhenTheNeedleIsOnlyBeforeTheAnchor()
	{
		MetadataFile file = Create();

		Location scoped = file.FindLocation("Beta", "Alpha");

		Assert.AreEqual(file.FindLocation("Alpha"), scoped);
	}

	private const string NeedleFirst = """
		{"units":[
		{"base":"Meter","name":"Foot"},
		{"base":"Meter","name":"Yard"}
		]}
		""";

	[TestMethod]
	public void ScopedFindLocationPicksTheAnchorsEntryWhenTheNeedleIsWrittenFirst()
	{
		MetadataFile file = new("units.json", NeedleFirst, SourceText.From(NeedleFirst), "/repo/units.json");

		Location location = file.FindLocation("Foot", "Meter");

		Assert.AreEqual(1, location.GetLineSpan().StartLinePosition.Line);
		Assert.AreEqual("Meter", NeedleFirst.Substring(location.SourceSpan.Start, location.SourceSpan.Length));
	}

	[TestMethod]
	public void ScopedFindLocationPicksTheAnchorsEntryOverAnEarlierOne()
	{
		const string text = """
			{"units":[
			{"base":"Meter","name":"Inch"},
			{"base":"Meter","name":"Foot"}
			]}
			""";
		MetadataFile file = new("units.json", text, SourceText.From(text), "/repo/units.json");

		Location location = file.FindLocation("Foot", "Meter");

		Assert.AreEqual(2, location.GetLineSpan().StartLinePosition.Line);
	}

	[TestMethod]
	public void ScopedFindLocationSkipsNestedObjectsAndBracesInStringsBeforeTheAnchor()
	{
		const string text = """
			{"units":[
			{"base":"Meter","name":"Inch"},
			{"base":"Meter","note":"a } and a {","extra":{"k":"v"},"name":"Foot"}
			]}
			""";
		MetadataFile file = new("units.json", text, SourceText.From(text), "/repo/units.json");

		Location location = file.FindLocation("Foot", "Meter");

		Assert.AreEqual(2, location.GetLineSpan().StartLinePosition.Line);
	}

	[TestMethod]
	public void ScopedFindLocationPrefersAnExactMatchBeforeTheAnchorOverASubstringAfterIt()
	{
		const string text = """[{"base":"Meter","name":"Foot","alias":"SquareMeter"}]""";
		MetadataFile file = new("units.json", text, SourceText.From(text), "/repo/units.json");

		Location location = file.FindLocation("Foot", "Meter");

		Assert.AreEqual(text.IndexOf("\"Meter\"", StringComparison.Ordinal) + 1, location.SourceSpan.Start);
		Assert.AreEqual(5, location.SourceSpan.Length);
	}

	[TestMethod]
	public void ScopedFindLocationPrefersAnExactMatchAnywhereOverASubstringInALaterEntry()
	{
		const string text = """[{"name":"Meter"},{"name":"Foot","base":"Yard"},{"name":"SquareMeter"}]""";
		MetadataFile file = new("units.json", text, SourceText.From(text), "/repo/units.json");

		Location location = file.FindLocation("Foot", "Meter");

		Assert.AreEqual(text.IndexOf("\"Meter\"", StringComparison.Ordinal) + 1, location.SourceSpan.Start);
		Assert.AreEqual(5, location.SourceSpan.Length);
	}

	[TestMethod]
	public void ScopedFindLocationFallsBackToASubstringInTheAnchorsEntry()
	{
		const string text = """[{"name":"Inch","alias":"SquareMeter"},{"name":"Foot","alias":"SquareMeter"}]""";
		MetadataFile file = new("units.json", text, SourceText.From(text), "/repo/units.json");

		Location location = file.FindLocation("Foot", "Meter");

		int expected = text.LastIndexOf("Meter", StringComparison.Ordinal);
		Assert.AreEqual(expected, location.SourceSpan.Start);
		Assert.AreEqual(5, location.SourceSpan.Length);
	}

	private const string EscapedValues = """
		{
		  "things": [
		    { "name": "Alpha", "pattern": "C:\\temp" },
		    { "name": "Caf\u00e9" },
		    { "name": "say \"hi\"" },
		    { "name": "\u03A9\u00B7m\u00b2", "pattern": "C:\\temp" }
		  ]
		}
		""";

	private static MetadataFile CreateEscaped() =>
		new("things.json", EscapedValues, SourceText.From(EscapedValues), "/repo/things.json");

	private static string TextAt(Location location) =>
		EscapedValues.Substring(location.SourceSpan.Start, location.SourceSpan.Length);

	[TestMethod]
	public void FindLocationFindsAValueWrittenWithAnEscapedBackslash()
	{
		MetadataFile file = CreateEscaped();

		Location location = file.FindLocation(@"C:\temp");

		Assert.AreEqual(2, location.GetLineSpan().StartLinePosition.Line);
		Assert.AreEqual(@"C:\\temp", TextAt(location));
	}

	[TestMethod]
	public void FindLocationFindsAValueWrittenWithAnEscapedQuote()
	{
		MetadataFile file = CreateEscaped();

		Location location = file.FindLocation("say \"hi\"");

		Assert.AreEqual(4, location.GetLineSpan().StartLinePosition.Line);
		Assert.AreEqual(@"say \""hi\""", TextAt(location));
	}

	[TestMethod]
	public void FindLocationFindsAValueWrittenWithLowercaseUnicodeEscapes()
	{
		MetadataFile file = CreateEscaped();

		Location location = file.FindLocation("Café");

		Assert.AreEqual(3, location.GetLineSpan().StartLinePosition.Line);
		Assert.AreEqual(@"Caf\u00e9", TextAt(location));
	}

	[TestMethod]
	public void FindLocationFindsAValueWrittenWithMixedCaseUnicodeEscapes()
	{
		MetadataFile file = CreateEscaped();

		Location location = file.FindLocation("Ω·m²");

		Assert.AreEqual(5, location.GetLineSpan().StartLinePosition.Line);
		Assert.AreEqual(@"\u03A9\u00B7m\u00b2", TextAt(location));
	}

	[TestMethod]
	public void ScopedFindLocationFindsAnEscapedNeedleInTheAnchorsEntry()
	{
		MetadataFile file = CreateEscaped();

		Location location = file.FindLocation("Ω·m²", @"C:\temp");

		Assert.AreEqual(5, location.GetLineSpan().StartLinePosition.Line);
		Assert.AreEqual(@"C:\\temp", TextAt(location));
	}

	[TestMethod]
	public void ScopedFindLocationFindsAPlainNeedleAfterAnEscapedAnchor()
	{
		MetadataFile file = CreateEscaped();

		Location location = file.FindLocation("Alpha", @"C:\temp");

		Assert.AreEqual(2, location.GetLineSpan().StartLinePosition.Line);
		Assert.AreEqual(@"C:\\temp", TextAt(location));
	}

	[TestMethod]
	public void FindLocationIgnoresAQuoteInsideAComment()
	{
		const string text = """
			{
			  // the "old" name
			  "name": "old"
			}
			""";
		MetadataFile file = new("things.json", text, SourceText.From(text), "/repo/things.json");

		Location location = file.FindLocation("old");

		Assert.AreEqual(2, location.GetLineSpan().StartLinePosition.Line);
	}

	[TestMethod]
	public void ScopedFindLocationIgnoresALoneQuoteInALineCommentBetweenEntries()
	{
		const string text = """
			{
			 "things": [
			  { "base": "Meter", "name": "Foot" },
			  // Yard: 3 ft, not "Rod
			  { "base": "Meter", "name": "Yard" },
			  { "base": "Meter", "name": "Rod" }
			 ]
			}
			""";
		MetadataFile file = new("things.json", text, SourceText.From(text), "/repo/things.json");

		Location location = file.FindLocation("Yard", "Meter");

		Assert.AreEqual(4, location.GetLineSpan().StartLinePosition.Line);
	}

	[TestMethod]
	public void FindLocationSkipsANeedleQuotedInALineComment()
	{
		const string text = """
			{
			 // "Metre" is the British spelling
			 "things": [ { "name": "Metre" } ]
			}
			""";
		MetadataFile file = new("things.json", text, SourceText.From(text), "/repo/things.json");

		Location location = file.FindLocation("Metre");

		Assert.AreEqual(2, location.GetLineSpan().StartLinePosition.Line);
	}

	[TestMethod]
	public void FindLocationSkipsANeedleQuotedInABlockComment()
	{
		const string text = """
			{
			 /* "Metre" is the
			    British spelling, not "Meter */
			 "things": [ { "name": "Metre" } ]
			}
			""";
		MetadataFile file = new("things.json", text, SourceText.From(text), "/repo/things.json");

		Location location = file.FindLocation("Metre");

		Assert.AreEqual(3, location.GetLineSpan().StartLinePosition.Line);
	}

	[TestMethod]
	public void ScopedFindLocationIgnoresAQuoteInABlockCommentBetweenEntries()
	{
		const string text = """
			{
			 "things": [
			  { "base": "Meter", "name": "Foot" },
			  /* Yard: 3 ft, not "Rod */
			  { "base": "Meter", "name": "Yard" },
			  { "base": "Meter", "name": "Rod" }
			 ]
			}
			""";
		MetadataFile file = new("things.json", text, SourceText.From(text), "/repo/things.json");

		Location location = file.FindLocation("Yard", "Meter");

		Assert.AreEqual(4, location.GetLineSpan().StartLinePosition.Line);
	}

	[TestMethod]
	public void ScopedFindLocationScopesToTheEntryHoldingAnAnchorFoundOnlyInAComment()
	{
		const string text = """
			{
			 "things": [
			  { "base": "Meter", "name": "Foot" },
			  { "base": "Meter", /* imperial */ "name": "Yard" },
			  { "base": "Meter", "name": "Rod" }
			 ]
			}
			""";
		MetadataFile file = new("things.json", text, SourceText.From(text), "/repo/things.json");

		Location location = file.FindLocation("imperial", "Meter");

		Assert.AreEqual(3, location.GetLineSpan().StartLinePosition.Line);
	}

	[TestMethod]
	public void ScopedFindLocationSearchesForwardFromAnAnchorInACommentBeforeTheRoot()
	{
		const string text = """
			// imperial units
			{
			 "things": [ { "name": "Meter" } ]
			}
			""";
		MetadataFile file = new("things.json", text, SourceText.From(text), "/repo/things.json");

		Location location = file.FindLocation("imperial", "Meter");

		Assert.AreEqual(2, location.GetLineSpan().StartLinePosition.Line);
	}

	[TestMethod]
	public void ScopedFindLocationReturnsNoneForAnEmptyNeedle()
	{
		MetadataFile file = Create();

		Assert.AreEqual(Location.None, file.FindLocation("things", ""));
	}

	[TestMethod]
	public void DeserializeReadsPropertiesCaseInsensitively()
	{
		MetadataFile file = Create();

		ThingsMetadata? metadata = file.Deserialize<ThingsMetadata>(default, TestDiagnostics.MetadataParseFailed);

		Assert.IsNotNull(metadata);
		Assert.AreEqual(2, metadata.Things.Count);
		Assert.AreEqual("Alpha", metadata.Things[0].Name);
	}

	[TestMethod]
	public void FileNameAndTextAreWhatWasSupplied()
	{
		MetadataFile file = Create();

		Assert.AreEqual("things.json", file.FileName);
		Assert.AreEqual(Json, file.Text);
	}

	[TestMethod]
	public void MetadataSetReturnsNullForAFileItDoesNotHold()
	{
		MetadataSet set = new(new Dictionary<string, MetadataFile>());

		Assert.IsNull(set["absent.json"]);
	}

	[TestMethod]
	public void MetadataSetReturnsTheFileItHolds()
	{
		MetadataFile file = Create();
		MetadataSet set = new(new Dictionary<string, MetadataFile> { ["things.json"] = file });

		Assert.AreSame(file, set["things.json"]);
	}

	[TestMethod]
	public void MetadataSetRejectsNull() =>
		Assert.ThrowsExactly<ArgumentNullException>(() => new MetadataSet(null!));

	[TestMethod]
	[DataRow("\r")]
	[DataRow("\n")]
	[DataRow("\r\n")]
	public void FindLocationRespectsTheEndOfALineComment(string newline)
	{
		string text = "{" + newline + "  // previous Alpha" + newline + "  \"name\": \"Alpha\"" + newline + "}";
		using System.Text.Json.JsonDocument parsed = System.Text.Json.JsonDocument.Parse(
			text,
			new System.Text.Json.JsonDocumentOptions { CommentHandling = System.Text.Json.JsonCommentHandling.Skip });
		Assert.AreEqual("Alpha", parsed.RootElement.GetProperty("name").GetString());
		MetadataFile file = Create(text);

		Location location = file.FindLocation("Alpha");

		Assert.AreEqual(text.LastIndexOf("Alpha", StringComparison.Ordinal), location.SourceSpan.Start);
	}
}
