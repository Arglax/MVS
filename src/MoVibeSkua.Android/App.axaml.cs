using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;
using MoVibeSkua.Android.Controls;
using MoVibeSkua.Android.Platform;
using MoVibeSkua.Android.Services;
using MoVibeSkua.Android.ViewModels;
using MoVibeSkua.Android.Views;
using Skua.App.Avalonia.AppStartup;
using Skua.App.Avalonia.Services;
using Skua.Core.AppStartup;
using Skua.Core.Interfaces;
using Skua.Flash.Ruffle;
using Skua.Shared.Avalonia.Controls.Theming;
using Skua.Shared.Avalonia.Services;
namespace MoVibeSkua.Android;
public partial class App : Application
{
private static bool _servicesConfigured;
public override void Initialize()
{
AvaloniaXamlLoader.Load(this);
}
public override void OnFrameworkInitializationCompleted()
{
if (!_servicesConfigured)
{
_servicesConfigured = true;
Trace.WriteLine("[Startup] configuring services");
ConfigureServices();
Usage.UsageTracker.Start(global::Android.App.Application.Context);
Diagnostics.ProblemReports.HookGame(Ioc.Default.GetRequiredService<Skua.Core.Interfaces.IFlashUtil>());
Platform.FollowerSaver.Start();
Platform.ArmyGlobal.Start();
Skua.App.Avalonia.Services.ClassRatings.AttachToGame(Ioc.Default.GetRequiredService<Skua.Core.Interfaces.IFlashUtil>());
}
if (ApplicationLifetime is IActivityApplicationLifetime activity)
activity.MainViewFactory = () => MainView ?? CreateShell();
else if (ApplicationLifetime is ISingleViewApplicationLifetime single)
single.MainView = CreateShell();
base.OnFrameworkInitializationCompleted();
}
public static Avalonia.Controls.Control? MainView { get; set; }
private static Avalonia.Controls.Control CreateShell()
{
Trace.WriteLine("[Startup] creating shell");
MainView = new MobileShellView
{
DataContext = Ioc.Default.GetRequiredService<ShellViewModel>()
};
Trace.WriteLine("[Startup] starting game");
StartGame();
Trace.WriteLine("[Startup] game started");
if (Army.IsFirst)
{
ScheduledLoginScheduler.EnsureArmed(global::Android.App.Application.Context);
ScheduledLoginRunner.StartPendingIfAny();
HibernationGuard.PromptIfNeededWhenReady();
}
return MainView;
}
private void ConfigureServices()
{
Diagnostics.CrashGuard.InstallUi();
AppDomain.CurrentDomain.UnhandledException += (_, e) => Trace.WriteLine($"[Unhandled] {e.ExceptionObject}");
TaskScheduler.UnobservedTaskException += (_, e) =>
{
Trace.WriteLine($"[Unobserved] {e.Exception}");
e.SetObserved();
};
Skua.App.Avalonia.AppStartup.AppFeatures.DeveloperTools = Platform.DevMode.IsOn;
Skua.Shared.Avalonia.Controls.PropertyGridControl.ShowCollectionOverlay = (title, control) =>
{
Modal.Show(close =>
{
var header = new Avalonia.Controls.TextBlock
{
Text = title,
FontSize = 16,
FontWeight = Avalonia.Media.FontWeight.SemiBold,
TextWrapping = Avalonia.Media.TextWrapping.Wrap
};
var closeBtn = new Avalonia.Controls.Button
{
Content = "Close",
MinWidth = 80,
HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right,
Classes = { "skua-button", "skua-primary" }
};
closeBtn.Click += (_, _) => close(string.Empty);
var layout = new Avalonia.Controls.Grid
{
RowDefinitions = new Avalonia.Controls.RowDefinitions("Auto,*,Auto"),
RowSpacing = 10,
Margin = new Avalonia.Thickness(16)
};
Avalonia.Controls.Grid.SetRow(header, 0);
Avalonia.Controls.Grid.SetRow(control, 1);
Avalonia.Controls.Grid.SetRow(closeBtn, 2);
layout.Children.Add(header);
layout.Children.Add(control);
layout.Children.Add(closeBtn);
return new Avalonia.Controls.Border
{
Child = layout,
VerticalAlignment = Avalonia.Layout.VerticalAlignment.Stretch,
Margin = new Avalonia.Thickness(8, 24),
Classes = { "mobile-dialog" }
};
});
return true;
};
ServiceCollection services = new();
services.AddCommonServices();
services.AddCompiler();
services.AddScriptableObjects();
services.AddSingleton<ISettingsService, SettingsService>();
services.AddSingleton<IDispatcherService, DispatcherService>();
services.AddSingleton<IClipboardService, AndroidClipboardService>();
services.AddSingleton<IDialogService, MobileDialogService>();
services.AddSingleton<IWindowService, MobileWindowService>();
services.AddSingleton<IFileDialogService, MobileFileDialogService>();
services.AddSingleton<IThemeService, AvaloniaThemeService>();
services.AddSingleton(HotKeys.CreateHotKeys);
services.AddSingleton<IHotKeyService, HotKeyService>();
services.AddSingleton<ISoundService, AndroidSoundService>();
services.AddSingleton<IScreenshotService, AndroidScreenshotService>();
services.AddSingleton<IProcessService, AndroidProcessService>();
services.AddSingleton(_ => new RuffleHost(new RuffleHostOptions
{
Port = 47911,
Quality = Platform.DeviceProfile.Current.IsLegacyWebView ? "low" : "high",
MaxPixelRatio = ViewModels.GraphicsViewModel.StartupPixelRatio(),
PreferredRenderer = "webgl",
LegacyWebView = Platform.DeviceProfile.Current.IsLegacyWebView,
TouchListRowHeight = Platform.DeviceProfile.Current.IsPhone ? 60 : 0,
EngineMemory = Diagnostics.SelfTest.EngineMemory() is { Length: > 0 } engineMemory ? engineMemory : "fork",
CacheDirectory = System.IO.Path.Combine(global::Android.App.Application.Context.CacheDir!.AbsolutePath, "mvs-game-cache")
}));
services.AddSingleton<RuffleFlashUtil>();
services.AddSingleton<IFlashUtil>(s => s.GetRequiredService<RuffleFlashUtil>());
services.AddSingleton<SkuaStartupHandler>();
services.AddSingleton(PerformanceGuard.Instance);
services.AddSingleton(Input.GamepadService.Instance);
services.AddSingleton<ViewModels.GraphicsViewModel>();
services.AddSingleton<ViewModels.GamepadSettingsViewModel>();
services.AddSingleton<ShellViewModel>();
services.AddSingleton<LoginViewModel>();
services.AddSingleton<ViewModels.ScheduledLoginViewModel>();
Skua.App.Avalonia.AppStartup.Services.AddSkuaMainAppViewModels(services);
Skua.Core.Scripts.ScriptOption.StreamerName = ShellViewModel.StreamerName;
Skua.Core.Scripts.ScriptOption.StreamerGuild = $"< {ShellViewModel.StreamerGuild} >";
Skua.Core.Scripts.ScriptOption.NameTagsDrawnByHost = true;
Skua.Core.Scripts.ScriptOption.DisplayMask = Platform.Streamer.Mask;
Skua.Core.Scripts.ScriptOption.DisplayUnmask = Platform.Streamer.Unmask;
Ioc.Default.ConfigureServices(services.BuildServiceProvider());
PluginWindow.PageHost = (MobileWindowService)Ioc.Default.GetRequiredService<IWindowService>();
Task.Run(() =>
{
try
{
IClientFilesService clientFiles = Ioc.Default.GetRequiredService<IClientFilesService>();
clientFiles.CreateDirectories();
clientFiles.CreateFiles();
Ioc.Default.GetRequiredService<IDiagnosticsService>().Start();
Ioc.Default.GetRequiredService<ISettingsService>().SetApplicationVersion();
}
catch (Exception ex)
{
Trace.WriteLine($"[Startup] {ex}");
}
});
ColorSpectrumFix.Initialize();
IThemeService themeService = Ioc.Default.GetRequiredService<IThemeService>();
themeService.ThemeChanged += _ => ApplyTheme(themeService);
themeService.SchemeChanged += (_, _) => ApplyTheme(themeService);
ApplyTheme(themeService);
}
private static void ApplyGraphics() => Ioc.Default.GetService<ViewModels.GraphicsViewModel>()?.Apply();
private static void StartGame()
{
RuffleFlashUtil flash = Ioc.Default.GetRequiredService<RuffleFlashUtil>();
flash.PageRequested -= GameView.Navigate;
flash.PageRequested += GameView.Navigate;
flash.Host.Control.KeyboardRequested -= GameView.ShowKeyboard;
flash.Host.Control.KeyboardRequested += GameView.ShowKeyboard;
flash.Host.Control.KeyboardStateChanged += open => Views.MobileShellView.Instance?.OnGameKeyboardStateChanged(open);
flash.Host.Control.Connected -= ApplyGraphics;
flash.Host.Control.Connected += ApplyGraphics;
flash.Host.Control.Connected += () =>
{
PerformanceGuard.Instance.ApplyFramePacing();
PerformanceGuard.Instance.SyncPageState();
Services.AudioFocusWatcher.SyncToPage();
ArmyMemory.OnPageConnected();
};
Services.SystemProxyWatcher.Start(global::Android.App.Application.Context, flash.Host);
Services.AudioFocusWatcher.Start(global::Android.App.Application.Context);
Ioc.Default.GetRequiredService<SkuaStartupHandler>().Execute();
Trace.WriteLine("[Startup] initializing flash");
flash.InitializeFlash();
_ = Ioc.Default.GetRequiredService<IScriptInterface>();
ViewModels.LoginViewModel.ApplyAutoRelogin(ViewModels.LoginViewModel.AutoReloginSaved);
Diagnostics.ScriptProblems.Start();
Diagnostics.RunNotifier.Start();
try
{
_ = Ioc.Default.GetRequiredService<Skua.Shared.Avalonia.ViewModels.ScriptSchedulerViewModel>();
}
catch (Exception ex)
{
Trace.WriteLine($"[Startup] Scheduler: {ex}");
}
Bot.AutoEnhance.Install();
Services.ThermalMonitor.Start();
ScriptStatusOverlay.Start();
Platform.BotControl.Start();
DispatcherTimer.RunOnce(() =>
{
KeepAliveService.StartupDone = true;
try
{
if (Army.IsFirst)
KeepAliveService.Start(global::Android.App.Application.Context);
else
KeepAliveService.Hold(global::Android.App.Application.Context, Army.Slot);
}
catch (Exception ex)
{
Trace.WriteLine($"[KeepAlive] {ex.Message}");
}
}, TimeSpan.FromSeconds(5), DispatcherPriority.Background);
_ = Task.Run(InitializeStartupServices);
}
private static async Task InitializeStartupServices()
{
await Task.Delay(500);
try
{
Ioc.Default.GetRequiredService<IPluginManager>().Initialize();
}
catch (Exception ex)
{
Trace.WriteLine($"Startup plugin init failed: {ex.Message}");
}
try
{
Ioc.Default.GetRequiredService<IHotKeyService>().Reload();
}
catch (Exception ex)
{
Trace.WriteLine($"Startup hotkey init failed: {ex.Message}");
}
if (!Army.IsFirst)
return;
try
{
IGetScriptsService getScripts = Ioc.Default.GetRequiredService<IGetScriptsService>();
using (CancellationTokenSource listTimeout = new(TimeSpan.FromSeconds(15)))
{
try
{
await getScripts.RefreshListCacheAsync(listTimeout.Token);
}
catch (OperationCanceledException)
{
}
}
await getScripts.GetScriptsAsync(null, default);
Trace.WriteLine($"[Scripts] {getScripts.Total} scripts, {getScripts.Outdated} outdated, {getScripts.Missing} missing");
ISettingsService settings = Ioc.Default.GetRequiredService<ISettingsService>();
IDialogService dialogs = Ioc.Default.GetRequiredService<IDialogService>();
bool firstRun = getScripts.Missing > 0 && getScripts.Downloaded == 0;
if (!ScheduledLoginRunner.IsScheduledLaunch
&& (firstRun || (settings.Get<bool>("CheckBotScriptsUpdates") && (getScripts.Missing > 0 || getScripts.Outdated > 0)))
&& (settings.Get<bool>("AutoUpdateBotScripts")
|| dialogs.ShowMessageBox(firstRun
? "Download the community bot scripts now? (needed to run scripts)"
: "Would you like to update your scripts?", "Scripts", true) == true))
{
await Skua.Core.Services.ScriptStartupUpdater.DownloadMissingAndOutdatedAsync(getScripts, dialogs);
}
}
catch (Exception ex)
{
Trace.WriteLine($"Script update check failed: {ex.Message}");
}
}
private void ApplyTheme(IThemeService themeService)
{
Dispatcher.UIThread.Post(() =>
{
bool isDark = themeService.IsDarkTheme;
RequestedThemeVariant = isDark ? ThemeVariant.Dark : ThemeVariant.Light;
if (themeService is AvaloniaThemeService ats)
{
ThemeResourceApplicator.ApplyAccentBrushes(this, ats.PrimaryColor, ats.PrimaryForegroundColor, ats.SecondaryColor, ats.SecondaryForegroundColor, isDarkTheme: isDark);
return;
}
ThemeResourceApplicator.ApplyAccentBrushes(this, themeService.SelectedColor?.ToString(), isDarkTheme: isDark);
});
}
}
