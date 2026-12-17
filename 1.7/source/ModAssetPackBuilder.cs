using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RimWorld;
using UnityStubs;
using Verse;
using Waylith.AssetBake;

namespace WSModTags
{
    internal static class ModAssetPackBuilder
    {
        private static bool buildPending;

        internal static bool CanBuild(ModMetaData mod)
        {
            return !mod.Official && mod.Source == ContentSource.ModsFolder;
        }

        internal static void QueueBuild(ModMetaData mod)
        {
            if (!CanBuild(mod))
            {
                return;
            }
            if (buildPending)
            {
                Messages.Message("WSModTags.AssetPackBuildPending".Translate(), MessageTypeDefOf.RejectInput, historical: false);
                return;
            }

            string modName = mod.Name;
            string root = mod.RootDir.FullName;
            string progressPrefix = "BakingModAssetPacksFor".Translate(modName);
            string currentFolder = root;
            string outsideFolder = null;
            Exception failure = null;
            List<string> loadFolders = new List<string>();
            List<ContentBakeResult> results = new List<ContentBakeResult>();

            buildPending = true;
            LongEventHandler.QueueLongEvent(Build, "BakingModAssetPacks", doAsynchronously: true,
                exceptionHandler: error => failure = error, showExtraUIInfo: true, callback: ShowSummary);

            void Build()
            {
                List<string> candidates = ModContentPack.AllLoadFolders(mod);
                foreach (string folder in candidates)
                {
                    string relative = Path.GetRelativePath(root, folder);
                    if (Path.IsPathRooted(relative) || relative == ".."
                        || relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal))
                    {
                        outsideFolder = folder;
                        return;
                    }
                }

                loadFolders = candidates.Where(ModAssetPacks.HasBakeableContent).ToList();
                foreach (string folder in loadFolders)
                {
                    currentFolder = folder;
                    results.Add(ModAssetPacks.BakeForUpload(folder, file =>
                        LongEventHandler.SetCurrentEventText(progressPrefix + ": " + file)));
                }
            }

            void ShowSummary()
            {
                buildPending = false;

                List<string> lines = new List<string>();
                if (outsideFolder != null)
                {
                    lines.Add("WSModTags.AssetPackBuildOutsideMod".Translate(outsideFolder));
                }
                else if (loadFolders.Count == 0 && failure == null)
                {
                    lines.Add("WSModTags.AssetPackBuildNoFolders".Translate());
                }

                for (int i = 0; i < results.Count; i++)
                {
                    string folder = loadFolders[i];
                    ContentBakeResult result = results[i];
                    if (result.Succeeded)
                    {
                        string archive = Path.Combine(folder, ContentPacks.PackFileName);
                        string key = result.Unchanged ? "WSModTags.AssetPackBuildUpToDate" : "WSModTags.AssetPackBuildRebuilt";
                        lines.Add(key.Translate(archive, result.Entries));
                    }
                    else
                    {
                        lines.Add("WSModTags.AssetPackBuildFailed".Translate(folder));
                        lines.AddRange(result.Errors);
                    }
                }

                if (failure != null)
                {
                    lines.Add("WSModTags.AssetPackBuildFailed".Translate(currentFolder));
                    lines.Add(failure.Message);
                    foreach (string folder in loadFolders.Skip(results.Count + 1))
                    {
                        lines.Add("WSModTags.AssetPackBuildUnprocessed".Translate(folder));
                    }
                }

                string heading = "WSModTags.AssetPackBuildSummary".Translate(modName);
                Find.WindowStack.Add(new Dialog_MessageBox(heading + "\n\n" + string.Join("\n", lines)));
            }
        }
    }
}
