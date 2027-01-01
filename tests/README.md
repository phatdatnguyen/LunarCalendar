# Tests

The NUnit test project is included in `LunarCalendar.sln` and works with `dotnet test` and Visual Studio Test Explorer. Run on Windows with .NET SDK 10 or newer and the .NET 10 Desktop Runtime. NuGet restores the test framework, adapter, test SDK and coverage collector on the first run.

From the repository root:

```powershell
dotnet test LunarCalendar.sln -c Release
```

In Visual Studio, open the solution, build it, then choose **Test > Test Explorer > Run All Tests**. Each parameterized case is discoverable separately.

## Test groups

| Category | Coverage |
| --- | --- |
| `Unit` | Solar and lunar date validation, equality, calendar names, known conversions, leap months, time zones, year input, recurrence in both lunar systems, settings, JSON storage, concurrent edits and recovery across file versions. |
| `Regression` | Daily conversion round trips from 1900 through 2100, Gregorian consistency, range boundaries and lunar month continuity. |
| `UI` | Calendar initialization, long lunar names, selection events, month grid and midnight rollover, year fields, Today buttons, navigation limits, typed event dates, leap policy changes, event creation and editing, filtering, sorted selection, previews, marker centering, switching lunar systems and restoring custom fonts, colors and backgrounds. |

Run one group when working on a focused change:

```powershell
dotnet test LunarCalendar.sln -c Release --filter "TestCategory=Unit"
dotnet test LunarCalendar.sln -c Release --filter "TestCategory=UI"
dotnet test LunarCalendar.sln -c Release --filter "TestCategory=Regression"
```

The WinForms checks run on STA threads without parallel execution, create fresh controls, and dispose them after use. They use offscreen controls and temporary event directories. Year-input parsing is tested through the same internal helper used by the form, so invalid-input tests do not display blocking message boxes. Native file and color dialogs, confirmation prompts and live keyboard focus still need manual verification.

Known-date cases check both conversion directions against published dates, including the 1985, 2007, 2030 and 2053 differences between Vietnamese and Chinese New Year. Round-trip and continuity tests check internal consistency. Astronomical and historical accuracy in the far past or future remains unverified.

## Code coverage

```powershell
dotnet test LunarCalendar.sln -c Release --collect:"XPlat Code Coverage" --settings tests/coverage.runsettings --results-directory artifacts/TestResults
```

The collector writes `coverage.cobertura.xml` under a run-specific subdirectory of `artifacts/TestResults`. Coverage includes application code and excludes designer-generated files, generated assembly metadata, and the application entry point. Tests and reports are kept out of the application build.

The former `dotnet run` console regression runner has been replaced by this test project. Add new tests to the relevant fixture using `[Test]`, `[TestCase]` or `[TestCaseSource]`, with a descriptive behavior name and one of the categories above.
