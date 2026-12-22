// Copyright (c) 2023-2026 ktsu-dev contributors

namespace ktsu.SourceGeneratorToolkit.Test;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Microsoft.CodeAnalysis;

/// <summary>
/// The toolkit runs inside the compiler, which supplies Roslyn and the assemblies Roslyn is built on
/// at its own versions. A reference to a newer version than the floor's own Roslyn uses cannot be
/// satisfied by an older host, so the generator fails to load (CS8784) and emits nothing.
/// </summary>
[TestClass]
public sealed class CompilerHostCompatibilityTests
{
	private static readonly Version RoslynFloor = new(4, 8, 0, 0);

	private static AssemblyName[] ToolkitReferences => typeof(GeneratorBase).Assembly.GetReferencedAssemblies();

	[TestMethod]
	public void ReferencesRoslynAtTheCompatibilityFloor()
	{
		AssemblyName roslyn = ToolkitReferences.Single(r => r.Name == "Microsoft.CodeAnalysis");

		Assert.AreEqual(RoslynFloor, roslyn.Version);
	}

	[TestMethod]
	public void ReferencesNothingNewerThanTheFloorRoslynItselfReferences()
	{
		// The test project pins Microsoft.CodeAnalysis to the floor with VersionOverride, so this is
		// the assembly a host at the floor carries, with the dependency versions it brings along.
		Assembly floorRoslyn = typeof(Compilation).Assembly;
		Assert.AreEqual(RoslynFloor, floorRoslyn.GetName().Version);

		Dictionary<string, Version> hostSupplied = floorRoslyn.GetReferencedAssemblies()
			.Where(r => r.Name is not null && r.Version is not null)
			.ToDictionary(r => r.Name!, r => r.Version!, StringComparer.Ordinal);

		List<string> tooNew = [.. ToolkitReferences
			.Where(r => r.Name is not null && r.Version is not null
				&& hostSupplied.TryGetValue(r.Name, out Version? supplied) && r.Version > supplied)
			.Select(r => $"{r.Name} {r.Version} (Roslyn {RoslynFloor} supplies {hostSupplied[r.Name!]})")];

		Assert.AreEqual(0, tooNew.Count, "Referenced above the compiler host's version: " + string.Join(", ", tooNew));
	}

	[TestMethod]
	public void ReferencesSystemCollectionsImmutable()
	{
		// Guards the test above against passing vacuously: ImmutableArray is in the toolkit's public
		// surface, so the reference must be there to be compared.
		Assert.IsTrue(ToolkitReferences.Any(r => r.Name == "System.Collections.Immutable"));
	}
}
