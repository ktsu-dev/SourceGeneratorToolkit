## v1.5.2-pre.2 (prerelease)

Changes since v1.5.2-pre.1:

- Bump Polyfill from 12.1.0 to 12.2.0 (dependabot[bot])
- Pin ktsu SDKs to one version (github-actions[bot])

## v1.5.2-pre.1 (prerelease)

Changes since v1.5.1:

- Bump the ktsu group with 10 updates (dependabot[bot])
- Bump the system group with 1 update (dependabot[bot])

## v1.5.1 (patch)

Changes since v1.5.0:

- Prefer an exact match in any scope range over a substring in an earlier one [patch] (Claude)
- Cover a scoped lookup whose anchor is found only inside a comment [patch] (Claude)
- Skip comments when finding a scoped lookup's enclosing entry [patch] (Claude)
- [patch] Compile against the System.Collections.Immutable the Roslyn floor references (Claude)

## v1.5.1-pre.2 (prerelease)

Changes since v1.5.1-pre.1:

- Bump Polyfill from 12.0.0 to 12.1.0 (dependabot[bot])

## v1.5.1-pre.1 (prerelease)

Changes since v1.5.0:

- Bump the ktsu group with 1 update (dependabot[bot])

## v1.5.0 (minor)

Changes since v1.4.0:

