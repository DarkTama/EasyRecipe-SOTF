using RedLoader;
using SonsSdk;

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
        RLog.Msg("EasyRecipe initialized.");
    }

    protected override void OnSdkInitialized()
    {
    }
}
