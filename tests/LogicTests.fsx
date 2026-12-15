// Quick checks of the core logic (no GUI).
// Build first, then run from any folder:  dotnet fsi tests/LogicTests.fsx
#r "../src/StudentGrades/bin/Debug/net8.0/StudentGrades.dll"

open StudentGrades
open StudentGrades.Domain
open StudentGrades.State

let mutable failures = 0

let check name cond =
    if cond then
        printfn "  ok    %s" name
    else
        failures <- failures + 1
        printfn "  FAIL  %s" name

let g s v : Grade = { Subject = s; Score = v }
let mk id name dept grades =
    { Id = id; Name = name; Department = dept; ClassName = "Section A"; Semester = "Fall 2026"; Grades = grades }

let a = mk 1 "A" "CS" [ g "Math" 90.0; g "CS" 80.0 ]
let b = mk 2 "B" "IS" [ g "Math" 40.0; g "CS" 50.0 ]
let c = mk 3 "C" "" []
let db = [ a; b; c ]

printfn "Database"
check "add new student" (Database.add (mk 4 "D" "CS" []) db |> Result.map List.length = Ok 4)
check "reject duplicate id" (Database.add { a with Name = "X" } db |> Result.isError)
check "reject empty name" (Database.add (mk 9 " " "" []) db |> Result.isError)
check "reject score > 100" (Database.add (mk 9 "Z" "" [ g "M" 101.0 ]) db |> Result.isError)
check "reject duplicate subject" (Database.add (mk 9 "Z" "" [ g "M" 1.0; g "m" 2.0 ]) db |> Result.isError)
check "edit student" (Database.edit { a with Name = "A2" } db |> Result.map (Database.tryFind 1 >> Option.map (fun s -> s.Name)) = Ok(Some "A2"))
check "edit unknown id fails" (Database.edit { a with Id = 99 } db |> Result.isError)
check "remove student" (Database.remove 2 db |> Result.map (Database.exists 2) = Ok false)
check "remove unknown id fails" (Database.remove 99 db |> Result.isError)
check "original list unchanged (immutability)" (db.Length = 3)

printfn "Statistics"
check "student average" (Statistics.average a = Some 85.0)
check "no grades -> no average" (Statistics.average c = None)
let st = Statistics.classStats db
check "class average of graded students" (st.ClassAverage = Some 65.0)
check "pass / fail counts" (st.PassCount = 1 && st.FailCount = 1)
check "pass rate" (st.PassRate = 50.0 && st.FailRate = 50.0)
check "highest grade" (st.HighestGrade |> Option.map (fun e -> e.Score, e.StudentName) = Some(90.0, "A"))
check "lowest grade" (st.LowestGrade |> Option.map (fun e -> e.Score, e.StudentName) = Some(40.0, "B"))
check "top student" (st.TopStudent |> Option.map (fun r -> r.Student.Id) = Some 1)
check "median" (Statistics.median [ 1.0; 3.0; 2.0; 4.0 ] = Some 2.5)
check "letter grades" (List.map Rules.letter [ 95.0; 85.0; 75.0; 65.0; 10.0 ] = [ "A"; "B"; "C"; "D"; "F" ])

printfn "Roles"
check "admin login" (Auth.login "admin" "admin123" |> Result.map (fun s -> s.Role) = Ok Admin)
check "viewer login" (Auth.login "viewer" "viewer123" |> Result.map (fun s -> s.Role) = Ok Viewer)
check "wrong password rejected" (Auth.login "admin" "nope" |> Result.isError)

let viewerModel = { init () with Students = db; Session = Some Auth.guest }
let after = viewerModel |> update (AskDelete 1) |> update ConfirmDeleteYes
check "viewer cannot delete" (after.Students = db)
check "viewer cannot open editor" ((update StartAdd viewerModel).Editor = None)

let adminModel = { viewerModel with Session = Some { Username = "admin"; Role = Admin } }
let added =
    adminModel
    |> update StartAdd
    |> update (SetEditorName "New Student")
    |> update (SetRowScore(0, "77"))
    |> update (SetRowScore(1, "88"))
    |> update SaveEditor