- Write no namespace for a whitespace Namespace below C# 10 [patch] (Claude)
- Report unknown and repeated metadata keys instead of skipping them [minor] (Claude)
- Drop System.Text.Json's 0-based position from located parse-failure messages [patch] (Claude)
- ci: call the shared Update SDKs workflow instead of the inline script (#94) (matt-edmondson)
- Pin System.Text.Json to 10.0.16 and enable transitive pinning (#91) (matt-edmondson)
- Merge upstream main while preserving Roslyn 4.8 compatibility ([@Boulea7](https://github.com/Boulea7))
- Find metadata values the file writes with JSON escapes [patch] (#76) (matt-edmondson)
- Keep a file's assembly attributes and comments below C# 10 [patch] (#79) (matt-edmondson)
- Preserve Roslyn 4.8 compatibility (boulea7)

## v1.4.4-pre.2 (prerelease)

Changes since v1.4.4-pre.1:

- Bump the ktsu group with 9 updates (dependabot[bot])

## v1.4.4-pre.1 (prerelease)

Changes since v1.4.3:

- Bump the ktsu group with 1 update (dependabot[bot])

## v1.4.3 (patch)

Changes since v1.4.2:

- ci: call the shared Update SDKs workflow instead of the inline script (#94) (matt-edmondson)

## v1.4.2 (patch)

Changes since v1.4.1:

- Pin System.Text.Json to 10.0.16 and enable transitive pinning (#91) (matt-edmondson)
- Merge upstream main while preserving Roslyn 4.8 compatibility ([@Boulea7](https://github.com/Boulea7))
- Preserve Roslyn 4.8 compatibility (boulea7)

## v1.4.2-pre.1 (prerelease)

Changes since v1.4.1:

- Bump Polyfill from 11.4.5 to 12.0.0 (dependabot[bot])

## v1.4.1 (patch)

Changes since v1.4.0:

- Find metadata values the file writes with JSON escapes [patch] (#76) (matt-edmondson)
- Keep a file's assembly attributes and comments below C# 10 [patch] (#79) (matt-edmondson)

## v1.4.1-pre.1 (prerelease)

Changes since v1.4.0:

- Bump MSTest.Sdk from 4.5.2 to 4.5.3 (dependabot[bot])
- Bump the ktsu group with 10 updates (dependabot[bot])

## v1.4.0 (minor)

Changes since v1.3.0:

- Read metadata comments and trailing commas, and let a generator set its JSON options [minor] (#69) (matt-edmondson)

## v1.3.0 (minor)

Changes since v1.2.0:

- Point scoped FindLocation at the anchor's own entry when the needle is written first [patch] (#67) (matt-edmondson)
- Refuse a diagnostic catalogue the built-in descriptors weren't allocated from [patch] (#70) (matt-edmondson)
- Write a block-scoped namespace for consumers below C# 10 [minor] (#72) (matt-edmondson)
- Add a SessionStart hook for Claude Code cloud sessions (#52) (matt-edmondson)
- Report same-named metadata files whose contents differ [patch] (#64) (matt-edmondson)
- Report any exception from model code instead of crashing the generator [patch] (#65) (matt-edmondson)
- Find a whole JSON string before a substring in FindLocation [patch] (#63) (matt-edmondson)
- Locate a parse failure in a CR-only metadata file on its real line [patch] (#62) (matt-edmondson)
- Leave #nullable enable out of headers for consumers below C# 8 [minor] (#61) (matt-edmondson)
- Say what a null copyright leaves out of the header (Claude)
- Enable nullable in every generated file's header [patch] (Claude)
- Split a copyright at NEL, LINE SEPARATOR and PARAGRAPH SEPARATOR too [patch] (Claude)
- Report malformed metadata JSON at the line it breaks on [patch] (Claude)
- Opt the analyzer assembly out of KTSU0008 (Claude)
- Move GuardedPairGenerator beside ResilientPairGenerator (matt-edmondson)
- fix: give MetadataFile value equality so unchanged metadata stays cached [patch] (matt-edmondson)
- fix: report a model constructor's ArgumentException as a parse failure [patch] (matt-edmondson)
- fix: comment every line of a multi-line copyright in the file header [patch] (matt-edmondson)
- Move CI onto the shared ci-shared.yml pipeline (Claude)
- fix: report an empty metadata file as unparseable, not missing [patch] (Claude)

## v1.2.8 (patch)

Changes since v1.2.7:

- Say what a null copyright leaves out of the header (Claude)
- Enable nullable in every generated file's header [patch] (Claude)
- Split a copyright at NEL, LINE SEPARATOR and PARAGRAPH SEPARATOR too [patch] (Claude)

## v1.2.8-pre.2 (prerelease)

Changes since v1.2.8-pre.1:

- Bump MSTest.Sdk from 4.5.1 to 4.5.2 (dependabot[bot])

## v1.2.8-pre.1 (prerelease)

Changes since v1.2.7:

- Bump the system group with 2 updates (dependabot[bot])

## v1.2.7 (patch)

Changes since v1.2.6:

- Report malformed metadata JSON at the line it breaks on [patch] (Claude)

## v1.2.7-pre.3 (prerelease)

Changes since v1.2.7-pre.2:

- Bump Polyfill from 11.4.3 to 11.4.5 (dependabot[bot])
- Bump the system group with 2 updates (dependabot[bot])

## v1.2.7-pre.2 (prerelease)

Changes since v1.2.7-pre.1:

- Bump the ktsu group with 1 update (dependabot[bot])

## v1.2.7-pre.1 (prerelease)

Changes since v1.2.6:

- Bump MSTest.Sdk from 4.4.1 to 4.5.1 (dependabot[bot])
- Bump the ktsu group with 1 update (dependabot[bot])

## v1.2.6 (patch)

Changes since v1.2.5:

- Opt the analyzer assembly out of KTSU0008 (Claude)

## v1.2.5 (patch)

Changes since v1.2.4:

- fix: give MetadataFile value equality so unchanged metadata stays cached [patch] (matt-edmondson)

## v1.2.4 (patch)

Changes since v1.2.3:

- Move GuardedPairGenerator beside ResilientPairGenerator (matt-edmondson)
- fix: report a model constructor's ArgumentException as a parse failure [patch] (matt-edmondson)

## v1.2.4-pre.1 (prerelease)

Changes since v1.2.3:

- Bump Polyfill from 11.4.1 to 11.4.3 (dependabot[bot])

## v1.2.3 (patch)

Changes since v1.2.2:

- fix: comment every line of a multi-line copyright in the file header [patch] (matt-edmondson)

## v1.2.2 (patch)

Changes since v1.2.1:

- Move CI onto the shared ci-shared.yml pipeline (Claude)

## v1.2.2-pre.1 (prerelease)

Changes since v1.2.1:

- Bump Polyfill from 11.4.0 to 11.4.1 (dependabot[bot])

## v1.2.1 (patch)

Changes since v1.2.0:

- fix: report an empty metadata file as unparseable, not missing [patch] (Claude)

## v1.2.0 (minor)

Changes since v1.1.0:

- Make ReusesCachedOutputOnRerun detect a non-incremental generator (Claude)

## v1.1.0 (minor)

Changes since v1.0.0:

- Reject a reused diagnostic number in DiagnosticCatalog (Claude)
- Gate Dependabot auto-merge on CI actually being green (Claude)
- test: cover the InvalidOperationException path in Deserialize [patch] (Claude)
- fix: report a diagnostic for metadata shapes System.Text.Json cannot construct [patch] (Claude)
- ci: adopt the consolidated .NET workflow [patch] (Claude)

## v1.0.11 (patch)

Changes since v1.0.10:

- Bump Polyfill from 11.3.0 to 11.4.0 (dependabot[bot])
- Bump the ktsu group with 10 updates (dependabot[bot])

## v1.0.10 (patch)

Changes since v1.0.9:

- Bump the ktsu group with 10 updates (dependabot[bot])

## v1.0.9 (patch)

Changes since v1.0.8:

- Bump the ktsu group with 1 update (dependabot[bot])

## v1.0.8 (patch)

Changes since v1.0.7:

- Bump ktsu.CodeBlocker and 9 others (dependabot[bot])
- Bump MSTest.Sdk from 4.4.0 to 4.4.1 (dependabot[bot])

## v1.0.7 (patch)

Changes since v1.0.6:

- Gate Dependabot auto-merge on CI actually being green (Claude)

## v1.0.6 (patch)

Changes since v1.0.5:

- Bump the ktsu group with 1 update (dependabot[bot])

## v1.0.5 (patch)

Changes since v1.0.4:

- Bump the ktsu group with 10 updates (dependabot[bot])

## v1.0.4 (patch)

Changes since v1.0.3:

- test: cover the InvalidOperationException path in Deserialize [patch] (Claude)
- fix: report a diagnostic for metadata shapes System.Text.Json cannot construct [patch] (Claude)

## v1.0.3 (patch)

Changes since v1.0.2:

- ci: adopt the consolidated .NET workflow [patch] (Claude)

## v1.0.2 (patch)

Changes since v1.0.1:

- Bump Polyfill from 11.2.0 to 11.3.0 (dependabot[bot])

## v1.0.1 (patch)

Changes since v1.0.0:

- Bump the system group with 2 updates (dependabot[bot])

## v1.0.0 (major)

- feat: extract the reusable source-generator infrastructure from Semantics [minor] (matt-edmondson)

