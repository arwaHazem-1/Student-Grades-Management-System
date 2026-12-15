/// Dashboard: class-wide statistics, pass/fail rate, highest/lowest grades, charts.
module StudentGrades.DashboardView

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

/// A KPI tile: coloured icon, caption, big value and a sub line.
let private statCard (icon: string) (color: string) (soft: string) (caption: string) (value: string) (sub: string) : IView =
    card 18.0
    <| DockPanel.create
        [ DockPanel.children
              [ Border.create
                    [ DockPanel.dock Dock.Left
                      Border.width 46.0
                      Border.height 46.0
                      Border.cornerRadius 12.0
                      Border.background soft
                      Border.margin (0.0, 0.0, 14.0, 0.0)
                      Border.verticalAlignment VerticalAlignment.Top
                      Border.child (
                          TextBlock.create
                              [ TextBlock.text icon
                                TextBlock.fontSize 20.0
                                TextBlock.fontWeight FontWeight.Bold
                                TextBlock.foreground color
                                TextBlock.horizontalAlignment HorizontalAlignment.Center
                                TextBlock.verticalAlignment VerticalAlignment.Center ]
                      ) ]
                StackPanel.create
                    [ StackPanel.spacing 2.0
                      StackPanel.children
                          [ label caption
                            text 26.0 FontWeight.Bold Palette.text value
                            small sub ] ] ] ]

/// Card describing one extreme grade (highest / lowest).
let private gradeCard (caption: string) (icon: string) (color: string) (soft: string) (entry: GradeEntry option) dispatch : IView =
    match entry with
    | None -> statCard icon color soft caption "—" "No grades yet"
    | Some e ->
        Button.create
            [ Button.classes [ "tile" ]
              Button.onClick ((fun _ -> dispatch (OpenStudent e.StudentId)), SubPatchOptions.Always)
              Button.content (statCard icon color soft caption (f1 e.Score) (sprintf "%s · %s" e.StudentName e.Subject)) ]

let private studentCard (caption: string) (icon: string) (color: string) (soft: string) (s: StudentSummary option) dispatch : IView =
    match s with
    | None -> statCard icon color soft caption "—" "No students yet"
    | Some r ->
        Button.create
            [ Button.classes [ "tile" ]
              Button.onClick ((fun _ -> dispatch (OpenStudent r.Student.Id)), SubPatchOptions.Always)
              Button.content (statCard icon color soft caption (f1 r.Average) (sprintf "%s · average" r.Student.Name)) ]

let private passFailCard (stats: ClassStats) : IView =
    section "Pass / Fail rate" [ pill (sprintf "Pass mark %g" Rules.PassMark) Palette.muted "#F3F4F6" ]
    <| StackPanel.create
        [ StackPanel.spacing 16.0
          StackPanel.children
              [ StackPanel.create
                    [ StackPanel.orientation Orientation.Horizontal
                      StackPanel.spacing 8.0
                      StackPanel.children
                          [ text 40.0 FontWeight.Bold Palette.success (pct stats.PassRate)
                            label "of graded students passed" ] ]
                ProgressBar.create
                    [ ProgressBar.minimum 0.0
                      ProgressBar.maximum 100.0
                      ProgressBar.value stats.PassRate
                      ProgressBar.height 16.0
                      ProgressBar.minHeight 16.0
                      ProgressBar.cornerRadius 8.0
                      ProgressBar.foreground Palette.success
                      ProgressBar.background (if stats.GradedStudents = 0 then "#EEF0F5" else "#FCA5A5") ]
                UniformGrid.create
                    [ UniformGrid.columns 2
                      UniformGrid.children
                          [ StackPanel.create
                                [ StackPanel.children
                                      [ text 22.0 FontWeight.Bold Palette.success (string stats.PassCount)
                                        label (sprintf "Passed (%s)" (pct stats.PassRate)) ] ]
                            StackPanel.create
                                [ StackPanel.children
                                      [ text 22.0 FontWeight.Bold Palette.danger (string stats.FailCount)
                                        label (sprintf "Failed (%s)" (pct stats.FailRate)) ] ] ] ] ] ]

/// Column chart of how many students got each letter grade.
let private distributionCard (stats: ClassStats) : IView =
    let maxCount = stats.Distribution |> List.map snd |> List.fold max 1
    let chartHeight = 150.0

    section "Grade distribution" [ small "by student average" ]
    <| Grid.create
        [ Grid.columnDefinitions "*,*,*,*,*"
          Grid.rowDefinitions (sprintf "%g,Auto" (chartHeight + 24.0))
          Grid.children
              [ for i, (letter, count) in List.indexed stats.Distribution do
                    StackPanel.create
                        [ Grid.column i
                          Grid.row 0
                          StackPanel.verticalAlignment VerticalAlignment.Bottom
                          StackPanel.spacing 4.0
                          StackPanel.children
                              [ TextBlock.create
                                    [ TextBlock.text (string count)
                                      TextBlock.fontWeight FontWeight.SemiBold
                                      TextBlock.foreground Palette.text
                                      TextBlock.horizontalAlignment HorizontalAlignment.Center ]
                                Border.create
                                    [ Border.height (max 4.0 (float count / float maxCount * chartHeight))
                                      Border.width 44.0
                                      Border.cornerRadius (6.0, 6.0, 0.0, 0.0)
                                      Border.background (letterColor letter) ] ] ]
                    TextBlock.create
                        [ Grid.column i
                          Grid.row 1
                          TextBlock.text letter
                          TextBlock.margin (0.0, 8.0, 0.0, 0.0)
                          TextBlock.fontWeight FontWeight.Bold
                          TextBlock.foreground (letterColor letter)
                          TextBlock.horizontalAlignment HorizontalAlignment.Center ] ] ]

