using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using Android.Content;
using Android.Security.Keystore;
using Java.Security;
using Javax.Crypto;
using Javax.Crypto.Spec;
using Newtonsoft.Json;
namespace MoVibeSkua.Android.Platform;
public sealed class SavedAccount : INotifyPropertyChanged
{
public event PropertyChangedEventHandler? PropertyChanged;
public string Username { get; set; } = string.Empty;
public string Password { get; set; } = string.Empty;
public string Server { get; set; } = "Twilly";
[JsonIgnore]
public int Index { get; set; }
private bool _isSelected;
[JsonIgnore]
public bool IsSelected
{
get => _isSelected;
set
{
if (_isSelected == value)
return;
_isSelected = value;
PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected)));
}
}
[JsonIgnore]
public string Title => Streamer.IsOn ? Streamer.AccountAlias(Index) : Username;
[JsonIgnore]
public string Subtitle => $"Server: {Server}";
}
public static class SavedAccounts
{
private const string PrefsName = "movibeskua.accounts";
private const string KeyAlias = "movibeskua.accounts.key";
private const string ListKey = "list";
private const string BackupKey = "list.bak";
public const string NotSavedNote = "The saved accounts could not be updated. Nothing was changed; try again or restart MVS.";
#pragma warning disable CS0618, CA1422
private static ISharedPreferences? Prefs =>
global::Android.App.Application.Context.GetSharedPreferences(PrefsName, FileCreationMode.Private | FileCreationMode.MultiProcess);
#pragma warning restore CS0618, CA1422
public static List<SavedAccount> Load()
{
try
{
return Read();
}
catch (Exception ex)
{
Trace.WriteLine($"[Accounts] load failed: {ex.GetType().Name}");
return new();
}
}
public static List<SavedAccount>? Update(Action<List<SavedAccount>> change)
{
try
{
using FileStream? gate = Lock();
if (gate is null)
return null;
List<SavedAccount> accounts = ReadForUpdate();
change(accounts);
string stored = Encrypt(JsonConvert.SerializeObject(accounts));
return Prefs?.Edit()?.PutString(ListKey, stored)?.Commit() == true ? accounts : null;
}
catch (Exception ex)
{
Trace.WriteLine($"[Accounts] save failed: {ex.GetType().Name}");
return null;
}
}
private static List<SavedAccount> Read()
{
string? stored = Prefs?.GetString(ListKey, null);
return string.IsNullOrEmpty(stored) ? new() : JsonConvert.DeserializeObject<List<SavedAccount>>(Decrypt(stored)) ?? new();
}
private static List<SavedAccount> ReadForUpdate()
{
for (int attempt = 1; ; attempt++)
{
try
{
return Read();
}
catch (Exception ex)
{
Trace.WriteLine($"[Accounts] read before saving failed ({attempt}/3): {ex.GetType().Name}");
if (attempt < 3)
{
Thread.Sleep(100);
continue;
}
if (ex is not (AEADBadTagException or KeyNotFoundException or JsonException or FormatException or IndexOutOfRangeException))
throw;
if (Prefs?.Edit()?.PutString(BackupKey, Prefs?.GetString(ListKey, null))?.Commit() != true)
throw;
Trace.WriteLine("[Accounts] unreadable list kept as a backup, starting a new one");
return new();
}
}
}
private static FileStream? Lock()
{
string path = Path.Combine(global::Android.App.Application.Context.FilesDir!.AbsolutePath, "accounts.lock");
for (int attempt = 1; ; attempt++)
{
try
{
return new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
}
catch (IOException ex)
{
if (attempt == 20)
{
Trace.WriteLine($"[Accounts] another client holds the list: {ex.GetType().Name}");
return null;
}
Thread.Sleep(50);
}
}
}
private static IKey GetKey(bool create)
{
KeyStore store = KeyStore.GetInstance("AndroidKeyStore")!;
store.Load(null);
if (store.GetKey(KeyAlias, null) is IKey existing)
return existing;
if (!create)
throw new KeyNotFoundException("the accounts key is not in the Keystore");
KeyGenerator generator = KeyGenerator.GetInstance(KeyProperties.KeyAlgorithmAes, "AndroidKeyStore")!;
generator.Init(new KeyGenParameterSpec.Builder(KeyAlias, KeyStorePurpose.Encrypt | KeyStorePurpose.Decrypt)
.SetBlockModes(KeyProperties.BlockModeGcm)
.SetEncryptionPaddings(KeyProperties.EncryptionPaddingNone)
.Build());
return generator.GenerateKey()!;
}
private static string Encrypt(string plain)
{
Cipher cipher = Cipher.GetInstance("AES/GCM/NoPadding")!;
cipher.Init(CipherMode.EncryptMode, GetKey(create: true));
byte[] iv = cipher.GetIV()!;
byte[] data = cipher.DoFinal(Encoding.UTF8.GetBytes(plain))!;
return Convert.ToBase64String(iv) + ":" + Convert.ToBase64String(data);
}
private static string Decrypt(string stored)
{
string[] parts = stored.Split(':', 2);
Cipher cipher = Cipher.GetInstance("AES/GCM/NoPadding")!;
cipher.Init(CipherMode.DecryptMode, GetKey(create: false), new GCMParameterSpec(128, Convert.FromBase64String(parts[0])));
return Encoding.UTF8.GetString(cipher.DoFinal(Convert.FromBase64String(parts[1]))!);
}
}
