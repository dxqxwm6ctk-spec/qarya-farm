using System;
using UnityEngine;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using GoogleMobileAds.Ump.Api;
#endif

namespace Qarya
{
    public enum AdState { Off, Loading, Ready, None, Showing }

    /// <summary>One kind of ad only: a video the player asks for, which finishes the work of one workshop. Nothing is fetched before that.</summary>
    public static class Ads
    {
        /// <summary>Google's public test units. They earn nothing; the real ones replace them before an update with ads goes out.</summary>
        const string AndroidUnit = "ca-app-pub-3940256099942544/5224354917", AppleUnit = "ca-app-pub-3940256099942544/1712485313";
        const float RetryAfter = 30;

        /// <summary>Playtests on a computer: true pretends there is a video.</summary>
        public static bool Pretend;
        public static AdState State { get; private set; }
        static float failedAt;

        static void Failed(string why)
        {
            Debug.Log($"[Ads] {why}");
            State = AdState.None;
            failedAt = Time.realtimeSinceStartup;
        }

        /// <summary>Called when the player taps the offer.</summary>
        public static void Prepare()
        {
            if (!Offered || State is AdState.Loading or AdState.Ready or AdState.Showing) return;
            if (State == AdState.None && Time.realtimeSinceStartup - failedAt < RetryAfter) return;
            State = AdState.Loading;
            Load();
        }

#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
        public static bool Offered => true;
        static RewardedAd ad;
        static bool started, asked, earned, closed;
        static Action reward;

        // Google answers on its own threads; everything below comes back to Unity's first.
        static void Main(Action a) => MobileAdsEventExecutor.ExecuteInUpdate(a);

        static void Load()
        {
            if (started) { Fetch(); return; }
            MobileAdsEventExecutor.Initialize();
            if (asked) { Begin(); return; }
            // In Europe the player has to be asked first; elsewhere this passes without showing anything.
            ConsentInformation.Update(new ConsentRequestParameters(), e => Main(() =>
            {
                if (e != null) { Debug.Log($"[Ads] consent: {e.Message}"); Begin(); return; }
                ConsentForm.LoadAndShowConsentFormIfRequired(f => Main(() => { asked = f == null; Begin(); }));
            }));
        }

        static void Begin()
        {
            if (!ConsentInformation.CanRequestAds()) { Failed("no consent"); return; }
            MobileAds.SetiOSAppPauseOnBackground(true);
            MobileAds.SetRequestConfiguration(new RequestConfiguration { MaxAdContentRating = MaxAdContentRating.G });
            MobileAds.Initialize(s => Main(() => { if (s == null) { Failed("did not start"); return; } started = true; Fetch(); }));
        }

        static void Fetch()
        {
            if (!ConsentInformation.CanRequestAds()) { Failed("no consent"); return; }
            RewardedAd.Load(Application.platform == RuntimePlatform.IPhonePlayer ? AppleUnit : AndroidUnit, new AdRequest(), (a, e) => Main(() =>
            {
                if (e != null || a == null) { Failed($"none: {e?.GetMessage()}"); return; }
                ad = a;
                State = AdState.Ready;
                Debug.Log("[Ads] ready");
                a.OnAdFullScreenContentClosed += () => Main(() => { Debug.Log("[Ads] closed"); Drop(); closed = true; Settle(); });
                a.OnAdFullScreenContentFailed += x => Main(() => { Drop(); Failed($"would not open: {x.GetMessage()}"); });
            }));
        }

        static void Drop() { ad?.Destroy(); ad = null; State = AdState.Off; AudioListener.pause = false; }

        /// <summary>The reward is given once, after the video is both earned and gone.</summary>
        static void Settle()
        {
            if (!earned || !closed || reward == null) return;
            var r = reward;
            reward = null;
            r();
        }

        public static bool Watch(Action onEarned)
        {
            if (State != AdState.Ready) return false;
            if (ad == null || !ad.CanShowAd()) { Drop(); return false; } // an ad goes stale after an hour
            State = AdState.Showing;
            earned = closed = false;
            reward = onEarned;
            AudioListener.pause = true;
            ad.Show(_ => Main(() => { Debug.Log("[Ads] earned"); earned = true; Settle(); }));
            return true;
        }

        /// <summary>Only where the law gives a choice, and only once the player has been asked.</summary>
        public static bool CanChoose => ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;
        public static void Choose()
        {
            MobileAdsEventExecutor.Initialize();
            ConsentForm.ShowPrivacyOptionsForm(e => Main(() => { if (e != null) Debug.Log($"[Ads] choices: {e.Message}"); else if (State == AdState.Ready) Drop(); }));
        }
#else
        public static bool Offered => Pretend;
        public static bool CanChoose => Pretend;
        public static void Choose() { }
        static void Load() => State = AdState.Ready;
        public static bool Watch(Action onEarned)
        {
            if (State != AdState.Ready) return false;
            State = AdState.Off;
            onEarned();
            return true;
        }
#endif
    }
}