let private subjectsCard (stats: ClassStats) : IView =
    section "Subject averages" []
    <| match stats.Subjects with
       | [] -> empty "No grades recorded yet."
       | subjects ->
           iv <| StackPanel.create
               [ StackPanel.spacing 14.0
                 StackPanel.children
                     [ for s in subjects ->
                           Grid.create
                               [ Grid.columnDefinitions "110,*,50"
                                 Grid.children
                                     [ TextBlock.create
                                           [ Grid.column 0
                                             TextBlock.text s.Subject
                                             TextBlock.foreground Palette.text
                                             TextBlock.textTrimming TextTrimming.CharacterEllipsis
                                             TextBlock.verticalAlignment VerticalAlignment.Center ]
                                       ContentControl.create
                                           [ Grid.column 1
                                             ContentControl.margin (8.0, 0.0)
                                             ContentControl.content (bar s.Average 100.0 (scoreColor s.Average) 10.0) ]
                                       TextBlock.create
                                           [ Grid.column 2
                                             TextBlock.text (f1 s.Average)
                                             TextBlock.fontWeight FontWeight.SemiBold
                                             TextBlock.foreground (scoreColor s.Average)
                                             TextBlock.horizontalAlignment HorizontalAlignment.Right
                                             TextBlock.verticalAlignment VerticalAlignment.Center ] ] ] ] ]

let private topStudentsCard (students: Student list) dispatch : IView =
    let ranked = ranking students

    section "Top students" [ button [ "link" ] "View all →" (fun () -> dispatch (GoTo Reports)) ]
    <| match ranked with
       | [] -> empty "No graded students yet."
       | _ ->
           iv <| StackPanel.create
               [ StackPanel.spacing 2.0
                 StackPanel.children
                     [ for r in List.truncate 5 ranked ->
                           Button.create
                               [ Button.classes [ "row" ]
                                 Button.onClick ((fun _ -> dispatch (OpenStudent r.Student.Id)), SubPatchOptions.Always)
                                 Button.content (
                                     Grid.create
                                         [ Grid.columnDefinitions "32,44,*,60,46"
                                           Grid.children (
                                               cells
                                                   [ text 14.0 FontWeight.Bold Palette.faint (sprintf "#%d" r.Rank)
                                                     avatar 34.0 r.Student.Name
                                                     text 14.0 FontWeight.SemiBold Palette.text r.Student.Name
                                                     text 14.0 FontWeight.Bold (scoreColor r.Average) (f1 r.Average)
                                                     letterPill r.Letter ]
                                           ) ]
                                 ) ] ] ]

let view (model: Model) (dispatch: Msg -> unit) : IView =
    let stats = classStats (groupStudents model)

    StackPanel.create
        [ StackPanel.children
              [ UniformGrid.create
                    [ UniformGrid.columns 4
                      UniformGrid.children
                          [ statCard "#" Palette.primary Palette.primarySoft "Total students" (string stats.TotalStudents) (sprintf "%d grades recorded" stats.TotalGrades)
                            statCard "x̄" Palette.info Palette.infoSoft "Class average" (fOpt stats.ClassAverage) (sprintf "Median %s · Std dev %s" (fOpt stats.Median) (fOpt stats.StdDev))
                            statCard "✓" Palette.success Palette.successSoft "Pass rate" (pct stats.PassRate) (sprintf "%d of %d students" stats.PassCount stats.GradedStudents)
                            statCard "✕" Palette.danger Palette.dangerSoft "Fail rate" (pct stats.FailRate) (sprintf "%d of %d students" stats.FailCount stats.GradedStudents) ] ]
                UniformGrid.create
                    [ UniformGrid.columns 4
                      UniformGrid.children
                          [ gradeCard "Highest grade" "▲" Palette.success Palette.successSoft stats.HighestGrade dispatch
                            gradeCard "Lowest grade" "▼" Palette.danger Palette.dangerSoft stats.LowestGrade dispatch
                            studentCard "Top student" "★" Palette.warning Palette.warningSoft stats.TopStudent dispatch
                            studentCard "Lowest average" "!" "#7C3AED" "#EDE9FE" stats.BottomStudent dispatch ] ]
                Grid.create
                    [ Grid.columnDefinitions "*,*"
                      Grid.children
                          [ ContentControl.create [ Grid.column 0; ContentControl.content (passFailCard stats) ]
                            ContentControl.create [ Grid.column 1; ContentControl.content (distributionCard stats) ] ] ]
                Grid.create
                    [ Grid.columnDefinitions "*,*"
                      Grid.children
                          [ ContentControl.create [ Grid.column 0; ContentControl.content (subjectsCard stats) ]
                            ContentControl.create [ Grid.column 1; ContentControl.content (topStudentsCard (groupStudents model) dispatch) ] ] ] ] ]
