# Working on Imazeo for .NET

This repository builds the independent [Imazeo NuGet package](https://www.nuget.org/packages/Imazeo). Keep the SDK restricted to project API-key operations in API v1. Exclude customer and admin sessions.

- Check the reviewed contract, controllers and request validators before changing a method. Keep existing public overloads compatible.
- Refresh [the contract snapshot](openapi/README.md) and exercise changed operations through the offline HTTP handler in [ContractTests.cs](tests/Imazeo.Tests/ContractTests.cs).
- Keep API keys and document contents out of source, logs, query parameters and saved request snapshots. Use real public links and runnable examples.
- Run the [verification steps](RELEASE.md#verify-the-package) before proposing a release. Keep the [guide](GUIDE.md) and examples in sync with the source. Record published versions in the [changelog](CHANGELOG.md).
- Publishing requires explicit maintainer approval. Use the version sync hook and NuGet Trusted Publishing described in [RELEASE.md](RELEASE.md). Never commit registry credentials.
