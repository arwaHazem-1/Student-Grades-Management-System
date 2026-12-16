/// Sign-in screen: Admin (full control) or Viewer (read-only).
module StudentGrades.LoginView

open Avalonia
open Avalonia.Controls
open Avalonia.FuncUI
open Avalonia.FuncUI.DSL
open Avalonia.FuncUI.Types
open Avalonia.Input
open Avalonia.Layout
open Avalonia.Media
open StudentGrades.State
open StudentGrades.UI

let private gradient =
    let b =
        LinearGradientBrush(
            StartPoint = RelativePoint(0.0, 0.0, RelativeUnit.Relative),
            EndPoint = RelativePoint(1.0, 1.0, RelativeUnit.Relative)
        )

    b.GradientStops.Add(GradientStop(Color.Parse "#312E81", 0.0))
    b.GradientStops.Add(GradientStop(Color.Parse "#4F46E5", 0.6))
    b.GradientStops.Add(GradientStop(Color.Parse "#7C3AED", 1.0))
    b :> IBrush

let private feature (mark: string) (value: string) : IView =
    StackPanel.create
        [ StackPanel.orientation Orientation.Horizontal
          StackPanel.spacing 10.0
          StackPanel.children
              [ Border.create
                    [ Border.width 24.0
                      Border.height 24.0
                      Border.cornerRadius 12.0
                      Border.background "#33FFFFFF"
                      Border.child (
                          TextBlock.create
                              [ TextBlock.text mark
                                TextBlock.foreground "#FFFFFF"
                                TextBlock.fontSize 12.0
                                TextBlock.fontWeight FontWeight.Bold
                                TextBlock.horizontalAlignment HorizontalAlignment.Center
                                TextBlock.verticalAlignment VerticalAlignment.Center ]
                      ) ]
                TextBlock.create
                    [ TextBlock.text value
                      TextBlock.foreground "#E0E7FF"
                      TextBlock.fontSize 14.0
                      TextBlock.verticalAlignment VerticalAlignment.Center ] ] ]

let private brandPanel: IView =
    Border.create
        [ Grid.column 0
          Border.background gradient
          Border.cornerRadius (CornerRadius(20.0, 0.0, 0.0, 20.0))
          Border.padding 40.0
          Border.child (
              DockPanel.create
                  [ DockPanel.children
                        [ TextBlock.create
                              [ DockPanel.dock Dock.Bottom
                                TextBlock.text "Functional Programming · F# + Avalonia"
                                TextBlock.foreground "#A5B4FC"
                                TextBlock.fontSize 12.0 ]
                          StackPanel.create
                              [ StackPanel.spacing 14.0
                                StackPanel.verticalAlignment VerticalAlignment.Center
                                StackPanel.children
                                    [ Border.create
                                          [ Border.width 56.0
                                            Border.height 56.0
                                            Border.cornerRadius 16.0
                                            Border.background "#33FFFFFF"
                                            Border.horizontalAlignment HorizontalAlignment.Left
                                            Border.child (
                                                TextBlock.create
                                                    [ TextBlock.text "SG"
                                                      TextBlock.fontSize 22.0
                                                      TextBlock.fontWeight FontWeight.Bold
                                                      TextBlock.foreground "#FFFFFF"
                                                      TextBlock.horizontalAlignment HorizontalAlignment.Center
                                                      TextBlock.verticalAlignment VerticalAlignment.Center ]
                                            ) ]
                                      TextBlock.create
                                          [ TextBlock.text "Student Grades\nManagement System"
                                            TextBlock.fontSize 30.0
                                            TextBlock.fontWeight FontWeight.Bold
                                            TextBlock.foreground "#FFFFFF"
                                            TextBlock.margin (0.0, 8.0, 0.0, 6.0) ]
                                      TextBlock.create
                                          [ TextBlock.text "Manage student records, track grades and analyse class performance."
                                            TextBlock.foreground "#C7D2FE"
                                            TextBlock.fontSize 14.0
                                            TextBlock.textWrapping TextWrapping.Wrap
                                            TextBlock.margin (0.0, 0.0, 0.0, 14.0) ]
                                      feature "✓" "Add, edit and remove students"
                                      feature "✓" "Automatic averages and letter grades"
                                      feature "✓" "Class statistics, pass / fail rates"
                                      feature "✓" "Highest & lowest grades at a glance" ] ] ] ]
          ) ]

