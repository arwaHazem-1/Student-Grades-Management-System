/// Students page: searchable list, student details, and the Admin add/edit/delete tools.
module StudentGrades.StudentsView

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

let private columns = "60,*,90,60,70"

let private chip (active: bool) (caption: string) (msg: Msg) dispatch =
    button (if active then [ "chip"; "active" ] else [ "chip" ]) caption (fun () -> dispatch msg)

let private toolbar (model: Model) (canEdit: bool) dispatch : IView =
    StackPanel.create
        [ StackPanel.spacing 12.0
          StackPanel.margin (0.0, 0.0, 0.0, 12.0)
          StackPanel.children
              [ DockPanel.create
                    [ DockPanel.children
                          [ if canEdit then
                                Button.create
                                    [ DockPanel.dock Dock.Right
                                      Button.classes [ "primary" ]
                                      Button.content "+  Add student"
                                      Button.margin (12.0, 0.0, 0.0, 0.0)
                                      Button.onClick ((fun _ -> dispatch StartAdd), SubPatchOptions.Always) ]
                            TextBox.create
                                [ TextBox.text model.Search
                                  TextBox.watermark "Search by name or ID…"
                                  TextBox.onTextChanged ((fun t -> dispatch (SetSearch t)), SubPatchOptions.Always) ] ] ]
                WrapPanel.create
                    [ WrapPanel.children
                          [ small "SHOW"
                            chip (model.Filter = All) "All" (SetFilter All) dispatch
                            chip (model.Filter = Passing) "Passing" (SetFilter Passing) dispatch
                            chip (model.Filter = Failing) "Failing" (SetFilter Failing) dispatch
                            Border.create [ Border.width 18.0 ]
                            small "SORT"
                            chip (model.Sort = ById) "ID" (SetSort ById) dispatch
                            chip (model.Sort = ByName) "Name" (SetSort ByName) dispatch
                            chip (model.Sort = ByAverageDesc) "Average" (SetSort ByAverageDesc) dispatch ] ] ] ]

