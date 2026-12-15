/// Shared look & feel: colours, formatting and small reusable view helpers.
module StudentGrades.UI

open System.Globalization
open Avalonia
open Avalonia.Controls
open Avalonia.FuncUI
open Avalonia.FuncUI.DSL
open Avalonia.FuncUI.Types
open Avalonia.Layout
open Avalonia.Media

module Palette =
    let background = "#F4F6FB"
    let card = "#FFFFFF"
    let border = "#E6E8F0"
    let text = "#111827"
    let muted = "#6B7280"
    let faint = "#9CA3AF"
    let primary = "#4F46E5"
    let primarySoft = "#EEF2FF"
    let success = "#059669"
    let successSoft = "#D1FAE5"
    let danger = "#DC2626"
    let dangerSoft = "#FEE2E2"
    let warning = "#D97706"
    let warningSoft = "#FEF3C7"
    let info = "#2563EB"
    let infoSoft = "#DBEAFE"
    let sidebar = "#1E1B4B"

let letterColor =
    function
    | "A" -> Palette.success
    | "B" -> Palette.info
    | "C" -> "#7C3AED"
    | "D" -> Palette.warning
    | _ -> Palette.danger

let letterSoft =
    function
    | "A" -> Palette.successSoft
    | "B" -> Palette.infoSoft
    | "C" -> "#EDE9FE"
    | "D" -> Palette.warningSoft
    | _ -> Palette.dangerSoft

/// Colour for a score: green when passing, amber when close, red when failing.
let scoreColor (score: float) =
    if score >= 80.0 then Palette.success
    elif score >= Domain.Rules.PassMark then Palette.warning
    else Palette.danger

let f1 (x: float) = x.ToString("0.0", CultureInfo.InvariantCulture)
let fOpt = Option.map f1 >> Option.defaultValue "—"
let pct (x: float) = x.ToString("0.#", CultureInfo.InvariantCulture) + "%"

let initials (name: string) =
    name.Split(' ', System.StringSplitOptions.RemoveEmptyEntries)
    |> Array.truncate 2
    |> Array.map (fun w -> string (System.Char.ToUpperInvariant w.[0]))
    |> String.concat ""
    |> fun s -> if s = "" then "?" else s

let shadow = BoxShadow.Parse "0 1 3 0 #14000000"

// ---------------------------------------------------------------------------
// Small building blocks
// ---------------------------------------------------------------------------

let text (size: float) (weight: FontWeight) (color: string) (value: string) : IView =
    TextBlock.create
        [ TextBlock.text value
          TextBlock.fontSize size
          TextBlock.fontWeight weight
          TextBlock.foreground color
          TextBlock.verticalAlignment VerticalAlignment.Center
          TextBlock.textTrimming TextTrimming.CharacterEllipsis ]

let title value = text 18.0 FontWeight.SemiBold Palette.text value
let label value = text 13.0 FontWeight.Normal Palette.muted value
let small value = text 12.0 FontWeight.Normal Palette.faint value

/// A white rounded card.
let card (padding: float) (child: IView) : IView =
    Border.create
        [ Border.background Palette.card
          Border.cornerRadius 14.0
          Border.borderBrush Palette.border
          Border.borderThickness 1.0
          Border.boxShadow shadow
          Border.padding padding
          Border.margin 8.0
          Border.child child ]

/// Card with a header line (title + optional right-hand content).
let section (heading: string) (right: IView list) (body: IView) : IView =
    card 20.0
    <| DockPanel.create
        [ DockPanel.children
              [ DockPanel.create
                    [ DockPanel.dock Dock.Top
                      DockPanel.margin (0.0, 0.0, 0.0, 14.0)
                      DockPanel.children
                          [ StackPanel.create
                                [ DockPanel.dock Dock.Right
                                  StackPanel.orientation Orientation.Horizontal
                                  StackPanel.spacing 8.0
                                  StackPanel.children right ]
                            text 16.0 FontWeight.SemiBold Palette.text heading ] ]
                body ] ]

