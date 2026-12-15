/// Audit Log page (Admin only): who did what, and when.
module StudentGrades.AuditView

open System
open Avalonia.Controls
open Avalonia.Controls.Primitives
open Avalonia.FuncUI
open Avalonia.FuncUI.DSL
open Avalonia.FuncUI.Types
open Avalonia.Layout
open Avalonia.Media
open StudentGrades.Domain
open StudentGrades.Audit
open StudentGrades.State
open StudentGrades.UI

/// Colours of the action labels.
let private actionColors =
    function
    | UserLogin
    | UserLogout -> Palette.info, Palette.infoSoft
    | LoginFailed -> Palette.warning, Palette.warningSoft
    | StudentAdded -> Palette.success, Palette.successSoft
    | StudentEdited
    | GradesEdited -> Palette.primary, Palette.primarySoft
    | StudentRemoved -> Palette.danger, Palette.dangerSoft
    | ReportExported -> "#7C3AED", "#EDE9FE"

let private actionPill (a: AuditAction) =
    let fg, bg = actionColors a
    pill (actionName a) fg bg

let private countCard (caption: string) (value: int) (color: string) : IView =
    card 16.0
    <| StackPanel.create
        [ StackPanel.spacing 2.0
          StackPanel.children [ label caption; text 26.0 FontWeight.Bold color (string value) ] ]

let private cols = "150,110,140,*"

let private row (e: AuditEntry) : IView =
    Border.create
        [ Border.padding (12.0, 9.0)
          Border.borderBrush Palette.border
          Border.borderThickness (0.0, 0.0, 0.0, 1.0)
          Border.child (
              Grid.create
                  [ Grid.columnDefinitions cols
                    Grid.children
                        [ StackPanel.create
                              [ Grid.column 0
                                StackPanel.verticalAlignment VerticalAlignment.Center
                                StackPanel.children
                                    [ text 13.0 FontWeight.SemiBold Palette.text (e.Time.ToString "dd MMM yyyy")
                                      small (e.Time.ToString "HH:mm:ss") ] ]
                          StackPanel.create
                              [ Grid.column 1
                                StackPanel.verticalAlignment VerticalAlignment.Center
                                StackPanel.children [ text 13.0 FontWeight.SemiBold Palette.text e.User; small e.Role ] ]
                          ContentControl.create [ Grid.column 2; ContentControl.content (actionPill e.Action) ]
                          TextBlock.create
                              [ Grid.column 3
                                TextBlock.text e.Details
                                TextBlock.fontSize 13.0
                                TextBlock.foreground Palette.text
                                TextBlock.textWrapping TextWrapping.Wrap
                                TextBlock.verticalAlignment VerticalAlignment.Center ] ] ]
          ) ]

let view (model: Model) (dispatch: Msg -> unit) : IView =
    let log = model.AuditLog
    let shown = Audit.filter model.AuditCategory model.AuditSearch log
    let count f = log |> List.filter f |> List.length
    let today = DateTime.Today

    let chip cat caption =
        button
            (if model.AuditCategory = cat then [ "chip"; "active" ] else [ "chip" ])
            caption
            (fun () -> dispatch (SetAuditCategory cat))

    StackPanel.create
        [ StackPanel.children
              [ UniformGrid.create
                    [ UniformGrid.columns 4
                      UniformGrid.children
                          [ countCard "Total entries" log.Length Palette.text
                            countCard "Today" (count (fun e -> e.Time.Date = today)) Palette.primary
                            countCard "Data changes" (count (fun e -> category e.Action = DataChanges)) Palette.success
                            countCard "Failed logins" (count (fun e -> e.Action = LoginFailed)) Palette.warning ] ]
                section "Activity" [ small (sprintf "%d of %d entries · newest first" shown.Length log.Length) ]
                <| StackPanel.create
                    [ StackPanel.spacing 2.0
                      StackPanel.children
                          [ TextBox.create
                                [ TextBox.text model.AuditSearch
                                  TextBox.watermark "Search by user, student, subject…"
                                  TextBox.margin (0.0, 0.0, 0.0, 10.0)
                                  TextBox.onTextChanged ((fun t -> dispatch (SetAuditSearch t)), SubPatchOptions.Always) ]
                            WrapPanel.create
                                [ WrapPanel.margin (0.0, 0.0, 0.0, 10.0)
                                  WrapPanel.children
                                      [ small "SHOW"
                                        chip AnyAction "All"
                                        chip Sessions "Logins & logouts"
                                        chip DataChanges "Data changes"
                                        chip Exports "Exports" ] ]
                            tableHeader cols [ "Time"; "User"; "Action"; "Details" ]
                            match shown with
                            | [] -> empty "No log entries match."
                            | _ -> ()
                            // show the newest 300 entries to keep the page fast
                            for e in List.truncate 300 shown do
                                row e ] ] ] ]
