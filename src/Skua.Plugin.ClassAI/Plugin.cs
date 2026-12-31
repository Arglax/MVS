using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Skua.Core.Interfaces;
using Skua.Core.Models.Skills;
using Skua.Shared.Avalonia.Services;
namespace RotationLab;
public sealed class RotationPlugin : ISkuaPlugin
{
public string Name => "Class AI";
public string Author => "Rotation Lab";
public string Description => "Optional adaptive skill learning and class rotation exports.";
public List<IOption>? Options => null;
IAdvancedSkillContainer? skillSets; Runtime? run; IPluginHelper? menu; PluginWindow? window; IActivatableLifetime? lifetime;
public void Load(IServiceProvider provider, IPluginHelper helper)
{
menu = helper;
skillSets = provider.GetService(typeof(IAdvancedSkillContainer)) as IAdvancedSkillContainer;
run = new(provider.GetService(typeof(IScriptInterface)) as IScriptInterface ?? IScriptInterface.Instance);
run.SkillSets = skillSets; run.Start();
_ = Register(run);
}
async Task Register(Runtime session)
{
while (!session.Closed && (Application.Current == null))
await Task.Delay(250).ConfigureAwait(false);
if (session.Closed)
return;
Dispatcher.UIThread.Post(() =>
{
if (session.Closed)
return;
lifetime = Application.Current?.ApplicationLifetime as IActivatableLifetime;
if (lifetime != null)
{
lifetime.Activated += Resume;
lifetime.Deactivated += Pause;
}
menu?.AddMenuButton(Name, Open);
});
}
void Resume(object? sender, EventArgs e) => run?.Send(new(Op.Reload));
void Pause(object? sender, EventArgs e) => run?.Send(new(Op.Flush));
public void Unload()
{
run?.Close();
if (Application.Current == null)
return;
Dispatcher.UIThread.Post(() => { if (lifetime != null) { lifetime.Activated -= Resume; lifetime.Deactivated -= Pause; } menu?.RemoveMenuButton(Name); window?.Close(); });
}
static string Order(string line) => line.Split('=') is { Length: >= 3 } p ? p[2] : line;
void Open()
{
if (window != null)
{
window.Activate();
return;
}
var h = run!;
var root = new StackPanel { Spacing = 12, Margin = new Thickness(14), MaxWidth = 640 };
root.Classes.Add("skua");
var sections = new Dictionary<string, StackPanel>();
StackPanel Sec(string key) => sections.TryGetValue(key, out var found) ? found : sections[key] = new StackPanel { Spacing = 10 };
StackPanel panel = Sec("head");
TextBlock Label(string text, int size = 15)
{
var label = new TextBlock { Text = text, FontSize = size, TextWrapping = TextWrapping.Wrap };
if (size <= 13)
label.Bind(TextBlock.ForegroundProperty, label.GetResourceObservable("SkuaMutedTextBrush"));
panel.Children.Add(label);
return label;
}
Label("Class AI", 24).FontWeight = FontWeight.Bold;
Label("Learns a skill order while the skill timer runs. Off keeps your normal rotation.");
var on = new CheckBox { Content = "Enable reinforcement learning", MinHeight = 52 };
var picker = new ComboBox { ItemsSource = new[] { "Auto by class", "Solo", "Boss", "Farm", "Ultra / Party", "Support" }, MinHeight = 52, HorizontalAlignment = HorizontalAlignment.Stretch };
panel.Children.Add(on);
panel = Sec("setup");
Label("Setup", 19).FontWeight = FontWeight.SemiBold;
Label("Fight type", 13);
panel.Children.Add(picker);
Label("Saved Skills row", 13);
var rows=new ComboBox { HorizontalAlignment=HorizontalAlignment.Stretch, MinHeight=52 };
panel.Children.Add(rows);
var rowPreview=Label("", 13);
var allRows=new List<AdvancedSkill?>();
string selectedClass="",selectedMode="";
bool refreshingRows=false;
void RefreshRows(string cls,string mode){
refreshingRows=true;
allRows=[null,..(skillSets?.LoadedSkills.OrderBy(x=>x.ClassName).ThenBy(x=>x.ClassUseMode).Cast<AdvancedSkill?>()??Enumerable.Empty<AdvancedSkill?>())];
rows.ItemsSource=allRows.Select(x=>x==null?"Auto – equipped class":$"{x.ClassName} / {x.ClassUseMode}").ToArray();
int i=allRows.FindIndex(x=>x?.ClassName==cls&&x.ClassUseMode.ToString()==mode);
rows.SelectedIndex=Math.Max(0,i);
refreshingRows=false;
}
var hp=new Slider{Minimum=0,Maximum=90,TickFrequency=5,IsSnapToTickEnabled=true,MinHeight=30};
var mp=new Slider{Minimum=0,Maximum=50,TickFrequency=1,IsSnapToTickEnabled=true,MinHeight=30};
panel = Sec("limits");
var hpLabel=Label("HP floor");panel.Children.Add(hp);
var mpLabel=Label("MP floor");panel.Children.Add(mp);
var aura=new CheckBox{Content="Prioritize expiring required auras"};
var range=new CheckBox{Content="Farm: only 5,000–10,000 maximum HP enemies"};
panel.Children.Add(aura);panel.Children.Add(range);
var rate = Label("Exploration ceiling");
var slider = new Slider { Minimum = 2, Maximum = 15, TickFrequency = 1, IsSnapToTickEnabled = true, MinHeight = 50 };
var potion = new CheckBox { Content = "Allow slot 5 in potion rotations", MinHeight = 48 };
panel.Children.Add(slider);
panel.Children.Add(potion);
panel = Sec("live");
Label("Right now", 19).FontWeight = FontWeight.SemiBold;
var live = Label("Loading…");
Label("DPS uses target HP loss and can include allies. Party size uses nearby players.", 13);
var farmText=Label("");
panel = Sec("head");
var note = Label("");
note.Bind(TextBlock.ForegroundProperty, note.GetResourceObservable("SkuaAccentBrush"));
Button Add(string title, Action action)
{
var b = new Button { Content = title, MinHeight = 48, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Center };
b.Classes.Add("skua-button");
b.Click += (_, _) => action();
panel.Children.Add(b);
return b;
}
void Request(Op op, string? text = null)
{
var view = h.Current;
if (view == null)
{
h.Message = "Start the skill timer and target an enemy first.";
return;
}
h.Message = "";
h.Send(new(op, view, Text: text));
}
panel = Sec("setup");
Add("Refresh Saved Skills",()=>RefreshRows(selectedClass,selectedMode));
AdvancedSkill? SelectedRow()=>rows.SelectedIndex>0&&rows.SelectedIndex<allRows.Count?allRows[rows.SelectedIndex]:
h.Current is { } v ? skillSets?.GetClassModeSkills(v.Profile.Name,v.Profile.SavedMode):null;
long traceConfirm=0;
void SaveRotation(bool observed){
try {
var v=h.Current;var row=SelectedRow();
if(v==null||row==null||skillSets==null||row.ClassName!=v.Profile.Name||row.ClassUseMode.ToString()!=v.Profile.SavedMode)
throw new InvalidOperationException("Select the matching Saved Skills row and learn with that class first.");
var policy=v.Profile.Policy;
if(policy.Stage!=Stage.Approved)throw new InvalidOperationException("Wait for the 30 + 30 evaluation to pass.");
string proposed=v.Profile.Rotations[policy.FrozenArm].Line;
if(observed){
if(policy.Best==null)throw new InvalidOperationException("No recorded successful sequence yet.");
if(Environment.TickCount64>traceConfirm){traceConfirm=Environment.TickCount64+5000;h.Message="The observed sequence is not separately validated and may omit conditional actions. Click again within five seconds to save it.";return;}
traceConfirm=0;
proposed=policy.Best;
}
SavedSkills.Apply(skillSets,h.Root,row,proposed);
h.Set(h.Options with{Enabled=false});on.IsChecked=false;
h.Message=(observed?"Saved observed sequence.":"Saved approved source candidate.")+" Original backed up. Refresh Skills and reload this class/mode before fighting.";
RefreshRows(row.ClassName,row.ClassUseMode.ToString());
}catch(Exception e){h.Message=e.Message;}
}
panel = Sec("skills");
Add("Save approved candidate to Skills",()=>SaveRotation(false));
Add("Save observed sequence (experimental)",()=>SaveRotation(true));
Add("Undo last Skills save",()=>{
try{
var row=SelectedRow();if(row==null||skillSets==null)throw new InvalidOperationException("Select a saved row.");
var current=skillSets.GetClassModeSkills(row.ClassName,row.ClassUseMode.ToString())??row;
h.Message=SavedSkills.Undo(skillSets,h.Root,current)?"Original restored. Reload the skill mode.":"No backup for this row.";
RefreshRows(row.ClassName,row.ClassUseMode.ToString());
}catch(Exception e){h.Message=e.Message;}
});
var freeze = Add("Lock current best", () => Request(Op.Lock));
long confirm = 0;
Add("Reset this class to baseline", () => { if (Environment.TickCount64 > confirm) { confirm = Environment.TickCount64 + 5000; h.Message = "Tap again within five seconds to archive all modes for this class."; } else { confirm = 0; Request(Op.Reset); } });
panel = Sec("share");
Label("Export saves Skua text and JSON copies. Paste a code or one matching skill line below.", 14);
var code = new TextBox { MinHeight = 86, MaxHeight = 140, MaxLength = 12000, TextWrapping = TextWrapping.Wrap };
panel.Children.Add(code);
Add("Export and select code", () => { h.Output = ""; Request(Op.Export); });
Add("Import as a candidate", () => Request(Op.Import, code.Text));
panel = Sec("log");
var record = new CheckBox { Content = "Record my fights on this device (hand play too)", MinHeight = 48 };
var share = new CheckBox { Content = "Send my fight log to the developer", MinHeight = 48 };
panel.Children.Add(record);
panel.Children.Add(share);
Label("The log holds class, rank, monster, skill order and timing. No names, chat or account details. It is only used to work out better rotations for everyone.", 13);
panel = Sec("tips");
Label("Suggestions", 19).FontWeight = FontWeight.SemiBold;
var mineText = Label("");
void Offer(Advice? a)
{
if (a == null)
{
h.Message = "Nothing to use yet.";
return;
}
code.Text = a.Line;
if (h.Current == null)
h.Message = "Placed in the Share a rotation box. Turn learning on, start the skill timer, then tap Import as a candidate.";
else
Request(Op.Import, a.Line);
}
var mineButton = Add("Try my best order as a candidate", () => Offer(h.Mined));
mineButton.Classes.Add("skua-primary");
var pickText = Label("");
var pickButton = Add("Try the shared pick as a candidate", () => Offer(h.Picks.FirstOrDefault()));
bool initialized = false;
void Change()
{
rate.Text = $"Exploration ceiling   {slider.Value:F0}%";
hpLabel.Text=$"HP recovery floor   {hp.Value:F0}%";mpLabel.Text=$"MP recovery floor   {mp.Value:F0}%";
if(rows.SelectedIndex>0&&rows.SelectedIndex<allRows.Count){var r=allRows[rows.SelectedIndex]!;selectedClass=r.ClassName;selectedMode=r.ClassUseMode.ToString();rowPreview.Text=r.Skills;}
else {selectedClass=selectedMode="";rowPreview.Text="";}
rowPreview.IsVisible=rowPreview.Text.Length>0;
if (initialized)
h.Set(new(on.IsChecked == true, picker.SelectedIndex, (float)slider.Value / 100, potion.IsChecked == true,(int)hp.Value,(int)mp.Value,aura.IsChecked==true,range.IsChecked==true,selectedClass,selectedMode,record.IsChecked==true,share.IsChecked==true));
}
on.IsCheckedChanged += (_, _) => Change();
record.IsCheckedChanged += (_, _) => Change();
share.IsCheckedChanged += (_, _) => Change();
potion.IsCheckedChanged += (_, _) => Change();
picker.SelectionChanged += (_, _) => Change();
slider.ValueChanged += (_, _) => Change();
hp.ValueChanged+=(_,_)=>Change();mp.ValueChanged+=(_,_)=>Change();aura.IsCheckedChanged+=(_,_)=>Change();range.IsCheckedChanged+=(_,_)=>Change();
rows.SelectionChanged+=(_,_)=>{if(refreshingRows)return; if(rows.SelectedIndex>0&&rows.SelectedIndex<allRows.Count){
picker.SelectedIndex=allRows[rows.SelectedIndex]!.ClassUseMode switch {ClassUseMode.Farm=>3,ClassUseMode.Atk or ClassUseMode.Def or ClassUseMode.Dodge=>2,ClassUseMode.Supp=>5,ClassUseMode.Ultra=>4,_=>1};} Change();};
void Refresh()
{
if (!initialized && h.Ready)
{
var o = h.Options;
on.IsChecked = o.Enabled;
picker.SelectedIndex = o.Selection;
slider.Value = o.Exploration * 100;
potion.IsChecked = o.Potion;
hp.Value=o.HpFloor;mp.Value=o.MpFloor;aura.IsChecked=o.AuraPriority;range.IsChecked=o.Farm5k;
record.IsChecked = o.Record; share.IsChecked = o.Share;
RefreshRows(o.SavedClass,o.SavedMode);
Change();
initialized = true;
}
on.IsEnabled = picker.IsEnabled = slider.IsEnabled = potion.IsEnabled = initialized;
live.Text = !h.Options.Enabled ? "Off. Your normal rotation is in control." : h.Current?.Status ?? "Waiting for combat…";
farmText.Text=h.Options.Enabled?h.FarmStatus:"";
farmText.IsVisible=farmText.Text.Length>0;
share.IsEnabled = initialized && record.IsChecked == true;
var mined = h.Mined;
mineText.Text = !h.Options.Record ? "Recording is off." : mined == null
? $"{h.Recorded} fights recorded this session. A suggestion appears after 5 won fights against the same monster."
: $"Your fastest fights against {mined.Monster}: {Order(mined.Line)}\n{mined.Fights} fights   {mined.Dps:F0} DPS in the best third, {mined.AllDps:F0} on average";
mineButton.IsVisible = mined != null;
var picks = h.Picks;
pickButton.IsVisible = picks.Length > 0;
pickText.Text = picks.Length == 0 ? "No shared pick for this class and monster yet."
: string.Join("\n", picks.Select(a => $"Shared for {a.Monster}: {Order(a.Line)}   {a.Dps:F0} DPS, {a.Fights} fights, {a.Players} players"));
note.Text = h.Message + (h.Dropped > 0 ? $"   Skipped updates {h.Dropped}" : "");
note.IsVisible = note.Text.Trim().Length > 0;
freeze.Content = h.Current?.Profile.Policy.Locked == true ? "Unlock current best" : "Lock current best";
if (h.Output.Length > 0)
{
code.Text = h.Output;
h.Output = "";
code.Focus();
code.SelectAll();
}
}
Refresh();
var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(600) };
timer.Tick += (_, _) => Refresh();
timer.Start();
Border Card(Control content)
{
var card = new Border { CornerRadius = new CornerRadius(10), Padding = new Thickness(14), BorderThickness = new Thickness(1), Child = content };
card.Bind(Border.BackgroundProperty, card.GetResourceObservable("SkuaSurfaceAltBrush"));
card.Bind(Border.BorderBrushProperty, card.GetResourceObservable("SkuaBorderBrush"));
return card;
}
root.Children.Add(Sec("head"));
foreach (string key in new[] { "live", "tips", "setup" })
root.Children.Add(Card(Sec(key)));
foreach (var (key, title) in new[] { ("limits", "Safety limits"), ("skills", "Save to Skills"), ("share", "Share a rotation"), ("log", "Fight log") })
root.Children.Add(new Expander { Header = title, HorizontalAlignment = HorizontalAlignment.Stretch, MinHeight = 48, Content = Sec(key) });
var shown = PluginWindow.Show(new ScrollViewer { Content = root }, Name, 620, 760, 380, 360);
shown.Closed += (_, _) => { timer.Stop(); window = null; };
window = shown;
}
}
