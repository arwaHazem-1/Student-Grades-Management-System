/// Main window layout: sidebar navigation, page header, notifications and the current page.
module StudentGrades.Shell

open Avalonia.Controls
open Avalonia.FuncUI
open Avalonia.FuncUI.DSL
open Avalonia.FuncUI.Types
open Avalonia.Layout
open Avalonia.Media
open StudentGrades.Domain
open StudentGrades.State
open StudentGrades.UI

let private navButton (current: Page) (page: Page) (icon: string) (caption: string) dispatch : IView =
    Button.create
        [ Button.classes (if current = page then [ "nav"; "active" ] else [ "nav" ])
          Button.onClick ((fun _ -> dispatch (GoTo page)), SubPatchOptions.Always)
          Button.content (
              StackPanel.create
                  [ StackPanel.orientation Orientation.Horizontal
                    StackPanel.spacing 12.0
                    StackPanel.children
                        [ TextBlock.create [ TextBlock.text icon; TextBlock.width 18.0; TextBlock.fontSize 15.0 ]
                          TextBlock.create [ TextBlock.text caption; TextBlock.fontSize 14.0 ] ] ]
          ) ]

let private sidebar (model: Model) (session: Session) dispatch : IView =
    Border.create
        [ DockPanel.dock Dock.Left
          Border.width 240.0
          Border.background Palette.sidebar
          Border.padding (16.0, 22.0)
          Border.child (
              DockPanel.create
                  [ DockPanel.children
                        [ // logo
                          StackPanel.create
                              [ DockPanel.dock Dock.Top
                                StackPanel.orientation Orientation.Horizontal
                                StackPanel.spacing 10.0
                                StackPanel.margin (6.0, 0.0, 0.0, 30.0)
                                StackPanel.children
                                    [ Border.create
                                          [ Border.width 38.0
                                            Border.height 38.0
                                            Border.cornerRadius 10.0
                                            Border.background Palette.primary
                                            Border.child (
                                                TextBlock.create
                                                    [ TextBlock.text "SG"
                                                      TextBlock.fontWeight FontWeight.Bold
                                                      TextBlock.foreground "#FFFFFF"
                                                      TextBlock.horizontalAlignment HorizontalAlignment.Center
                                                      TextBlock.verticalAlignment VerticalAlignment.Center ]
                                            ) ]
                                      StackPanel.create
                                          [ StackPanel.verticalAlignment VerticalAlignment.Center
                                            StackPanel.children
                                                [ text 15.0 FontWeight.Bold "#FFFFFF" "Grades"
                                                  text 11.0 FontWeight.Normal "#A5B4FC" "Management System" ] ] ] ]
                          // user + logout at the bottom
                          Border.create
                              [ DockPanel.dock Dock.Bottom
                                Border.background "#2A2668"
                                Border.cornerRadius 12.0
                                Border.padding 12.0
                                Border.child (
                                    StackPanel.create
                                        [ StackPanel.spacing 10.0
                                          StackPanel.children
                                              [ DockPanel.create
                                                    [ DockPanel.children
                                                          [ Border.create
                                                                [ DockPanel.dock Dock.Left
                                                                  Border.width 34.0
                                                                  Border.height 34.0
                                                                  Border.cornerRadius 17.0
                                                                  Border.margin (0.0, 0.0, 10.0, 0.0)
                                                                  Border.background (if session.Role = Admin then Palette.warning else Palette.info)
                                                                  Border.child (
                                                                      TextBlock.create
                                                                          [ TextBlock.text (session.Username.Substring(0, 1).ToUpperInvariant())
                                                                            TextBlock.fontWeight FontWeight.Bold
                                                                            TextBlock.foreground "#FFFFFF"
                                                                            TextBlock.horizontalAlignment HorizontalAlignment.Center
                                                                            TextBlock.verticalAlignment VerticalAlignment.Center ]
                                                                  ) ]
                                                            StackPanel.create
                                                                [ StackPanel.children
                                                                      [ text 14.0 FontWeight.SemiBold "#FFFFFF" session.Username
                                                                        text
                                                                            11.0
                                                                            FontWeight.Normal
                                                                            "#A5B4FC"
                                                                            (if session.Role = Admin then "Admin · full control" else "Viewer · read-only") ] ] ] ]
                                                Button.create
                                                    [ Button.classes [ "nav"; "logout" ]
                                                      Button.content "⎋  Sign out"
                                                      Button.onClick ((fun _ -> dispatch Logout), SubPatchOptions.Always) ] ] ]
                                ) ]
                          StackPanel.create
                              [ StackPanel.spacing 4.0
                                StackPanel.children
                                    [ TextBlock.create
                                          [ TextBlock.text "MENU"
                                            TextBlock.fontSize 11.0
                                            TextBlock.foreground "#818CF8"
                                            TextBlock.margin (10.0, 0.0, 0.0, 8.0) ]
                                      navButton model.Page Dashboard "▦" "Dashboard" dispatch
                                      navButton model.Page Students "☰" "Students" dispatch
                                      navButton model.Page Reports "▤" "Reports" dispatch ] ] ] ]
          ) ]

