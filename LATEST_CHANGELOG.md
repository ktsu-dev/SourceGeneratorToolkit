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

