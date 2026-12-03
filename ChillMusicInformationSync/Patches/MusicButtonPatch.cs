using Bulbul;
using ChillMusicInformationSync.SMTC;
using ChillMusicInformationSync.UISync;
using HarmonyLib;
using System;
using System.Collections;
using UnityEngine;


namespace ChillMusicInformationSync.Patches
{
    /*
    [HarmonyPatch(typeof(FacilityMusic), "PauseMusic")]
    public static class FacilityPausePatch
    {
        [HarmonyPrefix]
        public static bool Prefix()
        {
            if (SMTCStatus.IsControlledByMod)
            {
                SMTCImport.SMTC_Pause();
                return false;
            }
            return true;
        }
    }
    [HarmonyPatch(typeof(FacilityMusic), "UnPauseMusic")]
    public static class FacilityUnPausePatch
    {
        [HarmonyPrefix]
        public static bool Prefix()
        {
            if (SMTCStatus.IsControlledByMod)
            {
                SMTCImport.SMTC_Play();
                return false;
            }
            return true;
        }
    }
    */
    [HarmonyPatch(typeof(FacilityMusic), "UnPauseMusic")]
    public static class FacilityUnPausePatch
    {
        [HarmonyPrefix]
        public static bool Prefix()
        {
            if (SMTCStatus.IsControlledByMod && SMTCStatus.IsPlaying)
            {
                MusicUISync.SetButtonToPause();
                ControlButtonHider.HideOriginalButtons();
                return false;
            }
            return true;
        }
    }
    [HarmonyPatch(typeof(FacilityMusic), "OnClickButtonPlayOrPauseMusic")]
    public class PlayPauseButtonPatch
    {
        [HarmonyPrefix]
        static bool Prefix(FacilityMusic __instance)
        {
            if (SMTCStatus.IsControlledByMod)
            {
                if (!__instance.IsPaused)
                {
                    // --- 1. 执行暂停逻辑 ---
                    SMTCStatus.PlayAttemptId++;
                    SMTCImport.SMTC_Pause();
                    MusicUISync.SetButtonToPlay();
                }
                else
                {
                    // --- 2. 执行播放逻辑 ---
                    int attemptId = ++SMTCStatus.PlayAttemptId;
                    SMTCImport.SMTC_Play();
                    MusicUISync.SetButtonToPause();
                    if (ChillMusicInformationSync.RunnerBehaviour != null)
                    {
                        ChillMusicInformationSync.RunnerBehaviour.StartCoroutine(FallbackToBuiltInIfNoSession(attemptId));
                    }
                }

                return false; // 拦截原生逻辑，防止内置音乐被触发
            }
            return true; // 正常模式
        }
        private static IEnumerator FallbackToBuiltInIfNoSession(int attemptId)
        {
            yield return new WaitForSecondsRealtime(0.45f);
            if (attemptId == SMTCStatus.PlayAttemptId && SMTCStatus.IsControlledByMod && !SMTCStatus.IsPlaying)
            {
                MusicUISync.RestoreBuiltInMusic(true);
            }
        }
    }
    [HarmonyPatch(typeof(FacilityMusic), "IsPaused", MethodType.Getter)]
    public class IsPausedPatch
    {
        static void Postfix(ref bool __result)
        {
            // SMTC 接管时，以 SMTC 的真实播放状态为准，避免与内置 _mainState 脱节
            if (SMTCStatus.IsControlledByMod)
            {
                __result = !SMTCStatus.IsPlaying;
            }
        }
    }
    [HarmonyPatch(typeof(FacilityMusic), "OnClickButtonSkip")]
    public static class OnNextMusicPatch
    {
        [HarmonyPrefix]
        public static bool Prefix()
        {
            if (SMTCStatus.IsControlledByMod)
            {
                SMTCImport.SMTC_Next();
                return false;
            }
            return true;
        }
    }
    [HarmonyPatch(typeof(FacilityMusic), "OnClickButtonBack")]
    public static class OnPreviousMusicPatch
    {
        [HarmonyPrefix]
        public static bool Prefix()
        {
            if (SMTCStatus.IsControlledByMod)
            {
                SMTCImport.SMTC_Previous();
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(FacilityMusic), "IsMusicEmpty", MethodType.Getter)]
    public static class IsMusicEmptyPatch
    {
        [HarmonyPostfix]
        public static void Postfix(ref bool __result)
        {
            if (SMTCStatus.IsControlledByMod)
            {
                __result = false;
            }
        }
    }

    [HarmonyPatch(typeof(MusicService), "IsAllExcludedMusicFromPlaylist", MethodType.Getter)]
    public static class IsAllExcludedMusicPatch
    {
        [HarmonyPostfix]
        public static void Postfix(ref bool __result)
        {
            if (SMTCStatus.IsControlledByMod)
            {
                __result = false;
            }
        }
    }

    [HarmonyPatch(typeof(FacilityMusic), "UpdateFacility")]
    public static class UpdateFacilityEmptyProgressPatch
    {
        // 每帧都会调用，缓存成委托避免反射 Invoke 的装箱和数组分配
        private static readonly Action<FacilityMusic, float> UpdateProgressBarUI;

        static UpdateFacilityEmptyProgressPatch()
        {
            var method = AccessTools.Method(typeof(FacilityMusic), "UpdateProgressBarUI", new[] { typeof(float) });
            if (method != null)
            {
                UpdateProgressBarUI = AccessTools.MethodDelegate<Action<FacilityMusic, float>>(method);
            }
        }

        [HarmonyPostfix]
        public static void Postfix(FacilityMusic __instance)
        {
            if (!SMTCStatus.IsControlledByMod || __instance.PlayingMusic != null || UpdateProgressBarUI == null)
            {
                return;
            }

            // GetCurrentMusicProgress 已被 MusicServiceProgressPatch 接管，返回的是 SMTC 进度
            UpdateProgressBarUI(__instance, __instance.MusicService.GetCurrentMusicProgress());
        }
    }
}
        



