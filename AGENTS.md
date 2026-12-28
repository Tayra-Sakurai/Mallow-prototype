# AGENTS.md

## Project & Layout
- Stack: C#, .NET 11, Windows App SDK, WinUI.
- App project directory: `Mallow/Mallow.csproj`
- Localization resources: `Mallow/Strings/ja-JP/Resources.resw`
- Do not manually edit `bin/`, `obj/`, or compiler-generated XAML/C# files.

## Commands
- Restore: `dotnet restore Mallow.slnx`
- Build: `dotnet build Mallow -c Debug -p:Platform=x64`
- Test: `dotnet test Mallow.Test -c Debug -p:Platform=x64`
- Format check: `dotnet format Mallow.slnx --verify-no-changes`

## WinUI & XAML Guidelines
- Prefer native WinUI 3 controls and built-in `ThemeResource` styling; preserve light, dark, and high-contrast support.
- Put user-facing strings in `.resw` files and wire them via `x:Uid` rather than hardcoding literals.
- Keep `x:Bind` paths strongly typed and verify inherited properties on derived model classes.
- Keep UI thread work light; use `async`/`await` and `DispatcherQueue` safely when updating UI state.

## Code & Repo Conventions
- Follow existing MVVM / service / data-access boundaries; keep changes focused on the task.
- Respect the repository license and do not alter license headers unless asked.
- Update English documentation when behavior or setup steps change.

## Unit Testing Guidelines (`Mallow.Test`)

### Environment & Dependencies
- **Framework**: Use MSTest (`Microsoft.VisualStudio.TestTools.UnitTesting`) and .NET 11 standard libraries only.
- **No Unapproved NuGet Packages**: In accordance with `CONTRIBUTING.md`, do not add external mocking, shimming, or assertion libraries (e.g., Moq, NSubstitute, Harmony, FluentAssertions). Use standard `Assert.*` methods and handwritten test doubles.
- **Test Doubles Structure**: Place reusable test doubles under `Mallow.Test/Fakes/` (stateful lightweight implementations) and `Mallow.Test/Stubs/` (canned-response or no-op implementations). Mirror the exact directory hierarchy of the target backend class library.

### Preventing Overfitting (Specification-First Testing)
- **Test Public Contracts, Not Internals**: Base test cases on interfaces, public method signatures, XML documentation, and domain specifications (e.g., RFC 6238 for OATH-TOTP, `otpauth://` URI schemes).
- **Strict Scope of `InternalsVisibleTo`**: `InternalsVisibleTo("Mallow.Test")` is enabled solely to expose deterministic time-accepting overloads (e.g., `internal string GenerateTotpAt(..., DateTimeOffset timestamp)`). Do **not** test other `internal` helpers, internal state, or private fields via reflection.
- **Database Testing (EF Core + SQLite)**: Do not mock `DbContext` or EF Core repositories. Test data-access logic against a real SQLite in-memory database (`DataSource=:memory:` with an open connection) so schema constraints and queries are verified accurately.
- **MVVM Testing**: For ViewModels, verify observable state changes (`PropertyChanged` event arguments, `ObservableCollection` contents, `ICommand.CanExecute` transitions) rather than internal execution paths. Use a synchronous stub for UI dispatcher abstractions instead of instantiating `DispatcherQueue`.

### Time-Dependent Logic (`DateTimeOffset.UtcNow`)
- **Zero-Overhead Production Clock**: Keep `DateTimeOffset.UtcNow` in public production entry points to preserve hot-path performance. Do not introduce `TimeProvider` or clock-interface abstractions into production signatures.
- **Deterministic `internal` Overloads**: Isolate time-dependent TOTP calculations into `internal` methods accepting an explicit `DateTimeOffset` parameter, and have the public `DateTimeOffset.UtcNow` method delegate directly to it.
- **RFC 6238 Verification**: Test the `internal` timestamp-accepting overloads against official **RFC 6238 test vectors** (e.g., `59s`, `1111111109s`, `1234567890s`, `2000000000s`, `20000000000s`) using `[DataTestMethod]` and `[DataRow]`.

### Naming & Structure
- **Method Naming**: `MethodName_Condition_ExpectedBehavior` (e.g., `GenerateTotpAt_Rfc6238Sha1Vector_ReturnsExpectedCode`).
- **Parameterized Tests**: Use `[DataTestMethod]` and `[DataRow]` for boundary values, URI variations, and RFC test vectors.
- **AAA Pattern**: Clearly separate `// Arrange`, `// Act`, and `// Assert` blocks in every test method.

## Git & Pull Requests
- Create branches using `<type>/<kebab-case-title>`.
- Make commits with following [Conventional Commits](https://www.conventionalcommits.org/).
- Link every PR to an existing, non-duplicate Issue or Discussion (`Closes #<id>` or context link).
- Post brief progress updates during longer tasks and summarize verification commands run.