/// Small coloured label (e.g. PASS, A, Admin).
let pill (value: string) (fg: string) (bg: string) : IView =
    Border.create
        [ Border.background bg
          Border.cornerRadius 20.0
          Border.padding (10.0, 3.0)
          Border.horizontalAlignment HorizontalAlignment.Left
          Border.verticalAlignment VerticalAlignment.Center
          Border.child (
              TextBlock.create
                  [ TextBlock.text value
                    TextBlock.fontSize 12.0
                    TextBlock.fontWeight FontWeight.SemiBold
                    TextBlock.foreground fg ]
          ) ]

let statusPill (passed: bool) =
    if passed then
        pill "PASS" Palette.success Palette.successSoft
    else
        pill "FAIL" Palette.danger Palette.dangerSoft

let letterPill (letter: string) = pill letter (letterColor letter) (letterSoft letter)

/// Round avatar with the student's initials.
let avatar (size: float) (name: string) : IView =
    Border.create
        [ Border.width size
          Border.height size
          Border.cornerRadius (size / 2.0)
          Border.background Palette.primarySoft
          Border.child (
              TextBlock.create
                  [ TextBlock.text (initials name)
                    TextBlock.fontSize (size * 0.38)
                    TextBlock.fontWeight FontWeight.Bold
                    TextBlock.foreground Palette.primary
                    TextBlock.horizontalAlignment HorizontalAlignment.Center
                    TextBlock.verticalAlignment VerticalAlignment.Center ]
          ) ]

/// A horizontal bar showing value / maximum.
let bar (value: float) (maximum: float) (color: string) (height: float) : IView =
    ProgressBar.create
        [ ProgressBar.minimum 0.0
          ProgressBar.maximum maximum
          ProgressBar.value value
          ProgressBar.height height
          ProgressBar.minHeight height
          ProgressBar.minWidth 40.0
          ProgressBar.cornerRadius (height / 2.0)
          ProgressBar.foreground color
          ProgressBar.background "#EEF0F5"
          ProgressBar.verticalAlignment VerticalAlignment.Center ]

/// A styled button. `kind` is one of the classes defined in Program.fs
/// (primary, danger, ghost, chip, nav, row, link).
let button (kinds: string list) (content: string) (onClick: unit -> unit) : IView =
    Button.create
        [ Button.classes kinds
          Button.content content
          Button.onClick ((fun _ -> onClick ()), SubPatchOptions.Always) ]

/// Empty-state placeholder.
let empty (message: string) : IView =
    TextBlock.create
        [ TextBlock.text message
          TextBlock.foreground Palette.faint
          TextBlock.fontSize 13.0
          TextBlock.horizontalAlignment HorizontalAlignment.Center
          TextBlock.margin (0.0, 24.0)
          TextBlock.textWrapping TextWrapping.Wrap ]

/// Table header row, given a column definition string and labels.
let tableHeader (columns: string) (labels: string list) : IView =
    Border.create
        [ Border.background "#F9FAFB"
          Border.cornerRadius 8.0
          Border.padding (12.0, 8.0)
          Border.child (
              Grid.create
                  [ Grid.columnDefinitions columns
                    Grid.children (
                        labels
                        |> List.mapi (fun i l ->
                            TextBlock.create
                                [ Grid.column i
                                  TextBlock.text ((l: string).ToUpperInvariant())
                                  TextBlock.fontSize 11.0
                                  TextBlock.fontWeight FontWeight.SemiBold
                                  TextBlock.foreground Palette.muted ]
                            :> IView)
                    ) ]
          ) ]

/// Places views into grid columns 0..n.
let cells (views: IView list) : IView list =
    views
    |> List.mapi (fun i v ->
        ContentControl.create [ Grid.column i; ContentControl.verticalAlignment VerticalAlignment.Center; ContentControl.content v ]
        :> IView)

/// Upcasts a typed view to IView (useful in match branches).
let iv (v: IView<'a>) : IView = v :> IView
