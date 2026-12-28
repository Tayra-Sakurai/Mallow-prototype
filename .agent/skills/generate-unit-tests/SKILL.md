---
name: generate-unit-tests
description: Generate specification-based MSTest unit tests for Mallow's WinUI 3 backend class library (MVVM, EF Core SQLite, OATH-TOTP) using standard libraries and deterministic internal time overloads without overfitting.
---

# Mallow Backend Unit Test Generation Skill

When asked to create or update unit tests for the backend class library, follow this strict three-step workflow to prevent overfitting to internal implementation details.

## Step 1: Specification Extraction (Isolate Implementation Details)
1. **Do not inspect general implementation bodies first.** Read only:
   - Public interfaces (`I*`), public class signatures, constructors, properties, events, and XML doc comments.
   - Deterministic `internal` time-accepting overloads (methods taking `DateTimeOffset` for TOTP calculations).
   - Domain models, EF Core entities, and DTOs.
   - Relevant specifications (e.g., RFC 6238 / RFC 4226 for OATH-TOTP, `otpauth://` URI format).
2. Present a concise **Test Case Matrix** in Markdown before writing code (unless the user explicitly asks to skip straight to code):
   - **Happy Path**: Standard inputs, `otpauth://` parsing, and official RFC 6238 TOTP vectors via `internal` timestamp overloads.
   - **Boundary Values**: `null`, empty strings/collections, zero/negative numbers, TOTP time-step rollovers (e.g., `t = 29s` vs `30s`), and digit lengths (6 vs 8 digits).
   - **Error & Cancellation Cases**: Invalid `otpauth://` URIs, malformed Base32 secrets, SQLite constraint violations, and `CancellationToken` cancellation.
   - **MVVM Behavior (for ViewModels)**: `PropertyChanged` notifications for specific property names, `ObservableCollection` updates, and `RelayCommand` `CanExecute` states.

## Step 2: Test & Test-Double Implementation
Generate tests in `Mallow.Test` adhering to all project constraints:

1. **Test Doubles (`Fakes/` and `Stubs/`)**:
   - Place stateful test doubles in `Mallow.Test/Fakes/<MirroredNamespacePath>/Fake*.cs` and minimal/no-op doubles in `Mallow.Test/Stubs/<MirroredNamespacePath>/Stub*.cs`.
   - Reuse existing fakes/stubs in those directories before creating new ones.
2. **EF Core SQLite In-Memory Setup**:
   - When testing database operations, open an in-memory `SqliteConnection("DataSource=:memory:")`, ensure schema creation (`EnsureCreated()`), and dispose of the connection cleanly in `[TestCleanup]`.
3. **Testing Time-Sensitive TOTP Logic**:
   - Keep `DateTimeOffset.UtcNow` untouched in public production methods.
   - If a time-dependent method lacks an `internal` `DateTimeOffset`-accepting overload, propose extracting one (with `[assembly: InternalsVisibleTo("Mallow.Test")]` in the backend library) so tests remain 100% deterministic without sacrificing runtime speed.
   - Validate TOTP outputs using RFC 6238 test vectors via `[DataTestMethod]` and `[DataRow]`.
4. **Anti-Overfitting Self-Check**:
   - [ ] Uses only `Microsoft.VisualStudio.TestTools.UnitTesting` and .NET 11 standard libraries (no external NuGet packages).
   - [ ] Accesses `internal` members **only** for deterministic timestamp overloads; does not test other internal helpers or use reflection on private fields.
   - [ ] Asserts specification-defined outcomes rather than mirroring current implementation bugs.
   - [ ] Follows `MethodName_Condition_ExpectedBehavior` naming and AAA comments.

## Step 3: Mutation-Style Self-Review
At the end of your response, list **2–3 concrete hypothetical bugs** in the production class that this test suite would catch (turn Red). Verify that every listed bug would genuinely fail at least one assertion in the generated tests.
