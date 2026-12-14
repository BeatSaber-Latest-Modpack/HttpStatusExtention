using HarmonyLib;
using IPA.Loader;
using System;
using System.Reflection;

namespace HttpStatusExtention.HarmonyPathces
{
    // 対象型を属性の文字列で指定すると、PatchAll 時に AccessTools.TypeByName が走り
    // SongRequestManagerV2 未導入環境で IPA/Harmony がエラーログを出すため、
    // プラグインの導入を確認してから TargetMethod で解決する。
    [HarmonyPatch]
    public class SRMConigPatch
    {
        private const string SRM_PLUGIN_ID = "SongRequestManagerV2";
        private const string SRM_PLUGIN_NAME = "Song Request Manager V2";
        private const string SRM_CONFIG_TYPE_NAME = "SongRequestManagerV2.Configuration.RequestBotConfig";

        /// <summary>
        /// SongRequestManagerV2 が有効な場合のみ、そのアセンブリから設定クラスの型を取得する。
        /// 未導入の場合はアセンブリ解決を一切行わずに null を返す。
        /// </summary>
        internal static Type GetRequestBotConfigType()
        {
            var metadata = PluginManager.GetPluginFromId(SRM_PLUGIN_ID) ?? PluginManager.GetPlugin(SRM_PLUGIN_NAME);
            return metadata?.Assembly?.GetType(SRM_CONFIG_TYPE_NAME, false);
        }

        [HarmonyPrepare]
        public static bool Prepare()
        {
            return GetRequestBotConfigType()?.GetProperty("RequestQueueOpen", BindingFlags.Instance | BindingFlags.Public)?.GetSetMethod() != null;
        }

        [HarmonyTargetMethod]
        public static MethodBase TargetMethod()
        {
            return GetRequestBotConfigType()?.GetProperty("RequestQueueOpen", BindingFlags.Instance | BindingFlags.Public)?.GetSetMethod();
        }

        public static void Postfix(ref object __instance)
        {
            var isOpen = (bool)__instance.GetType().GetProperty("RequestQueueOpen").GetValue(__instance);
            OnQueueStatusChanged?.Invoke(isOpen);
        }

        public static event Action<bool> OnQueueStatusChanged;
    }
}
