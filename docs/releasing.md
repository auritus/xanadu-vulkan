# Versioning and releases

## Version scheme

The package version is the Vulkan-Headers version plus a revision of these bindings. It is not stored in the
repository: CI takes it from the release tag, a local build sets it with `-p:Version=...` and otherwise gets `0.0.0.0`.

| Version | Meaning |
| --- | --- |
| `1.4.369.1` | first release from Vulkan-Headers 1.4.369 |
| `1.4.369.2` | fixes or improvements to the bindings, same headers |
| `1.4.370.1` | first release from Vulkan-Headers 1.4.370 (the revision starts at 1 again) |

The version shows which Vulkan API a package covers, not whether the C# API changed. Breaking changes of the
bindings are listed in the release notes. CI fails if the first three parts of the tag do not match the Vulkan-Headers
submodule, so a header update cannot be released under the old version.

## Releasing

1. Tag the commit to release with `v` plus the version and push the tag:
   ```
   git tag v1.4.369.2
   git push origin v1.4.369.2
   ```
2. CI runs all jobs (see [ci.md](ci.md)) and packs the version from the tag; then the publish job pushes the
   package to nuget.org and creates a GitHub release with the packages attached.

Pushes and pull requests without a tag pack `0.0.0.0`, which is never published.

## One-time setup

- **nuget.org**: create a Trusted Publishing policy for this repository, workflow `ci.yml` and environment `nuget`.
- **GitHub**: create the environment `nuget` (optionally with required reviewers) and the repository secret
  `NUGET_USER` with your nuget.org user name (not your e-mail address).

No API key is stored: the publish job exchanges GitHub's OIDC token for a short-lived nuget.org key.

## Testing the package locally

```
dotnet pack src/Xanadu.Graphics.Vulkan.Bindings --configuration Release --output artifacts/packages -p:Version=1.4.369.1
dotnet restore tests/Xanadu.Graphics.Vulkan.PackageTest -p:BindingsVersion=1.4.369.1
dotnet run --project tests/Xanadu.Graphics.Vulkan.PackageTest --no-restore --framework net10.0 -p:BindingsVersion=1.4.369.1
```

The package test project is not part of the solution; its `nuget.config` takes the bindings from
`artifacts/packages`.
