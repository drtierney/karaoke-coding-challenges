# Repository Development Conventions

## Purpose

This document defines the development and naming conventions used within the C# Karaoke Challenges repository.

These conventions apply to both the educational coding challenges and technical maintenance activities.

## Workstreams

The repository supports two complementary workstreams:

- **Coding Challenges** - Progressive C# and .NET learning activities.
- **Technical Maintenance** - Repository improvements, technical debt management and long-term engineering quality.

The challenge roadmap and GitHub Technical Improvement Backlog remain the authoritative planning sources for their respective workstreams.

## Identifiers

### Coding Challenges

Coding challenges use a three-digit numerical identifier.

Examples:

- Challenge 001
- Challenge 048
- Challenge 049

Existing challenge identifiers must be preserved.

### Technical Maintenance

Technical maintenance activities use the format `TM-XX.YY`.

- `TM` represents Technical Maintenance.
- `XX` identifies the work package.
- `YY` identifies the individual maintenance item.

Examples:

- TM-01.01
- TM-02.03
- TM-06.10

Maintenance identifiers should remain unchanged once assigned.

## GitHub Issue Titles

### Coding Challenges

Format:

`Challenge XXX - Title`

Example:

`Challenge 048 - Application Events & Delegates`

### Technical Maintenance

Format:

`TM-XX.YY - Title`

Example:

`TM-01.01 - Review and extend EditorConfig`

Technical maintenance issues should include the `technical-maintenance` label.

Additional repository labels may be applied where appropriate.

## Branch Naming

Branches should use lowercase characters, descriptive names and hyphens to separate words.

Each coding challenge or maintenance implementation should normally have a dedicated branch.

### Coding Challenges

Format:

`challenge-xxx-short-description`

Examples:

- `challenge-046-scan-progress-reporting`
- `challenge-047-cancellation-support`
- `challenge-048-application-events-and-delegates`

### Technical Maintenance

Format:

`maintenance-tm-xx.yy-short-description`

Examples:

- `maintenance-tm-01.01-editorconfig`
- `maintenance-tm-02.01-nuget-package-audit`
- `maintenance-tm-04.02-shared-test-infrastructure`

### Standalone Repository Changes

Small standalone repository changes that are not associated with a coding challenge or technical maintenance implementation may use a descriptive branch name with an appropriate prefix.

Examples:

- `docs-repository-development-conventions`
- `fix-readme-navigation-links`
- `ci-update-build-workflow`

Standalone changes should remain focused and should not bypass backlog management for significant technical improvements.

## Commit Messages

Commit messages follow a Conventional Commits-style format:

`type: short description`

Commit messages should:

- Clearly describe the purpose of the change.
- Use an appropriate commit type.
- Use concise, descriptive wording.
- Use the imperative mood where appropriate.
- Avoid unnecessary punctuation.
- Represent focused and logically related changes.

### Commit Types

| Type | Purpose |
| --- | --- |
| feat | New functionality |
| fix | Bug fixes |
| refactor | Code restructuring without intended behavioural changes |
| test | Adding or updating tests |
| docs | Documentation changes |
| style | Formatting changes without behavioural changes |
| build | Build configuration and dependency changes |
| ci | Continuous integration changes |
| perf | Performance improvements |
| chore | General repository maintenance |

### Coding Challenge Examples

- `feat: add application events and delegates for library scanning`
- `test: add application event and subscriber behaviour tests`
- `docs: update documentation and roadmap for challenge 048`

### Technical Maintenance Examples

- `chore: extend repository EditorConfig configuration`
- `style: standardise C# formatting`
- `build: introduce central NuGet package management`
- `refactor: consolidate duplicated test setup`
- `test: improve asynchronous cancellation coverage`
- `perf: improve media library query performance`

Challenge and maintenance identifiers do not need to be repeated in every commit message when the associated branch and pull request provide sufficient context.

## Pull Request Titles

Pull request titles should normally match the title of the associated GitHub issue.

### Coding Challenges

Example:

`Challenge 048 - Application Events & Delegates`

### Technical Maintenance

Example:

`TM-01.01 - Review and extend EditorConfig`

### Standalone Repository Changes

Pull requests without an associated issue should use a concise, descriptive title.

Example:

`Establish repository development conventions`

## Pull Request Descriptions

Pull request descriptions should provide sufficient information to understand and review the associated changes.

Where appropriate, include:

- Summary of changes.
- Implementation details.
- Testing and validation performed.
- Documentation updates.
- Known limitations.
- Associated GitHub issue.

Use an appropriate closing keyword when the pull request fully satisfies the associated issue.

Example:

`Closes #123`

If the pull request only partially addresses an issue, reference the issue without automatically closing it.

## Code Formatting and Style

