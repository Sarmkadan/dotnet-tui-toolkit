# Contributing

## Build and test

```bash
dotnet build
dotnet test
```

The build treats warnings as errors and enforces `.editorconfig` rules. Fix the warning; do not suppress it
unless there is a documented reason in the code.

## Pull requests

1. Branch from `main`.
2. Keep the change focused; one feature or fix per PR.
3. Add or update tests in `tests/dotnet-tui-toolkit.Tests`. Widgets must be testable through
   `TuiConsole.RenderToString` or a fake `ITerminal` - no PR may require a real TTY to test.
4. Every public member needs an XML doc comment (the build fails otherwise).
5. Use conventional commit prefixes: `feat:`, `fix:`, `docs:`, `test:`, `refactor:`, `chore:`.
6. Make sure `dotnet build` and `dotnet test` pass locally before opening the PR.

## Design rules

- Widgets are pure: `Measure` and `Render` have no side effects and never touch the terminal.
- Only the `ITerminal` implementation may call `System.Console`.
- Prefer immutable types; mutation goes through `with` expressions or new instances.
