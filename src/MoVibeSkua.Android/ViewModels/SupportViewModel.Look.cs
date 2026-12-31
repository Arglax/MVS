using CommunityToolkit.Mvvm.Input;
using MoVibeSkua.Android.Platform;
using MoVibeSkua.Android.Usage;
namespace MoVibeSkua.Android.ViewModels;
public sealed partial class SupportViewModel
{
[RelayCommand]
private void UseRecommendedLook()
{
UsageTracker.Feature("menuOther");
MvsLook.Apply(MvsLook.Recommended);
}
[RelayCommand]
private void UseStockLook()
{
UsageTracker.Feature("menuOther");
MvsLook.Apply(MvsLook.Stock);
}
}
