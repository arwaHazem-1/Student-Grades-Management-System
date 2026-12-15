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
let a = { Id = 1; Name = "A"; Grades = [ g "Math" 90.0; g "CS" 80.0 ] }
let b = { Id = 2; Name = "B"; Grades = [ g "Math" 40.0; g "CS" 50.0 ] }
let c = { Id = 3; Name = "C"; Grades = [] }
let db = [ a; b; c ]

printfn "Database"
check "add new student" (Database.add { Id = 4; Name = "D"; Grades = [] } db |> Result.map List.length = Ok 4)
check "reject duplicate id" (Database.add { a with Name = "X" } db |> Result.isError)
check "reject empty name" (Database.add { Id = 9; Name = " "; Grades = [] } db |> Result.isError)
check "reject score > 100" (Database.add { Id = 9; Name = "Z"; Grades = [ g "M" 101.0 ] } db |> Result.isError)
check "reject duplicate subject" (Database.add { Id = 9; Name = "Z"; Grades = [ g "M" 1.0; g "m" 2.0 ] } db |> Result.isError)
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

printfn "%s" (if failures = 0 then "\nAll checks passed." else sprintf "\n%d check(s) FAILED." failures)
exit failures
