/// Application entry point: window, theme / button styles and the MVU loop.
module StudentGrades.Program

open Avalonia
open Avalonia.Controls
open Avalonia.Controls.ApplicationLifetimes
open Avalonia.Controls.Presenters
open Avalonia.FuncUI
open Avalonia.FuncUI.Hosts
open Avalonia.Input
open Avalonia.Layout
open Avalonia.Media
open Avalonia.Media.Fonts
open Avalonia.Styling
open Avalonia.Themes.Fluent

// ---------------------------------------------------------------------------
// Button styles (selected in views via Button.classes [ "primary" ] etc.)
// ---------------------------------------------------------------------------

let private brush (c: string) = SolidColorBrush(Color.Parse c) :> IBrush

let private style (selector: Selector -> Selector) (setters: (AvaloniaProperty * obj) list) =
    let s = Style(fun x -> selector x)

    // later setters override earlier ones for the same property
    let unique = setters |> List.rev |> List.distinctBy (fun (p: AvaloniaProperty, _) -> p.Name) |> List.rev

    for (p, v) in unique do
        s.Setters.Add(Setter(p, v))

    s :> IStyle

/// Base look of a button class.
let private buttonClass (cls: string) (setters: (AvaloniaProperty * obj) list) =
    style (fun x -> x.OfType<Button>().Class(cls)) setters

/// Hover / pressed look (Fluent styles the inner ContentPresenter).
let private buttonHover (classes: string list) (bg: string) (fg: string) =
    [ for state in [ ":pointerover"; ":pressed" ] ->
          style
              (fun x ->
                  let sel = classes |> List.fold (fun (s: Selector) c -> s.Class c) (x.OfType<Button>())
                  sel.Class(state).Template().OfType<ContentPresenter>())
              [ ContentPresenter.BackgroundProperty, box (brush bg)
                ContentPresenter.ForegroundProperty, box (brush fg) ] ]

