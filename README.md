# Student Grades Management System (F#)

A desktop app written in **F#** to manage and analyse student grades. It uses an
**Avalonia** GUI built with **Avalonia.FuncUI** in the Model–View–Update (MVU) style.

## Features → where they are in the code

| Requirement | Implementation |
|---|---|
| Student data in F# records / lists | `Domain.fs`: `Student = { Id; Name; Grades: Grade list }` |
| Add / edit / remove students | `Database.fs`: `add`, `edit` and `remove` are pure functions that return a **new** list or a list of validation errors |
| Individual averages | `Statistics.average` |
| Class statistics (pass/fail rate, mean, median, std dev, grade distribution, per-subject stats) | `Statistics.classStats` |
| Highest & lowest grades | `ClassStats.HighestGrade` / `LowestGrade` (single grades) and `TopStudent` / `BottomStudent` (averages) |
| Admin role: full control | `Auth.fs` and `State.update`. Only Admin can add, edit or remove students |
| Viewer role: read-only | Edit controls are hidden, **and** `State.update` rejects every editing message from a Viewer |
| GUI | `LoginView`, `DashboardView`, `StudentsView`, `ReportsView` and `Shell` |

Extra features: search, filter (passing / failing) and sort on the Students page, a ranked report,
**CSV export**, data saved to JSON between runs, and input validation (scores must be 0–100, IDs must
be unique, subjects can't repeat).

Grading rules (`Domain.Rules`): the pass mark is **60**. Letter grades are A ≥ 90, B ≥ 80, C ≥ 70, D ≥ 60 and F below that.

## Accounts

| Username | Password | Role |
|---|---|---|
| `admin` | `admin123` | Admin: full control |
| `viewer` | `viewer123` | Viewer: read-only |

You can also click **Continue as Viewer** on the login screen. Passwords are stored as SHA-256 hashes.

## Run it

You need the .NET 8 SDK.

```bash
dotnet run --project src/StudentGrades
```

When you run it this way, data is saved in `./data/students.json`, which is created with sample students the first time the app starts.
CSV reports are saved to `./data/` too.

### Optional: a double-clickable macOS app

```bash
./build-mac-app.sh
```

```bash
open dist/StudentGrades.app
```

The packaged app saves its data in `~/Library/Application Support/StudentGrades/`.

## Tests

```bash
dotnet build src/StudentGrades
```

```bash
dotnet fsi tests/LogicTests.fsx
```

This runs 28 checks of the database operations, the statistics and the role rules.

## Project layout

```
src/StudentGrades/
  Domain.fs         types: Student, Grade, Role, grading rules
  Auth.fs           login, roles
  Database.fs       add / edit / remove + validation (pure, immutable)
  Statistics.fs     averages, class statistics, ranking
  Storage.fs        JSON save/load, CSV export
  State.fs          Model, Msg, update (MVU)
  UI.fs             colours and reusable view helpers
  LoginView.fs      sign-in screen
  DashboardView.fs  KPI cards, pass/fail, distribution chart, subject averages
  StudentsView.fs   list + details + add/edit form + delete confirmation
  ReportsView.fs    full statistics, subject breakdown, ranking, export
  Shell.fs          sidebar, header, notifications
  Program.fs        window, styles, entry point
tests/LogicTests.fsx
```
