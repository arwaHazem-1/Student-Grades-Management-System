/// Application state (Model), events (Msg) and the pure update function (MVU pattern).
module StudentGrades.State

open System
open System.Globalization
open StudentGrades.Domain

type Page =
    | Dashboard
    | Students
    | Reports
    | AuditLog // Admin only

type Filter =
    | All
    | Passing
    | Failing

type SortBy =
    | ById
    | ByName
    | ByAverageDesc

type EditMode =
    | Adding
    | Editing of int

/// One editable grade line in the form (kept as text until saved).
type GradeRow = { Subject: string; Score: string }

/// The add / edit student form.
type Editor =
    { Mode: EditMode
      IdText: string
      Name: string
      Department: string
      ClassName: string
      Semester: string
      Rows: GradeRow list
      Errors: string list }

type Notice = { Text: string; IsError: bool }

type Model =
    { Session: Session option
      LoginUser: string
      LoginPass: string
      LoginError: string option
      Students: Student list
      Page: Page
      Search: string
      Filter: Filter
      Sort: SortBy
      SelectedId: int option
      Editor: Editor option
      ConfirmDelete: int option
      Notice: Notice option
      // class / section management
      GroupBy: GroupBy
      GroupValue: string option // None = all groups
      // audit log (newest first)
      AuditLog: AuditEntry list
      AuditCategory: Audit.Category
      AuditSearch: string }

type Msg =
    // authentication
    | SetLoginUser of string
    | SetLoginPass of string
    | Login
    | LoginAsGuest
    | Logout
    // navigation & browsing
    | GoTo of Page
    | SetSearch of string
    | SetFilter of Filter
    | SetSort of SortBy
    | Select of int
    | OpenStudent of int
    | SetGroupBy of GroupBy
    | SetGroupValue of string option
    | SetAuditCategory of Audit.Category
    | SetAuditSearch of string
    // admin only: create / edit / delete
    | StartAdd
    | StartEdit of int
    | SetEditorId of string
    | SetEditorName of string
    | SetEditorGroup of GroupBy * string
    | SetRowSubject of int * string
    | SetRowScore of int * string
    | AddRow
    | RemoveRow of int
    | SaveEditor
    | CancelEditor
    | AskDelete of int
    | ConfirmDeleteYes
    | ConfirmDeleteNo
    // misc
    | ExportReport
    | DismissNotice

let init () =
    let students, loadError = Storage.load ()

    { Session = None
      LoginUser = ""
      LoginPass = ""
      LoginError = None
      Students = students
      Page = Dashboard
      Search = ""
      Filter = All
      Sort = ById
      SelectedId = students |> List.tryHead |> Option.map (fun s -> s.Id)
      Editor = None
      ConfirmDelete = None
      Notice = loadError |> Option.map (fun e -> { Text = e; IsError = true })
      GroupBy = ByDepartment
      GroupValue = None
      AuditLog = Storage.loadAudit ()
      AuditCategory = Audit.AnyAction
      AuditSearch = "" }

let private info text = Some { Text = text; IsError = false }
let private error text = Some { Text = text; IsError = true }

/// Students in the currently selected group (all students when no group is selected).
let groupStudents (model: Model) =
    Group.filter model.GroupBy model.GroupValue model.Students

/// e.g. Some "Department: Computer Science", or None for the whole class.
let groupLabel (model: Model) =
    model.GroupValue |> Option.map (fun v -> sprintf "%s: %s" (Group.name model.GroupBy) v)

