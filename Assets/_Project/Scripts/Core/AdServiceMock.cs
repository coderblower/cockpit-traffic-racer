using System;
using System.Collections;
using UnityEngine;

namespace CockpitRacer.Core
{
    public interface IAdService
    {
        bool IsRewardedReady { get; }
        bool IsShowingAd { get; }
        float RemainingAdProgress01 { get; }
        void ShowRewarded(MonoBehaviour host, Action onRewarded, Action onFailed = null);
    }

    /// <summary>
    /// Clean MVP mock for Rewarded Ads ("WATCH AD +N2O" & "2X COINS").
    /// Replace with AdMob / Unity LevelPlay implementation before Play Store release.
    /// </summary>
    public class MockAdService : IAdService
    {
        public bool IsRewardedReady => !IsShowingAd;
        public bool IsShowingAd { get; private set; }
        public float RemainingAdProgress01 { get; private set; }

        public void ShowRewarded(MonoBehaviour host, Action onRewarded, Action onFailed = null)
        {
            if (IsShowingAd || host == null)
            {
                onFailed?.Invoke();
                return;
            }
            host.StartCoroutine(SimulateAdRoutine(onRewarded));
        }

        private IEnumerator SimulateAdRoutine(Action onRewarded)
        {
            IsShowingAd = true;
            const float duration = 1.4f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                RemainingAdProgress01 = Mathf.Clamp01(1f - elapsed / duration);
                yield return null;
            }
            IsShowingAd = false;
            RemainingAdProgress01 = 0f;
            onRewarded?.Invoke();
        }
    }
}

