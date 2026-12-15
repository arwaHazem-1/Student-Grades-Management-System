/// Audit log: pure functions that describe what changed and build log entries.
module StudentGrades.Audit

open System
open System.Globalization
open StudentGrades.Domain

let actionName =
    function
    | UserLogin -> "Login"
    | UserLogout -> "Logout"
    | LoginFailed -> "Failed login"
    | StudentAdded -> "Student added"
    | StudentEdited -> "Student edited"
    | GradesEdited -> "Grades edited"
    | StudentRemoved -> "Student removed"
    | ReportExported -> "Report exported"

let allActions =
    [ UserLogin; UserLogout; LoginFailed; StudentAdded; StudentEdited; GradesEdited; StudentRemoved; ReportExported ]

let tryParseAction (text: string) =
    allActions |> List.tryFind (fun a -> string a = text || actionName a = text)

/// Categories used to filter the log in the GUI.
type Category =
    | AnyAction
    | Sessions
    | DataChanges
    | Exports

let category =
    function
    | UserLogin
    | UserLogout
    | LoginFailed -> Sessions
    | StudentAdded
    | StudentEdited
    | GradesEdited
    | StudentRemoved -> DataChanges
    | ReportExported -> Exports

let private num (x: float) = x.ToString("0.##", CultureInfo.InvariantCulture)

let private key (s: string) = s.Trim().ToLowerInvariant()

/// Differences between two versions of the grade list, e.g. "Math 78 → 85".
let gradeChanges (before: Grade list) (after: Grade list) : string list =
    let find subject gs = gs |> List.tryFind (fun (g: Grade) -> key g.Subject = key subject)

    [ for g in after do
          match find g.Subject before with
          | None -> sprintf "added %s (%s)" g.Subject (num g.Score)
          | Some old when old.Score <> g.Score -> sprintf "%s %s → %s" g.Subject (num old.Score) (num g.Score)
          | Some _ -> ()
      for g in before do
          if (find g.Subject after).IsNone then
              sprintf "removed %s (%s)" g.Subject (num g.Score) ]

/// Differences in the student's name and groups.
let infoChanges (before: Student) (after: Student) : string list =
    let field caption (a: string) (b: string) =
        if a.Trim() <> b.Trim() then
            let show (v: string) = if v.Trim() = "" then "—" else v.Trim()
            Some(sprintf "%s '%s' → '%s'" caption (show a) (show b))
        else
            None

    [ field "name" before.Name after.Name
      field "department" before.Department after.Department
      field "class" before.ClassName after.ClassName
      field "semester" before.Semester after.Semester ]
    |> List.choose id

/// Classifies an edit and describes it. Returns None when nothing changed.
let describeEdit (before: Student) (after: Student) : (AuditAction * string) option =
    let info = infoChanges before after
    let grades = gradeChanges before.Grades after.Grades
    let label = sprintf "%s (ID %d): " after.Name after.Id

    match info, grades with
    | [], [] -> None
    | [], _ -> Some(GradesEdited, label + String.Join("; ", grades))
    | _ -> Some(StudentEdited, label + String.Join("; ", info @ grades))

let describeStudent (s: Student) =
    let groups =
        [ s.Department; s.ClassName; s.Semester ] |> List.filter (fun v -> v.Trim() <> "")

    sprintf
        "%s (ID %d)%s, %d grade(s)"
        s.Name
        s.Id
        (if groups.IsEmpty then "" else " – " + String.Join(" / ", groups))
        s.Grades.Length

/// Builds a log entry for the given user (None = nobody signed in).
let entry (time: DateTime) (user: string) (role: string) (action: AuditAction) (details: string) : AuditEntry =
    { Time = time
      User = user
      Role = role
      Action = action
      Details = details }

/// Adds an entry; the log is kept newest-first.
let append (e: AuditEntry) (log: AuditEntry list) = e :: log

/// Entries matching a category and a free-text search.
let filter (cat: Category) (search: string) (log: AuditEntry list) =
    let q = key search

    log
    |> List.filter (fun e -> cat = AnyAction || category e.Action = cat)
    |> List.filter (fun e ->
        q = ""
        || (key e.User).Contains q
        || (key e.Details).Contains q
        || (key (actionName e.Action)).Contains q)
