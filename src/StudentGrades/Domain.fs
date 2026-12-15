/// Core data types of the Student Grades Management System.
module StudentGrades.Domain

/// A single grade a student earned in one subject (score is out of 100).
type Grade = { Subject: string; Score: float }

/// A student record: ID, name, the groups the student belongs to, and the list of grades.
type Student =
    { Id: int
      Name: string
      Department: string // e.g. "Computer Science"
      ClassName: string  // e.g. "Year 3" or "Section A"
      Semester: string   // e.g. "Fall 2026"
      Grades: Grade list }

/// The ways students can be grouped (class / section management).
type GroupBy =
    | ByDepartment
    | ByClass
    | BySemester

module Group =
    [<Literal>]
    let Unassigned = "Unassigned"

    let all = [ ByDepartment; ByClass; BySemester ]

    let name =
        function
        | ByDepartment -> "Department"
        | ByClass -> "Class"
        | BySemester -> "Semester"

    /// The raw group value of a student for one grouping.
    let raw (by: GroupBy) (s: Student) =
        match by with
        | ByDepartment -> s.Department
        | ByClass -> s.ClassName
        | BySemester -> s.Semester

    /// The group a student belongs to ("Unassigned" when the field is empty).
    let of' (by: GroupBy) (s: Student) =
        match (raw by s).Trim() with
        | "" -> Unassigned
        | v -> v

    /// All group names for a grouping, sorted, with "Unassigned" last.
    let values (by: GroupBy) (students: Student list) =
        students
        |> List.map (of' by)
        |> List.distinct
        |> List.sortBy (fun v -> (v = Unassigned), v)

    /// Students in one group (None = every student).
    let filter (by: GroupBy) (value: string option) (students: Student list) =
        match value with
        | None -> students
        | Some v -> students |> List.filter (fun s -> of' by s = v)

/// The two user roles of the system.
type Role =
    | Admin   // full control: add / edit / remove students and grades
    | Viewer  // read-only access to grades and reports

/// A signed-in user.
type Session = { Username: string; Role: Role }

module Role =
    let name =
        function
        | Admin -> "Admin"
        | Viewer -> "Viewer"

    /// Only admins may change the database.
    let canEdit =
        function
        | Admin -> true
        | Viewer -> false

/// Grading rules used across the application.
module Rules =
    /// Minimum average needed to pass.
    [<Literal>]
    let PassMark = 60.0

    [<Literal>]
    let MinScore = 0.0

    [<Literal>]
    let MaxScore = 100.0

    let letter (score: float) =
        if score >= 90.0 then "A"
        elif score >= 80.0 then "B"
        elif score >= 70.0 then "C"
        elif score >= 60.0 then "D"
        else "F"

    let isPass (average: float) = average >= PassMark

    let letters = [ "A"; "B"; "C"; "D"; "F" ]

// ---------------------------------------------------------------------------
// Audit log
// ---------------------------------------------------------------------------

/// Kinds of actions recorded in the audit log.
type AuditAction =
    | UserLogin
    | UserLogout
    | LoginFailed
    | StudentAdded
    | StudentEdited
    | GradesEdited
    | StudentRemoved
    | ReportExported

/// One line of the audit log: who did what, and when.
type AuditEntry =
    { Time: System.DateTime
      User: string
      Role: string
      Action: AuditAction
      Details: string }
