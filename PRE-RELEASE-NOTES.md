# Pre-Release Checklist

Items that are acceptable in local/pre-release state but must be addressed before any production deployment.

---

## Security

### Hardcoded database credentials (TeamService)
**Files:**
- `TeamService/Infrastructure/Persistence/TeamDbContextDesignTimeFactory.cs` — connection string with `Username=postgres;Password=postgres` hardcoded for EF migrations.
- `TeamService/appsettings.json` — default connection string contains `Password=postgres`.

**Action required before production:**
- Replace hardcoded credentials in the design-time factory with `IConfiguration`-based resolution (environment variable or user secrets).
- Remove the password from `appsettings.json`; use `appsettings.Development.json` (git-ignored) for local dev and a secrets manager / environment variable for deployed environments.

### No file upload size limit (ImportService)
**File:** `ImportService/Presentation/Endpoints/ImportJobEndpoints.cs`

The CSV upload endpoint accepts `IFormFile` with no maximum size check. A very large upload will be read into memory before any validation fires.

**Action required before production:**
- Configure `FormOptions.MultipartBodyLengthLimit` in `Program.cs` (e.g., 50 MB).
- Add a file length guard in `UploadImportFileValidator`: `RuleFor(c => c.CsvStream).Must(s => s.Length <= MaxCsvSizeBytes)`.
