/// Saving / loading the database as JSON, and exporting reports as CSV.
module StudentGrades.Storage

open System
open System.IO
open System.Text.Json
open StudentGrades.Domain
open StudentGrades.Statistics

// System.Text.Json cannot read F# lists directly, so we use simple DTOs with arrays.
type GradeDto = { Subject: string; Score: float }
type StudentDto =
    { Id: int
      Name: string
      Department: string
      ClassName: string
      Semester: string
      Grades: GradeDto[] }

type AuditDto =
    { Time: DateTime
      User: string
      Role: string
      Action: string
      Details: string }

let private orEmpty (s: string) = if isNull s then "" else s

let private toDto (s: Student) : StudentDto =
    { Id = s.Id
      Name = s.Name
      Department = s.Department
      ClassName = s.ClassName
      Semester = s.Semester
      Grades = s.Grades |> List.map (fun g -> { GradeDto.Subject = g.Subject; Score = g.Score }) |> List.toArray }

let private ofDto (d: StudentDto) : Student =
    { Id = d.Id
      Name = orEmpty d.Name
      // files from the first version have no group fields: they become "Unassigned"
      Department = orEmpty d.Department
      ClassName = orEmpty d.ClassName
      Semester = orEmpty d.Semester
      Grades =
        (if isNull d.Grades then [] else List.ofArray d.Grades)
        |> List.map (fun g -> { Grade.Subject = g.Subject; Score = g.Score }) }

let private options = JsonSerializerOptions(WriteIndented = true, PropertyNameCaseInsensitive = true)

/// Folder where data and reports are kept: ./data in the folder the app is started from,
/// or Application Support/StudentGrades when launched as a packaged macOS .app.
let dataFolder =
    let dir =
        if AppContext.BaseDirectory.Contains ".app/" then
            Path.Combine(Environment.GetFolderPath Environment.SpecialFolder.LocalApplicationData, "StudentGrades")
        else
            Path.Combine(Directory.GetCurrentDirectory(), "data")

    Directory.CreateDirectory dir |> ignore
    dir

let dataFile = Path.Combine(dataFolder, "students.json")

let auditFile = Path.Combine(dataFolder, "audit_log.json")

let saveAudit (log: AuditEntry list) : Result<unit, string> =
    try
        let dtos =
            log
            |> List.map (fun e ->
                { Time = e.Time
                  User = e.User
                  Role = e.Role
                  Action = string e.Action
                  Details = e.Details })
            |> List.toArray

        File.WriteAllText(auditFile, JsonSerializer.Serialize(dtos, options))
        Ok()
    with ex ->
        Error ex.Message

/// Loads the audit log (newest first). A missing or unreadable file gives an empty log.
let loadAudit () : AuditEntry list =
    try
        if File.Exists auditFile then
            JsonSerializer.Deserialize<AuditDto[]>(File.ReadAllText auditFile, options)
            |> Option.ofObj
            |> Option.map List.ofArray
            |> Option.defaultValue []
            |> List.choose (fun d ->
                Audit.tryParseAction (orEmpty d.Action)
                |> Option.map (fun a ->
                    { AuditEntry.Time = d.Time
                      User = orEmpty d.User
                      Role = orEmpty d.Role
                      Action = a
                      Details = orEmpty d.Details }))
            |> List.sortByDescending (fun e -> e.Time)
        else
            []
    with _ ->
        []

let save (students: Student list) : Result<unit, string> =
    try
        let json = JsonSerializer.Serialize(students |> List.map toDto |> List.toArray, options)
        File.WriteAllText(dataFile, json)
        Ok()
    with ex ->
        Error ex.Message

/// Loads the saved database; on first run creates it from the sample data.
let load () : Student list * string option =
    try
        if File.Exists dataFile then
            let dtos = JsonSerializer.Deserialize<StudentDto[]>(File.ReadAllText dataFile, options)
            (if isNull dtos then [] else dtos |> Array.map ofDto |> List.ofArray), None
        else
            save Database.sample |> ignore
            Database.sample, None
    with ex ->
        Database.sample, Some(sprintf "Could not read %s (%s). Sample data loaded instead." dataFile ex.Message)

let private csvField (text: string) =
    if text.Contains "," || text.Contains "\"" then
        "\"" + text.Replace("\"", "\"\"") + "\""
    else
        text

let private safeName (s: string) =
    String(s.ToCharArray() |> Array.map (fun c -> if Char.IsLetterOrDigit c then c else '_'))

/// Writes the class report as CSV and returns the file path.
/// `groupLabel` names the group the report was filtered by (None = whole class).
let exportReport (groupLabel: string option) (students: Student list) : Result<string, string> =
    try
        let stats = classStats students
        let subjects = stats.Subjects |> List.map (fun s -> s.Subject)
        let f1 (x: float) = x.ToString("0.0", Globalization.CultureInfo.InvariantCulture)
        let fo = Option.map f1 >> Option.defaultValue "-"

        let lines =
            [ match groupLabel with
              | Some g -> yield "Group," + csvField g
              | None -> yield "Group,Whole class"
              yield "Rank,ID,Name,Department,Class,Semester," + String.Join(",", subjects |> List.map csvField) + ",Average,Letter,Status"
              for r in ranking students do
                  let scores =
                      subjects
                      |> List.map (fun subj ->
                          r.Student.Grades
                          |> List.tryFind (fun g -> g.Subject = subj)
                          |> Option.map (fun g -> f1 g.Score)
                          |> Option.defaultValue "")

                  yield
                      String.Join(
                          ",",
                          [ string r.Rank
                            string r.Student.Id
                            csvField r.Student.Name
                            csvField r.Student.Department
                            csvField r.Student.ClassName
                            csvField r.Student.Semester ]
                          @ scores
                          @ [ f1 r.Average; r.Letter; (if r.Passed then "Pass" else "Fail") ]
                      )
              yield ""
              yield "Class statistics"
              yield sprintf "Students,%d" stats.TotalStudents
              yield sprintf "Class average,%s" (fo stats.ClassAverage)
              yield sprintf "Median,%s" (fo stats.Median)
              yield sprintf "Standard deviation,%s" (fo stats.StdDev)
              yield sprintf "Pass rate %%,%s" (f1 stats.PassRate)
              yield sprintf "Fail rate %%,%s" (f1 stats.FailRate)
              match stats.HighestGrade with
              | Some h -> yield sprintf "Highest grade,%s (%s - %s)" (f1 h.Score) (csvField h.StudentName) h.Subject
              | None -> ()
              match stats.LowestGrade with
              | Some l -> yield sprintf "Lowest grade,%s (%s - %s)" (f1 l.Score) (csvField l.StudentName) l.Subject
              | None -> () ]

        let path =
            let suffix = groupLabel |> Option.map (fun g -> "_" + safeName g) |> Option.defaultValue ""
            Path.Combine(dataFolder, sprintf "class_report%s_%s.csv" suffix (DateTime.Now.ToString "yyyyMMdd_HHmmss"))

        File.WriteAllLines(path, lines)
        Ok path
    with ex ->
        Error ex.Message