check "admin can add through the form" (added.Students.Length = 4 && added.Editor = None)
check "form rejects bad score" ((adminModel |> update StartAdd |> update (SetEditorName "Q") |> update (SetRowScore(0, "abc")) |> update SaveEditor).Editor |> Option.map (fun e -> e.Errors.Length > 0) = Some true)
let removed = adminModel |> update (AskDelete 2) |> update ConfirmDeleteYes
check "admin can delete" (removed.Students |> List.exists (fun s -> s.Id = 2) |> not)

printfn "Groups (class / section management)"
check "group values, Unassigned last" (Group.values ByDepartment db = [ "CS"; "IS"; Group.Unassigned ])
check "filter by group" (Group.filter ByDepartment (Some "CS") db |> List.map (fun s -> s.Id) = [ 1 ])
check "no group = everyone" (Group.filter ByDepartment None db = db)
let gs = Statistics.groupStats ByDepartment db
check "group stats" (gs |> List.tryFind (fun x -> x.Group = "CS") |> Option.map (fun x -> x.Average, x.PassRate) = Some(Some 85.0, 100.0))
let grouped = { adminModel with GroupBy = ByDepartment; GroupValue = Some "IS" }
check "pages use the selected group" (groupStudents grouped |> List.map (fun s -> s.Id) = [ 2 ])
check "new student starts in the selected group" ((update StartAdd grouped).Editor |> Option.map (fun e -> e.Department) = Some "IS")
check "changing grouping clears the group" ((update (SetGroupBy BySemester) grouped).GroupValue = None)

printfn "Audit log"
let fresh = { adminModel with AuditLog = [] }
let lastAction (m: Model) = m.AuditLog |> List.tryHead |> Option.map (fun e -> e.Action)
check "describe grade change" (Audit.gradeChanges [ g "Math" 78.0 ] [ g "Math" 85.0; g "CS" 70.0 ] = [ "Math 78 → 85"; "added CS (70)" ])
check "grade-only edit is GradesEdited" (Audit.describeEdit a { a with Grades = [ g "Math" 91.0; g "CS" 80.0 ] } |> Option.map fst = Some GradesEdited)
check "name edit is StudentEdited" (Audit.describeEdit a { a with Name = "Z" } |> Option.map fst = Some StudentEdited)
check "no change, no entry" (Audit.describeEdit a a = None)
let afterAdd = fresh |> update StartAdd |> update (SetEditorName "Logged") |> update (SetRowScore(0, "70")) |> update (SetRowScore(1, "75")) |> update SaveEditor
check "adding is logged" (lastAction afterAdd = Some StudentAdded)
let afterEdit = afterAdd |> update (StartEdit 1) |> update (SetRowScore(0, "95")) |> update SaveEditor
check "grade edit is logged" (lastAction afterEdit = Some GradesEdited)
check "edit details show old → new" (afterEdit.AuditLog.Head.Details.Contains "90 → 95")
let afterDelete = afterEdit |> update (AskDelete 2) |> update ConfirmDeleteYes
check "removal is logged" (lastAction afterDelete = Some StudentRemoved)
check "entries record the user" (afterDelete.AuditLog |> List.forall (fun e -> e.User = "admin"))
let loggedOut = afterDelete |> update Logout
check "logout is logged" (lastAction loggedOut = Some UserLogout)
let failed = loggedOut |> update (SetLoginUser "admin") |> update (SetLoginPass "bad") |> update Login
check "failed login is logged" (lastAction failed = Some LoginFailed)
let loggedIn = failed |> update (SetLoginUser "admin") |> update (SetLoginPass "admin123") |> update Login
check "login is logged" (lastAction loggedIn = Some UserLogin)
check "viewer cannot open the audit log" ((update (GoTo AuditLog) viewerModel).Page <> AuditLog)
check "admin can open the audit log" ((update (GoTo AuditLog) adminModel).Page = AuditLog)
check "audit filter by category" (Audit.filter Audit.Sessions "" loggedIn.AuditLog |> List.forall (fun e -> Audit.category e.Action = Audit.Sessions))

printfn "%s" (if failures = 0 then "\nAll checks passed." else sprintf "\n%d check(s) FAILED." failures)
exit failures
