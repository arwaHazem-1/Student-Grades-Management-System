/// Core data types of the Student Grades Management System.
module StudentGrades.Domain

/// A single grade a student earned in one subject (score is out of 100).
type Grade = { Subject: string; Score: float }

/// A student record: ID, name and the list of grades.
type Student =
    { Id: int
      Name: string
      Grades: Grade list }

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
