# WPF .NET 10 UI Parity Research

## Scope

Research notes for converting CodeIsland's macOS notch UI into a Windows .NET 10 + WPF app while preserving visual behavior and detail.

## Official References

* Microsoft .NET Desktop SDK MSBuild properties:
  * https://learn.microsoft.com/en-us/dotnet/core/project-sdk/msbuild-props-desktop
  * Relevant point: WPF projects use the .NET SDK with `UseWPF=true`; the target framework must be Windows-specific, for example `net8.0-windows`. For this project the analogous target is `net10.0-windows`.
* Microsoft high-DPI desktop application guidance:
  * https://learn.microsoft.com/en-us/windows/win32/hidpi/high-dpi-desktop-application-development-on-windows
  * Relevant point: desktop technologies including WPF require explicit DPI work to avoid blurry or incorrectly sized UI in multi-monitor scenarios.
  * Per-Monitor V2 is the correct expectation for a high-fidelity floating overlay.
* Microsoft per-monitor DPI-aware WPF guidance:
  * https://learn.microsoft.com/en-us/windows/win32/hidpi/declaring-managed-apps-dpi-aware
  * Relevant point: WPF windows that need precise multi-monitor behavior should have a per-monitor DPI strategy, especially for top-level overlay windows.

## Local Environment Evidence

`dotnet --info` on this machine reports:

* SDK: `10.0.300`
* Host runtime: `10.0.8`
* Windows desktop runtimes installed:
  * `Microsoft.WindowsDesktop.App 8.0.25`
  * `Microsoft.WindowsDesktop.App 9.0.14`
  * `Microsoft.WindowsDesktop.App 10.0.0`
  * `Microsoft.WindowsDesktop.App 10.0.4`
  * `Microsoft.WindowsDesktop.App 10.0.8`

This is enough to scaffold and build a local WPF/.NET 10 app.

## Current UI Traits to Preserve

Source files inspected:

* `Sources/CodeIsland/NotchPanelView.swift`
* `Sources/CodeIsland/PanelWindowController.swift`
* `Sources/CodeIsland/NotchAnimation.swift`
* `docs/images/notch-panel.png`

Observed traits:

* Dominant surface is pure black.
* Cards are dark, close to black, with restrained radius.
* Text is mostly monospaced and compact.
* State colors are high contrast:
  * green for active CLI/tool text
  * orange/yellow for approval
  * cyan for question
  * muted gray for inactive/session metadata
* Pixel mascots are not decorative; they are status-bearing primary UI.
* The compact top strip is part of the product identity.
* Expanded content drops from the notch surface, separated by a faint dashed divider.
* Session rows are dense but readable.
* Hover and text changes rely on subtle animation, not large movement.

## WPF Mapping

Recommended WPF primitives:

* Borderless transparent top-level `Window` for the island host.
* `AllowsTransparency=true`, `WindowStyle=None`, `Topmost=true`, `ShowInTaskbar=false`.
* Explicit placement on selected monitor using Win32 monitor APIs, not only WPF `SystemParameters`.
* Per-monitor DPI aware manifest or startup DPI call.
* Reusable custom control for the island shape.
* `Path`/`StreamGeometry` for the `NotchPanelShape` equivalent.
* `Storyboard`/custom easing functions for open/close/pop/micro animations.
* `DrawingImage`, sprite sheets, or pixel-perfect image assets for mascots.
* Resource dictionaries for color, typography, spacing, radii, and timing tokens.
* ViewModels for session/approval/question state, with mock data first.

## Recommended Development Order

The product goal is full functional parity, not a UI-only MVP. Still, the first executable milestone should prove the WPF shell and visual system because every real hook/session feature will use that surface.

1. Create the .NET 10 solution and WPF visual parity harness with deterministic fixtures.
2. Recreate the island shell shape, collapsed/idle/expanded layout, and per-monitor DPI placement.
3. Recreate session list, approval, question, completion, and settings visuals.
4. Port core state models, reducer, event normalization, and fixture payloads.
5. Add animation tokens, blur/fade transitions, morph text, and screenshot verification.
6. Connect the WPF UI to real core state.
7. Add hook server, bridge, provider installers, session discovery, terminal integration, remote, Buddy, diagnostics, updates, and packaging in staged parity milestones.

## Main Risks

* WPF text rendering may not exactly match SwiftUI/macOS text metrics; define Windows-specific pixel tolerances.
* Windows per-monitor DPI can blur or mis-size always-on-top overlays if handled late.
* `AllowsTransparency=true` can affect performance; test animations early.
* Windows has no notch. The product needs a virtual top-center island placement model.
* Exact terminal tab activation parity is a separate integration project and should not block UI parity.

## Recommendation

Use WPF as the chosen UI technology and treat visual parity as a hard acceptance gate, not a cosmetic pass. The first milestone should include fixture-backed UI parity because that is the fastest way to expose DPI, geometry, text rendering, and animation issues. That is a milestone sequencing choice, not a reduction of scope: hook/server/terminal/remote/Buddy parity remains in the full migration plan.