let private header (model: Model) (session: Session) dispatch : IView =
    let title, subtitle =
        match model.Page with
        | Dashboard -> "Dashboard", "Overview of class performance"
        | Students ->
            "Students",
            (if Role.canEdit session.Role then
                 "Add, edit and remove student records and grades"
             else
                 "Browse student records and grades")
        | Reports -> "Reports", "Detailed class statistics and student ranking"

    DockPanel.create
        [ DockPanel.dock Dock.Top
          DockPanel.margin (8.0, 0.0, 8.0, 8.0)
          DockPanel.children
              [ StackPanel.create
                    [ DockPanel.dock Dock.Right
                      StackPanel.orientation Orientation.Horizontal
                      StackPanel.spacing 10.0
                      StackPanel.verticalAlignment VerticalAlignment.Center
                      StackPanel.children
                          [ if Role.canEdit session.Role then
                                pill "ADMIN · FULL ACCESS" Palette.warning Palette.warningSoft
                            else
                                pill "VIEWER · READ-ONLY" Palette.info Palette.infoSoft
                            if model.Page = Reports then
                                button [ "ghost" ] "⇩  Export CSV" (fun () -> dispatch ExportReport)
                            if Role.canEdit session.Role && model.Page <> Students then
                                button [ "primary" ] "+  Add student" (fun () -> dispatch StartAdd) ] ]
                StackPanel.create
                    [ StackPanel.spacing 2.0
                      StackPanel.children
                          [ text 26.0 FontWeight.Bold Palette.text title
                            label subtitle ] ] ] ]

let private noticeBar (notice: Notice) dispatch : IView =
    Border.create
        [ DockPanel.dock Dock.Top
          Border.margin (8.0, 0.0, 8.0, 8.0)
          Border.padding (14.0, 8.0)
          Border.cornerRadius 10.0
          Border.background (if notice.IsError then Palette.dangerSoft else Palette.successSoft)
          Border.child (
              DockPanel.create
                  [ DockPanel.children
                        [ Button.create
                              [ DockPanel.dock Dock.Right
                                Button.classes [ "icon" ]
                                Button.content "✕"
                                Button.onClick ((fun _ -> dispatch DismissNotice), SubPatchOptions.Always) ]
                          TextBlock.create
                              [ TextBlock.text ((if notice.IsError then "⚠  " else "✓  ") + notice.Text)
                                TextBlock.foreground (if notice.IsError then "#991B1B" else "#065F46")
                                TextBlock.verticalAlignment VerticalAlignment.Center
                                TextBlock.textWrapping TextWrapping.Wrap ] ] ]
          ) ]

let view (model: Model) (dispatch: Msg -> unit) : IView =
    match model.Session with
    | None -> LoginView.view model dispatch
    | Some session ->
        let page: IView =
            match model.Page with
            | Dashboard -> ScrollViewer.create [ ScrollViewer.content (DashboardView.view model dispatch) ]
            | Students -> StudentsView.view model dispatch
            | Reports -> ScrollViewer.create [ ScrollViewer.content (ReportsView.view model dispatch) ]

        DockPanel.create
            [ DockPanel.background Palette.background
              DockPanel.children
                  [ sidebar model session dispatch
                    DockPanel.create
                        [ DockPanel.margin (20.0, 22.0, 20.0, 14.0)
                          DockPanel.children
                              [ header model session dispatch
                                match model.Notice with
                                | Some n -> noticeBar n dispatch
                                | None -> ()
                                page ] ] ] ]