/// "Computer Science · Section A · Fall 2026"
let private groupLine (s: Student) =
    Group.all |> List.map (fun by -> Group.of' by s) |> String.concat " · "

let private studentRow (selected: bool) (s: Student) dispatch : IView =
    let avg = average s

    Button.create
        [ Button.classes (if selected then [ "row"; "selected" ] else [ "row" ])
          Button.onClick ((fun _ -> dispatch (Select s.Id)), SubPatchOptions.Always)
          Button.content (
              Grid.create
                  [ Grid.columnDefinitions columns
                    Grid.children (
                        cells
                            [ text 13.0 FontWeight.Normal Palette.muted (string s.Id)
                              StackPanel.create
                                  [ StackPanel.orientation Orientation.Horizontal
                                    StackPanel.spacing 10.0
                                    StackPanel.children
                                        [ avatar 30.0 s.Name
                                          StackPanel.create
                                              [ StackPanel.verticalAlignment VerticalAlignment.Center
                                                StackPanel.children
                                                    [ text 14.0 FontWeight.SemiBold Palette.text s.Name
                                                      small (groupLine s) ] ] ] ]
                              (match avg with
                               | Some a -> text 14.0 FontWeight.Bold (scoreColor a) (f1 a)
                               | None -> small "no grades")
                              (match avg with
                               | Some a -> letterPill (Rules.letter a)
                               | None -> small "—")
                              (match avg with
                               | Some a -> statusPill (Rules.isPass a)
                               | None -> small "—") ]
                    ) ]
          ) ]

let private listPanel (model: Model) (canEdit: bool) dispatch : IView =
    let students = visibleStudents model

    card 20.0
    <| DockPanel.create
        [ DockPanel.children
              [ ContentControl.create [ DockPanel.dock Dock.Top; ContentControl.content (toolbar model canEdit dispatch) ]
                ContentControl.create
                    [ DockPanel.dock Dock.Top
                      ContentControl.margin (0.0, 0.0, 0.0, 4.0)
                      ContentControl.content (tableHeader columns [ "ID"; "Student"; "Average"; "Grade"; "Status" ]) ]
                TextBlock.create
                    [ DockPanel.dock Dock.Bottom
                      TextBlock.margin (4.0, 10.0, 0.0, 0.0)
                      TextBlock.foreground Palette.faint
                      TextBlock.fontSize 12.0
                      TextBlock.text (sprintf "Showing %d of %d students" students.Length model.Students.Length) ]
                ScrollViewer.create
                    [ ScrollViewer.content (
                          match students with
                          | [] -> empty "No students match your search."
                          | _ ->
                              iv <| StackPanel.create
                                  [ StackPanel.spacing 2.0
                                    StackPanel.children
                                        [ for s in students -> studentRow (model.SelectedId = Some s.Id) s dispatch ] ]
                      ) ] ] ]

// ---------------------------------------------------------------------------
// Details panel
// ---------------------------------------------------------------------------

let private infoBox (caption: string) (value: string) (color: string) : IView =
    Border.create
        [ Border.background "#F9FAFB"
          Border.cornerRadius 10.0
          Border.padding 12.0
          Border.margin 4.0
          Border.child (
              StackPanel.create
                  [ StackPanel.spacing 2.0
                    StackPanel.children [ small caption; text (if value.Length > 9 then 15.0 else 18.0) FontWeight.Bold color value ] ]
          ) ]

let private deleteConfirm (s: Student) dispatch : IView =
    Border.create
        [ Border.background Palette.dangerSoft
          Border.borderBrush "#FCA5A5"
          Border.borderThickness 1.0
          Border.cornerRadius 10.0
          Border.padding 14.0
          Border.child (
              StackPanel.create
                  [ StackPanel.spacing 10.0
                    StackPanel.children
                        [ TextBlock.create
                              [ TextBlock.text (sprintf "Remove %s (ID %d) and all their grades? This cannot be undone." s.Name s.Id)
                                TextBlock.textWrapping TextWrapping.Wrap
                                TextBlock.foreground "#991B1B" ]
                          StackPanel.create
                              [ StackPanel.orientation Orientation.Horizontal
                                StackPanel.spacing 8.0
                                StackPanel.children
                                    [ button [ "danger" ] "Yes, remove" (fun () -> dispatch ConfirmDeleteYes)
                                      button [ "ghost" ] "Cancel" (fun () -> dispatch ConfirmDeleteNo) ] ] ] ]
          ) ]

let private details (model: Model) (canEdit: bool) (s: Student) dispatch : IView =
    let avg = average s
    let rank = ranking model.Students |> List.tryFind (fun r -> r.Student.Id = s.Id)

    StackPanel.create
        [ StackPanel.spacing 16.0
          StackPanel.children
              [ DockPanel.create
                    [ DockPanel.children
                          [ ContentControl.create
                                [ DockPanel.dock Dock.Left
                                  ContentControl.margin (0.0, 0.0, 14.0, 0.0)
                                  ContentControl.content (avatar 56.0 s.Name) ]
                            StackPanel.create
                                [ StackPanel.verticalAlignment VerticalAlignment.Center
                                  StackPanel.spacing 4.0
                                  StackPanel.children
                                      [ text 20.0 FontWeight.Bold Palette.text s.Name
                                        StackPanel.create
                                            [ StackPanel.orientation Orientation.Horizontal
                                              StackPanel.spacing 6.0
                                              StackPanel.children
                                                  [ pill (sprintf "ID %d" s.Id) Palette.muted "#F3F4F6"
                                                    match avg with
                                                    | Some a ->
                                                        letterPill (Rules.letter a)
                                                        statusPill (Rules.isPass a)
                                                    | None -> () ] ] ] ] ] ]
                WrapPanel.create
                    [ WrapPanel.children
                          [ for by in Group.all ->
                                Border.create
                                    [ Border.background "#F9FAFB"
                                      Border.borderBrush Palette.border
                                      Border.borderThickness 1.0
                                      Border.cornerRadius 8.0
                                      Border.padding (10.0, 5.0)
                                      Border.margin (0.0, 0.0, 6.0, 6.0)
                                      Border.child (
                                          StackPanel.create
                                              [ StackPanel.orientation Orientation.Horizontal
                                                StackPanel.spacing 6.0
                                                StackPanel.children
                                                    [ small (Group.name by)
                                                      text 13.0 FontWeight.SemiBold Palette.text (Group.of' by s) ] ]
                                      ) ] ] ]
                UniformGrid.create
                    [ UniformGrid.columns 3
                      UniformGrid.children
                          [ infoBox "Average" (fOpt avg) (avg |> Option.map scoreColor |> Option.defaultValue Palette.faint)
                            infoBox
                                "Class rank"
                                (rank |> Option.map (fun r -> sprintf "#%d / %d" r.Rank (ranking model.Students).Length) |> Option.defaultValue "—")
                                Palette.primary
                            infoBox "Subjects" (string s.Grades.Length) Palette.text ] ]
                UniformGrid.create
                    [ UniformGrid.columns 2
                      UniformGrid.children
                          [ infoBox
                                "Best subject"
                                (bestGrade s |> Option.map (fun g -> sprintf "%s  %s" g.Subject (f1 g.Score)) |> Option.defaultValue "—")
                                Palette.success
                            infoBox
                                "Weakest subject"
                                (worstGrade s |> Option.map (fun g -> sprintf "%s  %s" g.Subject (f1 g.Score)) |> Option.defaultValue "—")
                                Palette.danger ] ]
                text 15.0 FontWeight.SemiBold Palette.text "Grades"
                (match s.Grades with
                 | [] -> empty (if canEdit then "No grades yet – click Edit to add some." else "No grades yet.")
                 | grades ->
                     iv <| StackPanel.create
                         [ StackPanel.spacing 12.0
                           StackPanel.children
                               [ for g in grades ->
                                     Grid.create
                                         [ Grid.columnDefinitions "110,*,48,36"
                                           Grid.children (
                                               cells
                                                   [ text 14.0 FontWeight.Normal Palette.text g.Subject
                                                     ContentControl.create
                                                         [ ContentControl.margin (8.0, 0.0)
                                                           ContentControl.content (bar g.Score 100.0 (scoreColor g.Score) 8.0) ]
                                                     text 14.0 FontWeight.Bold (scoreColor g.Score) (f1 g.Score)
                                                     text 12.0 FontWeight.SemiBold (letterColor (Rules.letter g.Score)) (Rules.letter g.Score) ]
                                           ) ] ] ])
                if canEdit then
                    match model.ConfirmDelete with
                    | Some id when id = s.Id -> deleteConfirm s dispatch
                    | _ ->
                        StackPanel.create
                            [ StackPanel.orientation Orientation.Horizontal
                              StackPanel.spacing 8.0
                              StackPanel.margin (0.0, 6.0, 0.0, 0.0)
                              StackPanel.children
                                  [ button [ "primary" ] "Edit student" (fun () -> dispatch (StartEdit s.Id))
                                    button [ "danger-outline" ] "Remove" (fun () -> dispatch (AskDelete s.Id)) ] ]
                else
                    Border.create
                        [ Border.background "#F3F4F6"
                          Border.cornerRadius 8.0
                          Border.padding 10.0
                          Border.child (small "Read-only: sign in as Admin to edit or remove students.") ] ] ]

// ---------------------------------------------------------------------------
// Add / edit form (Admin only)
// ---------------------------------------------------------------------------

let private editorView (students: Student list) (ed: Editor) dispatch : IView =
    let adding = ed.Mode = Adding

    /// A text field for one grouping, with quick-pick chips of the groups that already exist.
    let groupField (by: GroupBy) (value: string) (hint: string) : IView =
        let existing =
            Group.values by students
            |> List.filter (fun v -> v <> Group.Unassigned && v <> value.Trim())
            |> List.truncate 4

        StackPanel.create
            [ StackPanel.spacing 4.0
              StackPanel.children
                  [ TextBlock.create
                        [ TextBlock.text (Group.name by)
                          TextBlock.fontSize 13.0
                          TextBlock.fontWeight FontWeight.SemiBold
                          TextBlock.foreground Palette.text ]
                    TextBox.create
                        [ TextBox.text value
                          TextBox.watermark hint
                          TextBox.onTextChanged ((fun t -> dispatch (SetEditorGroup(by, t))), SubPatchOptions.Always) ]
                    WrapPanel.create
                        [ WrapPanel.children
                              [ for v in existing ->
                                    button [ "chip" ] v (fun () -> dispatch (SetEditorGroup(by, v))) ] ] ] ]

    let fieldLabel (s: string) =
        TextBlock.create
            [ TextBlock.text s
              TextBlock.fontSize 13.0
              TextBlock.fontWeight FontWeight.SemiBold
              TextBlock.foreground Palette.text
              TextBlock.margin (0.0, 0.0, 0.0, 6.0) ]

    StackPanel.create
        [ StackPanel.spacing 14.0
          StackPanel.children
              [ StackPanel.create
                    [ StackPanel.spacing 2.0
                      StackPanel.children
                          [ text 20.0 FontWeight.Bold Palette.text (if adding then "Add new student" else "Edit student")
                            label (if adding then "Fill in the details and the grades (0 – 100)." else "Update the name, groups or grades.") ] ]
                Grid.create
                    [ Grid.columnDefinitions "90,12,*"
                      Grid.children
                          [ StackPanel.create
                                [ Grid.column 0
                                  StackPanel.children
                                      [ fieldLabel "ID"
                                        TextBox.create
                                            [ TextBox.text ed.IdText
                                              TextBox.isEnabled adding
                                              TextBox.onTextChanged ((fun t -> dispatch (SetEditorId t)), SubPatchOptions.Always) ] ] ]
                            StackPanel.create
                                [ Grid.column 2
                                  StackPanel.children
                                      [ fieldLabel "Full name"
                                        TextBox.create
                                            [ TextBox.text ed.Name
                                              TextBox.watermark "e.g. Sara Mohamed"
                                              TextBox.onTextChanged ((fun t -> dispatch (SetEditorName t)), SubPatchOptions.Always) ] ] ] ] ]
                groupField ByDepartment ed.Department "e.g. Computer Science"
                Grid.create
                    [ Grid.columnDefinitions "*,12,*"
                      Grid.children
                          [ ContentControl.create
                                [ Grid.column 0
                                  ContentControl.content (groupField ByClass ed.ClassName "e.g. Section A") ]
                            ContentControl.create
                                [ Grid.column 2
                                  ContentControl.content (groupField BySemester ed.Semester "e.g. Fall 2026") ] ] ]
                DockPanel.create
                    [ DockPanel.children
                          [ Button.create
                                [ DockPanel.dock Dock.Right
                                  Button.classes [ "link" ]
                                  Button.content "+ Add subject"
                                  Button.onClick ((fun _ -> dispatch AddRow), SubPatchOptions.Always) ]
                            text 15.0 FontWeight.SemiBold Palette.text "Grades" ] ]
                (match ed.Rows with
                 | [] -> empty "No subjects. Click “+ Add subject”."
                 | rows ->
                     iv <| StackPanel.create
                         [ StackPanel.spacing 8.0
                           StackPanel.children
                               [ for i, r in List.indexed rows ->
                                     Grid.create
                                         [ Grid.columnDefinitions "*,8,90,8,36"
                                           Grid.children
                                               [ TextBox.create
                                                     [ Grid.column 0
                                                       TextBox.text r.Subject
                                                       TextBox.watermark "Subject"
                                                       TextBox.onTextChanged ((fun t -> dispatch (SetRowSubject(i, t))), SubPatchOptions.Always) ]
                                                 TextBox.create
                                                     [ Grid.column 2
                                                       TextBox.text r.Score
                                                       TextBox.watermark "Score"
                                                       TextBox.onTextChanged ((fun t -> dispatch (SetRowScore(i, t))), SubPatchOptions.Always) ]
                                                 Button.create
                                                     [ Grid.column 4
                                                       Button.classes [ "icon" ]
                                                       Button.content "✕"
                                                       ToolTip.tip "Remove this subject"
                                                       Button.onClick ((fun _ -> dispatch (RemoveRow i)), SubPatchOptions.Always) ] ] ] ] ])
                match ed.Errors with
                | [] -> ()
                | errors ->
                    Border.create
                        [ Border.background Palette.dangerSoft
                          Border.cornerRadius 10.0
                          Border.padding 12.0
                          Border.child (
                              StackPanel.create
                                  [ StackPanel.spacing 4.0
                                    StackPanel.children
                                        [ for e in errors ->
                                              TextBlock.create
                                                  [ TextBlock.text ("• " + e)
                                                    TextBlock.foreground "#991B1B"
                                                    TextBlock.textWrapping TextWrapping.Wrap ] ] ]
                          ) ]
                StackPanel.create
                    [ StackPanel.orientation Orientation.Horizontal
                      StackPanel.spacing 8.0
                      StackPanel.children
                          [ button [ "primary" ] (if adding then "Add student" else "Save changes") (fun () -> dispatch SaveEditor)
                            button [ "ghost" ] "Cancel" (fun () -> dispatch CancelEditor) ] ] ] ]

let view (model: Model) (dispatch: Msg -> unit) : IView =
    let canEdit = model.Session |> Option.exists (fun s -> Role.canEdit s.Role)

    let right: IView =
        match model.Editor, model.SelectedId |> Option.bind (fun id -> Database.tryFind id model.Students) with
        | Some ed, _ when canEdit -> editorView model.Students ed dispatch
        | _, Some s -> details model canEdit s dispatch
        | _ -> empty "Select a student to see their grades."

    Grid.create
        [ Grid.columnDefinitions "*,430"
          Grid.children
              [ ContentControl.create [ Grid.column 0; ContentControl.content (listPanel model canEdit dispatch) ]
                ContentControl.create
                    [ Grid.column 1
                      ContentControl.content (card 22.0 (ScrollViewer.create [ ScrollViewer.content right ])) ] ] ]
