# Project instructions

Before changing code, read the instructions for each affected project:

- [API](src/TheSnarkive.Backend.Api/AGENTS.md): endpoints and feature services
- [AppHost](src/TheSnarkive.Backend.AppHost/AGENTS.md): Aspire orchestration
- [Database](src/TheSnarkive.Backend.Database/AGENTS.md): EF Core schema and migrations
- [Unit tests](tests/TheSnarkive.Backend.Api.Tests/AGENTS.md): endpoint outcome mapping and metadata
- [Integration tests](tests/TheSnarkive.Backend.Api.IntegrationTests/AGENTS.md): PostgreSQL-backed service and HTTP tests

# Code style

Follow the root `.editorconfig` in all authored text files. Keep CRLF line endings, no final newline, and no trailing whitespace. Use Rider's **Optimize Usings** (or apply the same rules manually) to keep System imports first and separate import groups; the checks below do not guarantee import ordering.

Before handing off changes, run from the repository root in a POSIX shell:

```sh
dotnet build TheSnarkive.Backend.slnx &&
  dotnet format whitespace TheSnarkive.Backend.slnx --verify-no-changes --no-restore &&
  find . \( -name .git -o -name .idea -o -name bin -o -name obj -o -path './.agents/skills' \) -prune \
    -o -type f -exec editorconfig-checker -format gcc {} +
```

Install `editorconfig-checker` v4.1.0 on `PATH` using its release binaries or `go install github.com/editorconfig-checker/editorconfig-checker/v4/cmd/editorconfig-checker@v4.1.0`. The last check includes new files and dotfiles. It validates indentation widths, not XML/YAML nesting.

In Rider, enable code analysis and **Read settings from editorconfig, project settings and rule sets** under **Editor | Inspection Settings**. Use **Show Code Style Configuration** to confirm the root `.editorconfig` is active. Rider's **Build Solution** uses the same MSBuild style diagnostics as `dotnet build`; run the separate checks above for text files the compiler does not inspect.