/// The students visible on the Students page after group, search, filter and sort.
let visibleStudents (model: Model) =
    let q = model.Search.Trim().ToLowerInvariant()

    groupStudents model
    |> List.filter (fun s -> q = "" || s.Name.ToLowerInvariant().Contains q || string s.Id = q || (string s.Id).StartsWith q)
    |> List.filter (fun s ->
        match model.Filter, Statistics.average s with
        | All, _ -> true
        | Passing, Some avg -> Rules.isPass avg
        | Failing, Some avg -> not (Rules.isPass avg)
        | _, None -> false)
    |> match model.Sort with
       | ById -> List.sortBy (fun s -> s.Id)
       | ByName -> List.sortBy (fun s -> s.Name.ToLowerInvariant())
       | ByAverageDesc -> List.sortByDescending (fun s -> Statistics.average s |> Option.defaultValue -1.0)

let private editorFor (student: Student) =
    { Mode = Editing student.Id
      IdText = string student.Id
      Name = student.Name
      Department = student.Department
      ClassName = student.ClassName
      Semester = student.Semester
      Rows =
        student.Grades
        |> List.map (fun g -> { Subject = g.Subject; Score = g.Score.ToString(CultureInfo.InvariantCulture) })
      Errors = [] }

/// Subjects already used in the class – offered as default rows for a new student.
let private knownSubjects (students: Student list) =
    students |> List.collect (fun s -> s.Grades |> List.map (fun g -> g.Subject)) |> List.distinct

let private parseScore (text: string) =
    match Double.TryParse(text.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture) with
    | true, v -> Some v
    | _ -> None

/// Converts the form into a Student, or returns the list of input problems.
let private readEditor (ed: Editor) : Result<Student, string list> =
    let idResult =
        match Int32.TryParse(ed.IdText.Trim()) with
        | true, v -> Ok v
        | _ -> Error "ID must be a whole number."

    let rows = ed.Rows |> List.filter (fun r -> r.Subject.Trim() <> "" || r.Score.Trim() <> "")

    let gradeResults =
        rows
        |> List.map (fun r ->
            match parseScore r.Score with
            | Some v -> Ok { Grade.Subject = r.Subject; Score = v }
            | None ->
                let name = if r.Subject.Trim() = "" then "a subject" else sprintf "'%s'" (r.Subject.Trim())
                Error(sprintf "Score for %s is not a valid number." name))

    let errors =
        [ match idResult with
          | Error e -> e
          | Ok _ -> ()
          for g in gradeResults do
              match g with
              | Error e -> e
              | Ok _ -> () ]

    match idResult, errors with
    | Ok id, [] ->
        Ok
            { Id = id
              Name = ed.Name
              Department = ed.Department
              ClassName = ed.ClassName
              Semester = ed.Semester
              Grades = gradeResults |> List.choose (function Ok g -> Some g | Error _ -> None) }
    | _ -> Error errors

let private persist (students: Student list) (model: Model) successText =
    match Storage.save students with
    | Ok() -> { model with Students = students; Notice = info successText }
    | Error e -> { model with Students = students; Notice = error ("Changes kept in memory but not saved: " + e) }

/// Records an action in the audit log (and saves the log to disk).
let private logAs (user: string) (role: string) (action: AuditAction) (details: string) (model: Model) =
    let log = Audit.append (Audit.entry DateTime.Now user role action details) model.AuditLog

    match Storage.saveAudit log with
    | Ok() -> { model with AuditLog = log }
    | Error e -> { model with AuditLog = log; Notice = error ("Audit log could not be saved: " + e) }

/// Records an action done by the signed-in user.
let private log (action: AuditAction) (details: string) (model: Model) =
    match model.Session with
    | Some s -> logAs s.Username (Role.name s.Role) action details model
    | None -> logAs "—" "—" action details model

let private isAdmin (model: Model) =
    model.Session |> Option.exists (fun s -> Role.canEdit s.Role)

let private updateEditor f (model: Model) =
    { model with Editor = model.Editor |> Option.map f }

let private updateRow index f (ed: Editor) =
    { ed with Rows = ed.Rows |> List.mapi (fun i r -> if i = index then f r else r) }

