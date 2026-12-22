# Continuous integration

[`.github/workflows/ci.yml`](../.github/workflows/ci.yml) runs on every push to `main`, on pull requests, on
release tags and on demand:

| Job | What it checks |
| --- | --- |
| Generated code is current | Regenerates the bindings from the pinned submodule (Windows) and fails if the result differs from the committed files |
| Test | Builds and tests on Linux, Windows and macOS, on .NET 10 and .NET 11 |
| Pack | Packs the bindings: on release tags with the tag's version, checked against Vulkan-Headers; otherwise as `0.0.0.0` |
| Package test | Uses the packed package from a separate application on Linux, Windows and macOS, on both frameworks |
| Publish | Release tags only: pushes to nuget.org and creates the GitHub release (see [releasing.md](releasing.md)) |

The "Generated code is current" job uploads `artifacts/clangsharp.log` when it fails.
