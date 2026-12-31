using Skua.Core.Models.Monsters;
namespace RotationLab;
internal readonly record struct Mob(int Slot,int Id,int Hp,int Max);
internal sealed record PackSample(string Arena,long At,Mob[] Mobs,int Party){
public static PackSample Capture(string arena,IEnumerable<Monster> monsters,bool range,int party)=>
new(arena,Environment.TickCount64,monsters.Where(m=>m.MaxHP>0&&(!range||m.MaxHP is >=5000 and <=10000))
.GroupBy(m=>m.MapID).Select(g=>g.First()).Select(m=>new Mob(m.MapID,m.ID,Math.Clamp(m.HP,0,m.MaxHP),m.MaxHP)).ToArray(),party);
}
internal sealed class FarmMeter{
PackSample? previous;
public long Damage{get;private set;}
public int Kills{get;private set;}
public long LastAt=>previous?.At??0;
public void Reset(PackSample? sample){previous=sample;Damage=0;Kills=0;}
public void Add(PackSample sample){
if(previous==null||previous.Arena!=sample.Arena){Reset(sample);return;}
if(sample.At<=previous.At)return;
foreach(var m in sample.Mobs){
foreach(var old in previous.Mobs){
if(old.Slot!=m.Slot||old.Id!=m.Id||old.Max!=m.Max)continue;
if(old.Hp>m.Hp){Damage+=old.Hp-m.Hp;if(m.Hp==0)Kills++;}
break;
}
}
previous=sample;
}
public (float Dps,float Kpm,float Score) Rate(float seconds){
float t=Math.Max(.25f,seconds),dps=Damage/t,kpm=60* Kills/t;
return(dps,kpm,.32f*dps+.68f*7500* Kills/t);
}
}