let private appStyles () : IStyle list =
    let hand = box (new Cursor(StandardCursorType.Hand))

    let common bg fg (padding: Thickness) (radius: float) =
        [ Button.BackgroundProperty :> AvaloniaProperty, box (brush bg)
          Button.ForegroundProperty, box (brush fg)
          Button.PaddingProperty, box padding
          Button.CornerRadiusProperty, box (CornerRadius radius)
          Button.CursorProperty, hand
          Button.BorderThicknessProperty, box (Thickness 0.0) ]

    [ buttonClass "primary" (common "#4F46E5" "#FFFFFF" (Thickness(18.0, 9.0)) 10.0 @ [ Button.FontWeightProperty, box FontWeight.SemiBold ])
      yield! buttonHover [ "primary" ] "#4338CA" "#FFFFFF"

      buttonClass "danger" (common "#DC2626" "#FFFFFF" (Thickness(18.0, 9.0)) 10.0 @ [ Button.FontWeightProperty, box FontWeight.SemiBold ])
      yield! buttonHover [ "danger" ] "#B91C1C" "#FFFFFF"

      buttonClass
          "danger-outline"
          (common "#FFFFFF" "#DC2626" (Thickness(18.0, 9.0)) 10.0
           @ [ Button.BorderThicknessProperty, box (Thickness 1.0)
               Button.BorderBrushProperty, box (brush "#FCA5A5")
               Button.FontWeightProperty, box FontWeight.SemiBold ])
      yield! buttonHover [ "danger-outline" ] "#FEF2F2" "#B91C1C"

      buttonClass
          "ghost"
          (common "#FFFFFF" "#1F2937" (Thickness(18.0, 9.0)) 10.0
           @ [ Button.BorderThicknessProperty, box (Thickness 1.0)
               Button.BorderBrushProperty, box (brush "#D1D5DB")
               Button.FontWeightProperty, box FontWeight.SemiBold ])
      yield! buttonHover [ "ghost" ] "#F3F4F6" "#111827"

      buttonClass
          "wide"
          [ Button.HorizontalAlignmentProperty, box HorizontalAlignment.Stretch
            Button.HorizontalContentAlignmentProperty, box HorizontalAlignment.Center
            Button.PaddingProperty, box (Thickness(0.0, 11.0)) ]

      buttonClass "chip" (common "#F3F4F6" "#374151" (Thickness(14.0, 5.0)) 16.0 @ [ Button.FontSizeProperty, box 12.0; Button.MarginProperty, box (Thickness(6.0, 2.0, 0.0, 2.0)) ])
      yield! buttonHover [ "chip" ] "#E5E7EB" "#111827"
      style (fun x -> x.OfType<Button>().Class("chip").Class("active")) [ Button.BackgroundProperty, box (brush "#4F46E5"); Button.ForegroundProperty, box (brush "#FFFFFF") ]
      yield! buttonHover [ "chip"; "active" ] "#4338CA" "#FFFFFF"

      buttonClass
          "nav"
          (common "Transparent" "#C7D2FE" (Thickness(12.0, 10.0)) 10.0
           @ [ Button.HorizontalAlignmentProperty, box HorizontalAlignment.Stretch
               Button.HorizontalContentAlignmentProperty, box HorizontalAlignment.Left ])
      yield! buttonHover [ "nav" ] "#312E81" "#FFFFFF"
      style (fun x -> x.OfType<Button>().Class("nav").Class("active")) [ Button.BackgroundProperty, box (brush "#4F46E5"); Button.ForegroundProperty, box (brush "#FFFFFF") ]
      yield! buttonHover [ "nav"; "active" ] "#4F46E5" "#FFFFFF"
      style (fun x -> x.OfType<Button>().Class("logout")) [ Button.BackgroundProperty, box (brush "#3B3784"); Button.HorizontalContentAlignmentProperty, box HorizontalAlignment.Center ]
      yield! buttonHover [ "logout" ] "#DC2626" "#FFFFFF"

      buttonClass
          "row"
          (common "Transparent" "#111827" (Thickness(12.0, 8.0)) 10.0
           @ [ Button.HorizontalAlignmentProperty, box HorizontalAlignment.Stretch
               Button.HorizontalContentAlignmentProperty, box HorizontalAlignment.Stretch
               Button.BorderThicknessProperty, box (Thickness 1.0)
               Button.BorderBrushProperty, box (brush "Transparent") ])
      yield! buttonHover [ "row" ] "#F5F7FF" "#111827"
      style (fun x -> x.OfType<Button>().Class("row").Class("selected")) [ Button.BackgroundProperty, box (brush "#EEF2FF"); Button.BorderBrushProperty, box (brush "#C7D2FE") ]
      yield! buttonHover [ "row"; "selected" ] "#EEF2FF" "#111827"

      buttonClass
          "tile"
          (common "Transparent" "#111827" (Thickness 0.0) 14.0
           @ [ Button.HorizontalAlignmentProperty, box HorizontalAlignment.Stretch
               Button.HorizontalContentAlignmentProperty, box HorizontalAlignment.Stretch
               Button.VerticalAlignmentProperty, box VerticalAlignment.Stretch
               Button.VerticalContentAlignmentProperty, box VerticalAlignment.Stretch ])
      yield! buttonHover [ "tile" ] "Transparent" "#111827"

      buttonClass "link" (common "Transparent" "#4F46E5" (Thickness(6.0, 3.0)) 6.0 @ [ Button.FontWeightProperty, box FontWeight.SemiBold ])
      yield! buttonHover [ "link" ] "#EEF2FF" "#3730A3"

      buttonClass "icon" (common "Transparent" "#6B7280" (Thickness(9.0, 5.0)) 8.0 @ [ Button.VerticalAlignmentProperty, box VerticalAlignment.Center ])
      yield! buttonHover [ "icon" ] "#1A000000" "#111827"

      style
          (fun x -> x.OfType<TextBox>())
          [ TextBox.CornerRadiusProperty, box (CornerRadius 8.0)
            TextBox.MinHeightProperty, box 38.0
            TextBox.VerticalContentAlignmentProperty, box VerticalAlignment.Center ] ]

// ---------------------------------------------------------------------------
// Window and application
// ---------------------------------------------------------------------------

type MainWindow() as this =
    inherit HostWindow()

    do
        base.Title <- "Student Grades Management System"
        base.Width <- 1380.0
        base.Height <- 880.0
        base.MinWidth <- 1180.0
        base.MinHeight <- 720.0
        base.WindowStartupLocation <- WindowStartupLocation.CenterScreen

        let initial = State.init ()

        this.Content <-
            Component(fun ctx ->
                let model = ctx.useState initial
                // MVU loop: every event goes through the pure State.update function.
                let dispatch msg = model.Set(State.update msg model.Current)
                Shell.view model.Current dispatch)

type App() =
    inherit Application()

    override this.Initialize() =
        this.Styles.Add(FluentTheme())

        for s in appStyles () do
            this.Styles.Add s

        this.RequestedThemeVariant <- ThemeVariant.Light

    override this.OnFrameworkInitializationCompleted() =
        match this.ApplicationLifetime with
        | :? IClassicDesktopStyleApplicationLifetime as desktop -> desktop.MainWindow <- MainWindow()
        | _ -> ()

[<EntryPoint>]
let main (args: string[]) =
    AppBuilder
        .Configure<App>()
        .UsePlatformDetect()
        .WithInterFont()
        .With(FontManagerOptions(DefaultFamilyName = "fonts:Inter#Inter"))
        .StartWithClassicDesktopLifetime(args)