/// Messages that change data are only accepted from an Admin session.
let private requiresAdmin =
    function
    | StartAdd
    | StartEdit _
    | SetEditorId _
    | SetEditorName _
    | SetEditorGroup _
    | GoTo AuditLog
    | SetRowSubject _
    | SetRowScore _
    | AddRow
    | RemoveRow _
    | SaveEditor
    | AskDelete _
    | ConfirmDeleteYes -> true
    | _ -> false

let update (msg: Msg) (model: Model) : Model =
    if requiresAdmin msg && not (isAdmin model) then
        { model with Notice = error "Viewer accounts have read-only access." }
    else
        match msg with
        // the error stays visible until the user actually types something new
        | SetLoginUser u when u = model.LoginUser -> model
        | SetLoginPass p when p = model.LoginPass -> model
        | SetLoginUser u -> { model with LoginUser = u; LoginError = None }
        | SetLoginPass p -> { model with LoginPass = p; LoginError = None }
        | Login when model.Session.IsSome -> model // already signed in
        | LoginAsGuest when model.Session.IsSome -> model
        | Login ->
            match Auth.login model.LoginUser model.LoginPass with
            | Ok session ->
                { model with
                    Session = Some session
                    LoginPass = ""
                    LoginError = None
                    Page = Dashboard
                    Notice = info (sprintf "Signed in as %s (%s)." session.Username (Role.name session.Role)) }
                |> log UserLogin (sprintf "%s signed in as %s" session.Username (Role.name session.Role))
            | Error e ->
                let attempted = model.LoginUser.Trim()

                { model with LoginError = Some e; LoginPass = "" }
                |> (if attempted = "" then id
                    else logAs attempted "—" LoginFailed (sprintf "Wrong username or password for '%s'" attempted))
        | LoginAsGuest ->
            { model with
                Session = Some Auth.guest
                LoginError = None
                Page = Dashboard
                Notice = info "Signed in as Viewer – read-only access." }
            |> log UserLogin "guest continued as Viewer (read-only)"
        | Logout ->
            let model =
                match model.Session with
                | Some s -> log UserLogout (sprintf "%s signed out" s.Username) model
                | None -> model

            { model with
                Session = None
                Page = Dashboard
                LoginUser = ""
                LoginPass = ""
                Editor = None
                ConfirmDelete = None
                Notice = None }

        | GoTo page -> { model with Page = page; ConfirmDelete = None }
        | SetSearch s -> { model with Search = s }
        | SetFilter f -> { model with Filter = f }
        | SetSort s -> { model with Sort = s }
        | SetGroupBy g -> { model with GroupBy = g; GroupValue = None }
        | SetGroupValue v -> { model with GroupValue = v }
        | SetAuditCategory c -> { model with AuditCategory = c }
        | SetAuditSearch s -> { model with AuditSearch = s }
        | Select id -> { model with SelectedId = Some id; ConfirmDelete = None }
        | OpenStudent id ->
            { model with
                Page = Students
                SelectedId = Some id
                Editor = None
                ConfirmDelete = None }

        | StartAdd ->
            let rows =
                match knownSubjects model.Students with
                | [] -> [ { Subject = ""; Score = "" } ]
                | subjects -> subjects |> List.map (fun s -> { Subject = s; Score = "" })

            // a new student starts in the group that is currently selected
            let preset by =
                match model.GroupValue with
                | Some v when model.GroupBy = by && v <> Group.Unassigned -> v
                | _ -> ""

            { model with
                Page = Students
                ConfirmDelete = None
                Editor =
                    Some
                        { Mode = Adding
                          IdText = string (Database.nextId model.Students)
                          Name = ""
                          Department = preset ByDepartment
                          ClassName = preset ByClass
                          Semester = preset BySemester
                          Rows = rows
                          Errors = [] } }
        | StartEdit id ->
            match Database.tryFind id model.Students with
            | Some s ->
                { model with
                    Page = Students
                    SelectedId = Some id
                    ConfirmDelete = None
                    Editor = Some(editorFor s) }
            | None -> { model with Notice = error (sprintf "No student with ID %d." id) }
        | SetEditorId t -> model |> updateEditor (fun ed -> { ed with IdText = t })
        | SetEditorName t -> model |> updateEditor (fun ed -> { ed with Name = t })
        | SetEditorGroup(by, t) ->
            model
            |> updateEditor (fun ed ->
                match by with
                | ByDepartment -> { ed with Department = t }
                | ByClass -> { ed with ClassName = t }
                | BySemester -> { ed with Semester = t })
        | SetRowSubject(i, t) -> model |> updateEditor (updateRow i (fun r -> { r with Subject = t }))
        | SetRowScore(i, t) -> model |> updateEditor (updateRow i (fun r -> { r with Score = t }))
        | AddRow -> model |> updateEditor (fun ed -> { ed with Rows = ed.Rows @ [ { Subject = ""; Score = "" } ] })
        | RemoveRow i ->
            model
            |> updateEditor (fun ed -> { ed with Rows = ed.Rows |> List.indexed |> List.filter (fst >> (<>) i) |> List.map snd })
        | CancelEditor -> { model with Editor = None }
        | SaveEditor ->
            match model.Editor with
            | None -> model
            | Some ed ->
                let result =
                    readEditor ed
                    |> Result.bind (fun student ->
                        let change =
                            match ed.Mode with
                            | Adding -> Database.add student
                            | Editing _ -> Database.edit student

                        change model.Students |> Result.map (fun db -> db, student))

                match result with
                | Ok(db, student) ->
                    // the saved (normalized) version of the student
                    let saved = Database.tryFind student.Id db |> Option.defaultValue student
                    let before = Database.tryFind student.Id model.Students

                    let audit =
                        match ed.Mode, before with
                        | Adding, _ -> Some(StudentAdded, Audit.describeStudent saved)
                        | Editing _, Some old -> Audit.describeEdit old saved
                        | Editing _, None -> None

                    match audit with
                    | None when ed.Mode <> Adding ->
                        { model with Editor = None; Notice = info "No changes to save." }
                    | _ ->
                        let verb = if ed.Mode = Adding then "added" else "updated"

                        let updated =
                            { (persist db model (sprintf "Student '%s' %s." saved.Name verb)) with
                                Editor = None
                                SelectedId = Some saved.Id }

                        match audit with
                        | Some(action, details) -> log action details updated
                        | None -> updated
                | Error errors -> model |> updateEditor (fun ed -> { ed with Errors = errors })

        | AskDelete id -> { model with ConfirmDelete = Some id; Editor = None }
        | ConfirmDeleteNo -> { model with ConfirmDelete = None }
        | ConfirmDeleteYes ->
            match model.ConfirmDelete with
            | None -> model
            | Some id ->
                let removed = Database.tryFind id model.Students
                let name = removed |> Option.map (fun s -> s.Name) |> Option.defaultValue "Student"

                match Database.remove id model.Students with
                | Ok db ->
                    { (persist db model (sprintf "'%s' was removed." name)) with
                        ConfirmDelete = None
                        SelectedId = db |> List.tryHead |> Option.map (fun s -> s.Id) }
                    |> log StudentRemoved (removed |> Option.map Audit.describeStudent |> Option.defaultValue name)
                | Error errs -> { model with ConfirmDelete = None; Notice = error (String.Join(" ", errs)) }

        | ExportReport ->
            let students = groupStudents model

            match Storage.exportReport (groupLabel model) students with
            | Ok path ->
                { model with Notice = info ("Report exported to " + path) }
                |> log
                    ReportExported
                    (sprintf
                        "%s – %d student(s) → %s"
                        (groupLabel model |> Option.defaultValue "Whole class")
                        students.Length
                        (IO.Path.GetFileName path))
            | Error e -> { model with Notice = error ("Export failed: " + e) }
        | DismissNotice -> { model with Notice = None }