let private field (caption: string) (input: IView) : IView =
    StackPanel.create
        [ StackPanel.spacing 6.0
          StackPanel.children [ text 13.0 FontWeight.SemiBold Palette.text caption; input ] ]

let view (model: Model) (dispatch: Msg -> unit) : IView =
    let onEnter =
        TextBox.onKeyDown (
            (fun (e: KeyEventArgs) ->
                if e.Key = Key.Enter then
                    e.Handled <- true // stop the key from being processed twice
                    dispatch Login),
            SubPatchOptions.Always
        )

    let form: IView =
        Border.create
            [ Grid.column 1
              Border.padding 44.0
              Border.child (
                  StackPanel.create
                      [ StackPanel.spacing 18.0
                        StackPanel.verticalAlignment VerticalAlignment.Center
                        StackPanel.children
                            [ StackPanel.create
                                  [ StackPanel.spacing 4.0
                                    StackPanel.children
                                        [ text 26.0 FontWeight.Bold Palette.text "Welcome back"
                                          label "Sign in to continue" ] ]
                              field
                                  "Username"
                                  (TextBox.create
                                      [ TextBox.text model.LoginUser
                                        TextBox.watermark "admin or viewer"
                                        TextBox.onTextChanged ((fun t -> dispatch (SetLoginUser t)), SubPatchOptions.Always)
                                        onEnter ])
                              field
                                  "Password"
                                  (TextBox.create
                                      [ TextBox.text model.LoginPass
                                        TextBox.passwordChar '•'
                                        TextBox.watermark "Password"
                                        TextBox.onTextChanged ((fun t -> dispatch (SetLoginPass t)), SubPatchOptions.Always)
                                        onEnter ])
                              match model.LoginError with
                              | Some e ->
                                  Border.create
                                      [ Border.background Palette.dangerSoft
                                        Border.cornerRadius 8.0
                                        Border.padding (12.0, 8.0)
                                        Border.child (text 13.0 FontWeight.Normal Palette.danger e) ]
                              | None -> ()
                              Button.create
                                  [ Button.classes [ "primary"; "wide" ]
                                    Button.content "Sign in"
                                    Button.onClick ((fun _ -> dispatch Login), SubPatchOptions.Always) ]
                              Grid.create
                                  [ Grid.columnDefinitions "*,Auto,*"
                                    Grid.children
                                        [ Border.create [ Grid.column 0; Border.height 1.0; Border.background Palette.border ]
                                          TextBlock.create
                                              [ Grid.column 1
                                                TextBlock.text "or"
                                                TextBlock.margin (12.0, 0.0)
                                                TextBlock.foreground Palette.faint ]
                                          Border.create [ Grid.column 2; Border.height 1.0; Border.background Palette.border ] ] ]
                              Button.create
                                  [ Button.classes [ "ghost"; "wide" ]
                                    Button.content "Continue as Viewer (read-only)"
                                    Button.onClick ((fun _ -> dispatch LoginAsGuest), SubPatchOptions.Always) ]
                              Border.create
                                  [ Border.background Palette.primarySoft
                                    Border.cornerRadius 10.0
                                    Border.padding 12.0
                                    Border.child (
                                        StackPanel.create
                                            [ StackPanel.spacing 4.0
                                              StackPanel.children
                                                  [ text 12.0 FontWeight.SemiBold Palette.primary "Demo accounts"
                                                    text 12.0 FontWeight.Normal Palette.text "Admin  →  admin / admin123   (full control)"
                                                    text 12.0 FontWeight.Normal Palette.text "Viewer →  viewer / viewer123 (read-only)" ] ]
                                    ) ] ] ]
              ) ]

    Grid.create
        [ Grid.background "#EEF0F8"
          Grid.children
              [ Border.create
                    [ Border.width 880.0
                      Border.height 560.0
                      Border.horizontalAlignment HorizontalAlignment.Center
                      Border.verticalAlignment VerticalAlignment.Center
                      Border.background Palette.card
                      Border.cornerRadius 20.0
                      Border.boxShadow (BoxShadow.Parse "0 20 50 0 #26312E81")
                      Border.child (
                          Grid.create [ Grid.columnDefinitions "*,*"; Grid.children [ brandPanel; form ] ]
                      ) ] ] ]
