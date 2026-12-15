/// Reports page: full class statistics, per-subject breakdown and the ranking table.
module StudentGrades.ReportsView

open Avalonia.Controls
open Avalonia.Controls.Primitives
open Avalonia.FuncUI
open Avalonia.FuncUI.DSL
open Avalonia.FuncUI.Types
open Avalonia.Layout
open Avalonia.Media
open StudentGrades.Domain
open StudentGrades.Statistics
open StudentGrades.State
open StudentGrades.UI

let private keyValue (key: string) (value: string) (color: string) : IView =
    Border.create
        [ Border.borderBrush Palette.border
          Border.borderThickness (0.0, 0.0, 0.0, 1.0)
          Border.padding (4.0, 10.0)
          Border.margin (8.0, 0.0)
          Border.child (
              DockPanel.create
                  [ DockPanel.children
                        [ TextBlock.create
                              [ DockPanel.dock Dock.Right
                                TextBlock.text value
                                TextBlock.fontWeight FontWeight.SemiBold
                                TextBlock.foreground color ]
                          label key ] ]
          ) ]

let private statsCard (stats: ClassStats) : IView =
    let entry (e: GradeEntry option) =
        e |> Option.map (fun e -> sprintf "%s  (%s, %s)" (f1 e.Score) e.StudentName e.Subject) |> Option.defaultValue "—"

    let student (s: StudentSummary option) =
        s |> Option.map (fun s -> sprintf "%s  (%s)" s.Student.Name (f1 s.Average)) |> Option.defaultValue "—"

    let range =
        match stats.TopStudent, stats.BottomStudent with
        | Some t, Some b -> f1 (t.Average - b.Average)
        | _ -> "—"

    section "Class statistics" []
    <| StackPanel.create
        [ StackPanel.children
              [ UniformGrid.create
                    [ UniformGrid.columns 2
                      UniformGrid.children
                          [ keyValue "Total students" (string stats.TotalStudents) Palette.text
                            keyValue "Students with grades" (string stats.GradedStudents) Palette.text
                            keyValue "Total grades recorded" (string stats.TotalGrades) Palette.text
                            keyValue "Class average" (fOpt stats.ClassAverage) Palette.primary
                            keyValue "Median average" (fOpt stats.Median) Palette.text
                            keyValue "Standard deviation" (fOpt stats.StdDev) Palette.text
                            keyValue "Passed" (sprintf "%d  (%s)" stats.PassCount (pct stats.PassRate)) Palette.success
                            keyValue "Failed" (sprintf "%d  (%s)" stats.FailCount (pct stats.FailRate)) Palette.danger
                            keyValue "Average range" range Palette.text
                            keyValue "Pass mark" (sprintf "%g / 100" Rules.PassMark) Palette.text ] ]
                // long values get the full width
                keyValue "Highest grade" (entry stats.HighestGrade) Palette.success
                keyValue "Lowest grade" (entry stats.LowestGrade) Palette.danger
                keyValue "Highest average" (student stats.TopStudent) Palette.success
                keyValue "Lowest average" (student stats.BottomStudent) Palette.danger ] ]

let private subjectsTable (stats: ClassStats) : IView =
    let cols = "2*,1*,1.2*,1.2*,1.2*,1.3*"

    section "Subject breakdown" []
    <| match stats.Subjects with
       | [] -> empty "No grades recorded yet."
       | subjects ->
           iv <| StackPanel.create
               [ StackPanel.spacing 2.0
                 StackPanel.children
                     [ tableHeader cols [ "Subject"; "Grades"; "Average"; "Highest"; "Lowest"; "Pass rate" ]
                       for s in subjects do
                           Border.create
                               [ Border.padding (12.0, 9.0)
                                 Border.borderBrush Palette.border
                                 Border.borderThickness (0.0, 0.0, 0.0, 1.0)
                                 Border.child (
                                     Grid.create
                                         [ Grid.columnDefinitions cols
                                           Grid.children (
                                               cells
                                                   [ text 14.0 FontWeight.SemiBold Palette.text s.Subject
                                                     text 14.0 FontWeight.Normal Palette.muted (string s.Count)
                                                     text 14.0 FontWeight.Bold (scoreColor s.Average) (f1 s.Average)
                                                     text 14.0 FontWeight.Normal Palette.success (f1 s.Highest)
                                                     text 14.0 FontWeight.Normal Palette.danger (f1 s.Lowest)
                                                     text 14.0 FontWeight.Normal Palette.text (pct s.PassRate) ]
                                           ) ]
                                 ) ] ] ]

let private rankingTable (students: Student list) dispatch : IView =
    let cols = "50,50,*,70,80,140,140,50,70"
    let ranked = ranking students
    let ungraded = students |> List.filter (fun s -> s.Grades.IsEmpty)

    section "Student ranking" [ small "click a row to open the student" ]
    <| StackPanel.create
        [ StackPanel.spacing 2.0
          StackPanel.children
              [ tableHeader cols [ "Rank"; "ID"; "Name"; "Subjects"; "Average"; "Best"; "Weakest"; "Grade"; "Status" ]
                match ranked with
                | [] -> empty "No graded students yet."
                | _ -> ()
                for r in ranked do
                    let gradeText = Option.map (fun (g: Grade) -> sprintf "%s %s" g.Subject (f1 g.Score)) >> Option.defaultValue "—"

                    Button.create
                        [ Button.classes [ "row" ]
                          Button.onClick ((fun _ -> dispatch (OpenStudent r.Student.Id)), SubPatchOptions.Always)
                          Button.content (
                              Grid.create
                                  [ Grid.columnDefinitions cols
                                    Grid.children (
                                        cells
                                            [ text 14.0 FontWeight.Bold Palette.faint (sprintf "#%d" r.Rank)
                                              text 13.0 FontWeight.Normal Palette.muted (string r.Student.Id)
                                              text 14.0 FontWeight.SemiBold Palette.text r.Student.Name
                                              text 14.0 FontWeight.Normal Palette.muted (string r.Student.Grades.Length)
                                              text 14.0 FontWeight.Bold (scoreColor r.Average) (f1 r.Average)
                                              text 13.0 FontWeight.Normal Palette.success (gradeText (bestGrade r.Student))
                                              text 13.0 FontWeight.Normal Palette.danger (gradeText (worstGrade r.Student))
                                              letterPill r.Letter
                                              statusPill r.Passed ]
                                    ) ]
                          ) ]
                if not ungraded.IsEmpty then
                    TextBlock.create
                        [ TextBlock.margin (12.0, 10.0, 0.0, 0.0)
                          TextBlock.foreground Palette.faint
                          TextBlock.fontSize 12.0
                          TextBlock.textWrapping TextWrapping.Wrap
                          TextBlock.text (
                              sprintf
                                  "Not ranked (no grades yet): %s"
                                  (ungraded |> List.map (fun s -> s.Name) |> String.concat ", ")
                          ) ] ] ]

let view (model: Model) (dispatch: Msg -> unit) : IView =
    let stats = classStats model.Students

    StackPanel.create
        [ StackPanel.children
              [ Grid.create
                    [ Grid.columnDefinitions "*,*"
                      Grid.children
                          [ ContentControl.create [ Grid.column 0; ContentControl.content (statsCard stats) ]
                            ContentControl.create [ Grid.column 1; ContentControl.content (subjectsTable stats) ] ] ]
                rankingTable model.Students dispatch ] ]
