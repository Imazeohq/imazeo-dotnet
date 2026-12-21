# Releasing Imazeo for .NET

The [repository](https://github.com/Imazeohq/imazeo-dotnet) produces the [Imazeo NuGet package](https://www.nuget.org/packages/Imazeo). A package version is immutable. Choose a new SemVer for every release.

## Verify the package

GitHub Actions runs **SDK verification** on pull requests and regular pushes to `main`. To repeat the checks locally, run these commands at the repository root with Python 3 and the .NET 8 SDK. Use `python3` where that is the interpreter name.

```sh
python scripts/check-release.py
dotnet test tests/Imazeo.Tests/Imazeo.Tests.csproj -c Release --warnaserror
dotnet list package --vulnerable --include-transitive
dotnet pack src/Imazeo/Imazeo.csproj -c Release -o artifacts
python scripts/check-package.py artifacts
```

Review dependency findings. The contract tests use simulated responses. The package check verifies the bundled documents and OpenAPI files, builds the console projects and compiles the public C# snippets against the packed assembly. It does not execute the examples or require an API key.

## Trusted Publishing

Configure the nuget.org policy for owner `Imazeohq`, repository `imazeo-dotnet`, workflow `publish.yml` and package `Imazeo`. Leave the environment blank for the current workflow. Set the GitHub Actions secret `NUGET_USER` to the NuGet profile username. The workflow exchanges a GitHub identity token for a short-lived publishing key.

## Create an approved release

Confirm **SDK verification** passed for the reviewed changes. Use a clean `main` checkout with its upstream configured. Local releases require Git, Node.js, npm and Python 3. The .NET SDK runs in GitHub Actions. Authenticate for Git push and GitHub Releases.

```powershell
npm ci
$env:RELEASE_MODE = "true"
npm run release
```

The release script checks the branch and invokes release-it to validate the release metadata. Select the version and review the prompts. The bump hook synchronizes `package.json`, `Imazeo.csproj`, `ImazeoVersion.cs` and `openapi/contract-meta.json`, then validates the metadata again. Review the release commit and tag before confirming the push.

Pushing the version tag triggers **Publish NuGet**. The workflow checks that the tag matches the package, tests the SDK and validates the package before login. To retry a failed run, use the same reviewed tag after resolving the failure. Confirm the version, README and package contents on NuGet and update the [changelog](CHANGELOG.md).
