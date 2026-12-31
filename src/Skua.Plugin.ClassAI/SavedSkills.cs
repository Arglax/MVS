using Skua.Core.Interfaces;
using Skua.Core.Models.Skills;
namespace RotationLab;
internal sealed record SkillBackup(AdvancedSkill Original,AdvancedSkill Applied);
internal static class SavedSkills{
public static AdvancedSkill Make(AdvancedSkill original,string line){
var r=new Rotation(line,original.ClassName);
var copy=new AdvancedSkill(original.ClassName,string.Join(" | ",r.Tokens),r.Timeout,original.ClassUseMode,
r.Suffix.Contains("Use if Available",StringComparison.OrdinalIgnoreCase)?SkillUseMode.UseIfAvailable:SkillUseMode.WaitForCooldown,
original.ResetComboOnTargetChange);
return copy;
}
public static string BackupPath(string root,AdvancedSkill skill)=>Path.Combine(root,"undo",Disk.Safe(skill.ClassName),skill.ClassUseMode+".json");
public static void Apply(IAdvancedSkillContainer container,string root,AdvancedSkill original,string line){
var replacement=Make(original,line);
var existing=container.GetClassModeSkills(original.ClassName,original.ClassUseMode.ToString());
if(existing==null||existing.SaveString!=original.SaveString)throw new InvalidOperationException("Skills row changed; refresh and try again.");
Disk.Write(BackupPath(root,original),new SkillBackup(original,replacement));
container.TryOverride(replacement);
}
public static bool Undo(IAdvancedSkillContainer container,string root,AdvancedSkill current){
var backup=Disk.Read<SkillBackup>(BackupPath(root,current));
if(backup==null)return false;
if(current.SaveString!=backup.Applied.SaveString)throw new InvalidOperationException("Skills row changed since save. Backup retained.");
container.TryOverride(backup.Original);return true;
}
}
