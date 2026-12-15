/// Grade calculations: individual averages and class-wide statistics.
module StudentGrades.Statistics

open StudentGrades.Domain

// ---------------------------------------------------------------------------
// Generic helpers
// ---------------------------------------------------------------------------

let mean (xs: float list) =
    match xs with
    | [] -> None
    | _ -> Some(List.average xs)

let median (xs: float list) =
    match List.sort xs with
    | [] -> None
    | sorted ->
        let n = List.length sorted
        if n % 2 = 1 then
            Some sorted.[n / 2]
        else
            Some((sorted.[n / 2 - 1] + sorted.[n / 2]) / 2.0)

/// Population standard deviation.
let stdDev (xs: float list) =
    match mean xs with
    | None -> None
    | Some m -> xs |> List.averageBy (fun x -> (x - m) ** 2.0) |> sqrt |> Some

let percent (part: int) (total: int) =
    if total = 0 then 0.0 else float part * 100.0 / float total

// ---------------------------------------------------------------------------
// Individual student
// ---------------------------------------------------------------------------

/// Average of a student's grades (None when the student has no grades yet).
let average (student: Student) =
    student.Grades |> List.map (fun g -> g.Score) |> mean

let bestGrade (student: Student) =
    match student.Grades with
    | [] -> None
    | gs -> Some(List.maxBy (fun g -> g.Score) gs)

let worstGrade (student: Student) =
    match student.Grades with
    | [] -> None
    | gs -> Some(List.minBy (fun g -> g.Score) gs)

/// A row of the ranking / report.
type StudentSummary =
    { Student: Student
      Average: float
      Letter: string
      Passed: bool
      Rank: int }

/// Students that have grades, ranked from highest to lowest average.
let ranking (students: Student list) : StudentSummary list =
    students
    |> List.choose (fun s -> average s |> Option.map (fun avg -> s, avg))
    |> List.sortByDescending snd
    |> List.mapi (fun i (s, avg) ->
        { Student = s
          Average = avg
          Letter = Rules.letter avg
          Passed = Rules.isPass avg
          Rank = i + 1 })

// ---------------------------------------------------------------------------
// Class-wide statistics
// ---------------------------------------------------------------------------

/// One individual grade together with its owner.
type GradeEntry =
    { StudentId: int
      StudentName: string
      Subject: string
      Score: float }

type SubjectStats =
    { Subject: string
      Count: int
      Average: float
      Highest: float
      Lowest: float
      PassRate: float }

type ClassStats =
    { TotalStudents: int
      GradedStudents: int
      TotalGrades: int
      ClassAverage: float option
      Median: float option
      StdDev: float option
      PassCount: int
      FailCount: int
      PassRate: float
      FailRate: float
      HighestGrade: GradeEntry option
      LowestGrade: GradeEntry option
      TopStudent: StudentSummary option
      BottomStudent: StudentSummary option
      Distribution: (string * int) list
      Subjects: SubjectStats list }

let allGrades (students: Student list) : GradeEntry list =
    [ for s in students do
          for g in s.Grades ->
              { StudentId = s.Id
                StudentName = s.Name
                Subject = g.Subject
                Score = g.Score } ]

let subjectStats (students: Student list) : SubjectStats list =
    allGrades students
    |> List.groupBy (fun e -> e.Subject)
    |> List.map (fun (subject, entries) ->
        let scores = entries |> List.map (fun e -> e.Score)

        { Subject = subject
          Count = scores.Length
          Average = List.average scores
          Highest = List.max scores
          Lowest = List.min scores
          PassRate = percent (scores |> List.filter Rules.isPass |> List.length) scores.Length })
    |> List.sortBy (fun s -> s.Subject)

let classStats (students: Student list) : ClassStats =
    let ranked = ranking students
    let averages = ranked |> List.map (fun r -> r.Average)
    let grades = allGrades students
    let passCount = ranked |> List.filter (fun r -> r.Passed) |> List.length
    let failCount = ranked.Length - passCount

    { TotalStudents = students.Length
      GradedStudents = ranked.Length
      TotalGrades = grades.Length
      ClassAverage = mean averages
      Median = median averages
      StdDev = stdDev averages
      PassCount = passCount
      FailCount = failCount
      PassRate = percent passCount ranked.Length
      FailRate = percent failCount ranked.Length
      HighestGrade = (if grades.IsEmpty then None else Some(List.maxBy (fun e -> e.Score) grades))
      LowestGrade = (if grades.IsEmpty then None else Some(List.minBy (fun e -> e.Score) grades))
      TopStudent = List.tryHead ranked
      BottomStudent = List.tryLast ranked
      Distribution =
        Rules.letters
        |> List.map (fun l -> l, ranked |> List.filter (fun r -> r.Letter = l) |> List.length)
      Subjects = subjectStats students }

// ---------------------------------------------------------------------------
// Groups (class / department / semester)
// ---------------------------------------------------------------------------

type GroupStats =
    { Group: string
      Students: int
      Average: float option
      PassRate: float
      TopStudent: StudentSummary option }

/// Statistics for every group of a grouping, best average first.
let groupStats (by: GroupBy) (students: Student list) : GroupStats list =
    students
    |> List.groupBy (Group.of' by)
    |> List.map (fun (group, members) ->
        let stats = classStats members

        { Group = group
          Students = members.Length
          Average = stats.ClassAverage
          PassRate = stats.PassRate
          TopStudent = stats.TopStudent })
    |> List.sortByDescending (fun g -> g.Average |> Option.defaultValue -1.0)
