using System.Collections.Generic;
namespace MoVibeSkua.Android.Views;
public sealed record Supporter(string Name, string Tier)
{
public string Mark => Tier == "VIP" ? "\u265B" : "\u2605";
}
public static class Supporters
{
public static IReadOnlyList<Supporter> All { get; } = new[]
{
new Supporter("Josiewu", "VIP"),
new Supporter("alqueza", "Premium"),
};
}