The repository uses [EditorConfig](.editorconfig) to define consistent
formatting, code style and naming conventions across coding challenges
and technical maintenance activities.

### Formatting Standards

The `.editorconfig` file is the authoritative source for automated
formatting and code style preferences.

It defines conventions covering:

- File encoding, indentation and whitespace.
- Final newlines.
- C# braces and namespace declarations.
- Explicit and implicit type declarations.
- Using directive placement and ordering.
- C# naming conventions.
- XML, MSBuild, JSON, YAML and Markdown formatting.

Line endings are managed separately by Git through
[.gitattributes](.gitattributes) and the applicable Git configuration.

### C# Naming Conventions

Naming conventions apply to both production and test code.

Asynchronous methods declared with the `async` modifier should use
the `Async` suffix, including asynchronous test methods.

The EditorConfig asynchronous naming rule does not identify all
methods that return awaitable types without the `async` modifier.

### Code Style Enforcement

Code style and naming diagnostics are generally configured as
suggestions to support consistent development without immediately
enforcing repository-wide build failures.

Existing formatting and naming inconsistencies are addressed through
dedicated technical maintenance activities.

Avoid unrelated repository-wide formatting changes when implementing
coding challenges or individual maintenance items.

### Formatting Validation

Formatting compliance can be checked from the repository root using
the .NET formatting tool:

```powershell
dotnet format whitespace KaraokeCodingChallenges.slnx --verify-no-changes
dotnet format style KaraokeCodingChallenges.slnx --severity info --verify-no-changes
```

The `--verify-no-changes` option checks formatting without writing
changes to existing source files.

Existing formatting violations may result in a non-zero exit code.
Review the reported diagnostics before applying any automated fixes.

Formatting validation does not replace solution build and test
validation.

## Development Principles

- Keep changes focused and independently reviewable.
- Preserve existing functionality unless changes are intentional.
- Validate implementation changes through appropriate builds and tests.
- Update relevant documentation where necessary.
- Avoid unrelated refactoring within coding challenges.
- Record broader technical improvements in the maintenance backlog.
- Follow established challenge and maintenance workflows.

## NuGet Package Management

The repository uses NuGet Central Package Management (CPM) to maintain consistent package versions across projects.

Package versions are defined in the root `Directory.Packages.props` file. Individual `.csproj` files declare their required dependencies using `PackageReference` without specifying versions.

### Test Framework and Execution

The repository uses xUnit v3 for unit and integration testing, with Microsoft Testing Platform (MTP) v2 as the test execution platform.

Test projects reference `xunit.v3.mtp-v2` and `Microsoft.Testing.Extensions.CodeCoverage`, with package versions managed centrally in `Directory.Packages.props`.

The repository's `global.json` configures `Microsoft.Testing.Platform` as the test runner. Tests can be discovered, executed and debugged through Visual Studio Test Explorer or run using the .NET CLI.

Run the complete test suite using:

```powershell
dotnet test KaraokeCodingChallenges.slnx --no-build
```

Generate a merged Cobertura code coverage report using:

```powershell
dotnet test KaraokeCodingChallenges.slnx --no-build -- --coverage --coverage-output-format cobertura
```

Coverage reports are generated under the `TestResults` directory.

### Adding Dependencies

When adding a new NuGet dependency:

1. Check whether the package is already defined in `Directory.Packages.props`.
2. Add a `PackageVersion` entry if required.
3. Add a `PackageReference` to each project that directly requires the package.
4. Restore dependencies and verify that the solution builds and tests pass.

Central declaration:

```xml
<PackageVersion Include="Example.Package" Version="1.0.0" />
```

Project reference:

```xml
<PackageReference Include="Example.Package" />
```

### Updating Dependencies

Update package versions in `Directory.Packages.props` rather than individual project files.

Review package compatibility and release notes before applying updates. Avoid unrelated dependency upgrades within coding challenges or technical maintenance items.

Validate changes through dependency restoration, solution builds and relevant tests.

### Project-Specific Exceptions

Prefer consistent package versions across the solution.

Project-specific version overrides should only be introduced where there is a documented compatibility or functional requirement.

Avoid enabling transitive dependency pinning without explicit justification.

### Dependency Validation

Restore, build and test the solution using:

```powershell
dotnet restore KaraokeCodingChallenges.slnx
dotnet build KaraokeCodingChallenges.slnx --no-restore
dotnet test KaraokeCodingChallenges.slnx --no-build
```

Inspect direct and transitive dependencies using:

```powershell
dotnet package list --project KaraokeCodingChallenges.slnx --include-transitive
```

## Maintaining These Conventions

These conventions may evolve as the repository grows.

Changes should be intentional and documented.

Historical issue titles, branches and commit messages do not need to be renamed solely to match updated conventions.
