#if UNITY_ANDROID && !UNITY_EDITOR
using GolfStrategyLab.Simulation.Core;
using UnityEngine;

namespace GolfStrategyLab.Simulation.Tests
{
    internal static class AndroidCoreProbe
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void VerifyCore()
        {
            if (!Debug.isDebugBuild)
                return;

            long sum = CoreProbe.Add(int.MaxValue, 1);
            if (sum == 2147483648L)
                Debug.Log($"GSL_CORE_PROBE PASS 2147483647 + 1 = {sum}");
            else
                Debug.LogError($"GSL_CORE_PROBE FAIL expected 2147483648, got {sum}");
        }
    }
}
#endif
