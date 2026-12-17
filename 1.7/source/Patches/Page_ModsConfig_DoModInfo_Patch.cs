using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace WSModTags
{
    [HarmonyPatch(typeof(Page_ModsConfig), "DoModInfo", typeof(Rect), typeof(ModMetaData))]
    internal static class Page_ModsConfig_DoModInfo_Patch
    {
        [HarmonyPrefix]
        [HarmonyInfix(typeof(List<FloatMenuOption>), nameof(List<FloatMenuOption>.Count), InnerTargetKind.Getter)]
        private static void AddBuildOption(List<FloatMenuOption> __instance, [HarmonyOuter] ModMetaData mod)
        {
            if (ModAssetPackBuilder.CanBuild(mod))
            {
                __instance.Add(new FloatMenuOption(
                    "WSModTags.BuildAssetPacks".Translate(),
                    () => ModAssetPackBuilder.QueueBuild(mod)));
            }
        }
    }
}
