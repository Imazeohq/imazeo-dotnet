# Project API contract

[backend.json](backend.json) contains operations that accept `X-API-Key` at the API-key context or project routes, plus their referenced schemas. [contract-meta.json](contract-meta.json) records the SDK version, review date and SHA-256 of the UTF-8 snapshot with LF line endings.

To refresh, run `node scripts/sync-contract.mjs` from the repository root with two arguments, the path to a reviewed OpenAPI JSON export and the review date in `YYYY-MM-DD` format. The script keeps the project key security scheme, removes duplicate header declarations and excludes unrelated schemas.

Inspect changes to required fields, media types, query parameters, enums and response envelopes. Compare multipart encodings and conditional requirements with the controller validators. Update the SDK, [offline contract tests](../tests/Imazeo.Tests/ContractTests.cs) and [guide](../GUIDE.md) together. Run [package verification](../RELEASE.md#verify-the-package) after each refresh.
