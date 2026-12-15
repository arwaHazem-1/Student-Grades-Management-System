# Student Grades Management System (F#)

A desktop app written in **F#** to manage and analyse student grades. It uses an
**Avalonia** GUI built with **Avalonia.FuncUI** in the Model–View–Update (MVU) style.

## Features → where they are in the code

| Requirement | Implementation |
|---|---|
| Student data in F# records / lists | `Domain.fs`: `Student = { Id; Name; Department; ClassName; Semester; Grades: Grade list }` |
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

## Bonus features

### Audit log (Admin only)

Every sign-in, sign-out, **failed** sign-in, student added, student edited, grade edited, student
removed and report exported is recorded with the time, the user and their role. Edits show exactly
what changed, for example `Omar Khaled (ID 2): class 'Section A' → 'Section B'; Math 78 → 85`.

- `Audit.fs`: pure functions that compare the old and new versions of a student (`describeEdit`, `gradeChanges`) and build log entries.
- `State.update` adds an entry after each action, and the log is saved to `audit_log.json` next to the data.
- The **Audit Log** page (`AuditView.fs`) shows summary counts, a search box and filters (logins, data changes, exports).
  It only appears for Admin users, and `State.update` also refuses to open it for a Viewer.
- There is no "clear log" button on purpose, so actions can't be hidden afterwards.

### Class / section management

Each student has a **Department**, **Class** (section) and **Semester**.

- The **Group by** bar under the page title picks a grouping and a group. Dashboard, Students and Reports
  (including the CSV export) then show only that group.
- Reports has a **Compare by …** table with each group's size, average, pass rate and top student. Click a row to filter by that group.
- In the add/edit form, existing groups are offered as one-click chips, and a new student starts in the currently selected group.
- Code: `Domain.Group`, `Statistics.groupStats`, `State.groupStudents`.

Data files from the first version (without groups) still load; those students show as "Unassigned".

## Grading rules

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

When you run it this way, data is saved in `./data/students.json` (and the audit log in `./data/audit_log.json`), which is created with sample students the first time the app starts.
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

This runs 50 checks of the database operations, the statistics, the role rules, the groups and the audit log.

## Project layout

```
src/StudentGrades/
  Domain.fs         types: Student, Grade, Role, grading rules
  Auth.fs           login, roles
  Audit.fs          audit log entries and change descriptions
  Database.fs       add / edit / remove + validation (pure, immutable)
  Statistics.fs     averages, class statistics, ranking, group statistics
  Storage.fs        JSON save/load (students + audit log), CSV export
  State.fs          Model, Msg, update (MVU)
  UI.fs             colours and reusable view helpers
  LoginView.fs      sign-in screen
  DashboardView.fs  KPI cards, pass/fail, distribution chart, subject averages
  StudentsView.fs   list + details + add/edit form + delete confirmation
  ReportsView.fs    group comparison, full statistics, subject breakdown, ranking
  AuditView.fs      audit log page (Admin only)
  Shell.fs          sidebar, header, group bar, notifications
  Program.fs        window, styles, entry point
tests/LogicTests.fsx
```
