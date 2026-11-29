using EasyRecipe.Config;
using RedLoader;
using SonsSdk;
using SUI;

namespace EasyRecipe;

/// <summary>
/// RedLoader entry point for the EasyRecipe mod.
/// </summary>
public sealed class EasyRecipeMod : SonsMod
{
    public EasyRecipeMod()
    {
        HarmonyPatchAll = true;
    }

    protected override void OnInitializeMod()
    {
        EasyRecipeConfig.Init();
        RLog.Msg("EasyRecipe initialized.");
    }

    protected override void OnSdkInitialized()
    {
        SettingsRegistry.CreateSettings(this, null, typeof(EasyRecipeConfig), false, null);
    }
}
