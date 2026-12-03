# RDP Portal

A slightly smarter and simple Remote Desktop manager for Windows.

<img src="assets/screenshot.png" width="600" />

*(the screenshot is from the WinForms build; the UI is now WPF, same layout, Segoe UI font)*

## Why RDP Portal?

By default, Remote Desktop Connection (mstsc.exe) is not possible to backup the saved passwords and the connection management is not good. 

With RDP Portal, it is possible to save password and use it on any other Windows PCs.

## ⭐ Features
- Portable
- Backup-able Saved Passwords
- Fullscreen by default (per-connection screen mode and resolution)
- English and 简体中文 interface (follows Windows, switchable in the app)
- Same user experience while connected to your remote desktop.
- The workflow is similar to WinSCP or HeidiSQL

## Download

From GitHub:
https://github.com/louislam/rdp-portal/releases/latest

## FAQ

1. How to Backup?

> RDP Portal is a portable application, you just need to backup the folder.

2. How to use fullscreen, or another screen resolution?

> Tick `Fullscreen` when editing a connection: the remote desktop fills the whole screen of the PC you are sitting in (the resolution of the .rdp file is then ignored, so your list stays portable between PCs with different monitors).
> Untick it to pick a fixed resolution from the `Resolution` list.
> The `Use fullscreen for new connections` checkbox at the bottom changes the default for connections you create later.

2. How to switch the language?

> Use the `Language` combo box at the bottom right: `Auto` follows the Windows display language, `English` and `简体中文` force one. The change is applied after a restart.
> Add a language by copying `Properties/Strings.resx` to `Strings.<culture>.resx` and translating the values, no code change is needed for a language that only needs new strings.

3. How to config more settings like screen resolution (experience, local resources, ...)?

> You can click `Options` in RDP Portal, it will open the original Remote Desktop Connection application. You can set anything there, but you have to click `Save` at the end. Don't click `Connect`.
> Note that `screen mode id`, `desktopwidth`, `desktopheight` and `winposstr` are rewritten from the RDP Portal fields every time you press `Save`, so set those in RDP Portal, not in `Options`.

<img src="https://user-images.githubusercontent.com/1336778/198681115-c3ccb823-43b8-480a-b81c-ff32d5d117ae.png" width=600 />

## Credit

- <a href="https://www.flaticon.com/free-icons/computer" title="computer icons">Computer icons created by Freepik - Flaticon</a>


## Development

- IDE: Rider, or Visual Studio 2022 17.14+ (the XAML files open in the XAML designer)
- SDK: `.NET 10` (`net10.0-windows`, WPF / `UseWPF`). `global.json` pins the SDK to 10.x on purpose:
  with the .NET 11 preview SDK the `GenerateBundle` task fails (MSB4018) while putting the
  `zh-CN` satellite assembly into the single-file app, so keep that file.
- Build: `dotnet build`
- Run: `dotnet run`

### Releases

```shell
dotnet publish -c Release
```

This produces a **single** `RDP-Portal.exe` in `bin\Release\net10.0-windows\win-x64\publish\`.
It does not bundle .NET, so the target PC needs the **Microsoft .NET Desktop Runtime 10 (x64)**
— the same kind of requirement the 1.0.x build had with the .NET Framework.

Portable release, nothing to install on the target PC (one ~100 MB executable):

```shell
dotnet publish -c Release -p:SelfContained=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true
```

## Migration notes (1.0.x .NET Framework → 1.1 .NET 10)

- `config.json` and `rdp-files\` are read as-is, no conversion needed. On the first `Save`/`Connect`, each `.rdp` file is rewritten with the display settings of its profile.
- The old `Properties/Resources.resx` stored the pictures as `ResXFileRef` and the form icons as `BinaryFormatter` payloads, which .NET cannot read. `Resources\icon.ico` and `Resources\banner.png` are now plain files.
- The assembly is no longer signed (`Costura.Fody` and the signing key are gone, `PublishSingleFile` replaces Costura).

## Migration notes (WinForms UI → WPF UI)

- `MainForm`/`About` (`.cs` + `.Designer.cs` + `.resx`) became `src/Views/MainWindow.xaml` and `src/Views/AboutWindow.xaml`. There is no `App.xaml`: `Program.cs` keeps the `Main()` entry point, because the language has to be applied before the first window is parsed.
- Client areas: 485 x 426 for the main window (the WinForms build used 600 x 540), 325 x 145 for the About box, with `ResizeMode="CanMinimize"` (the old `MaximizeBox = false`).
- The owner-drawn `ListBox` (`DrawItem`) is now a `ListBox.ItemTemplate` (icon + `{Binding Name}`). `Profile` implements `INotifyPropertyChanged` for `Name`, which replaces the `listBox.DisplayMember = null` refresh trick.
- `UseSystemPasswordChar` became a `PasswordBox`; its `Password` is read/written from the code-behind, it is not a bindable property.
- Texts are still `{x:Static Strings.X}`: they are resolved while the XAML is parsed, which is why `Strings.ApplyLanguage()` must run first.
- High DPI: `dpiAware`/`dpiAwareness=PerMonitorV2` moved to `app.manifest` (the WinForms SDK of .NET 10 strips `dpiAware`, WPF reads it from the manifest). No `SetHighDpiMode()`/`SetDefaultFont()` call is needed anymore.
- `Profile.PrepareRdpFile()` no longer uses `System.Windows.Forms.Screen.PrimaryScreen`: `mstsc.exe` wants **pixels**, and the WPF `SystemParameters` report device independent units, so the size of the primary screen now comes from `GetSystemMetrics`. `UseWindowsForms` is gone from the project file.
- `Connect`/`Options` wait for `mstsc.exe` with `await WaitForExitAsync()`. The WinForms handler called `WaitForExit()`, which is not an option in WPF: blocking the dispatcher leaves the window unpainted (grey) while the remote desktop session runs.
- The window is now painted by WPF, so a screenshot of the old build is only close in layout, not in look (Segoe UI, themed checkboxes).
