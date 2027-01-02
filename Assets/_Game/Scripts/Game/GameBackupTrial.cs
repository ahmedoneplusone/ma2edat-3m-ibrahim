using System;
using System.Collections;
using UnityEngine;

namespace Maeda
{
    // TEMP: the real game on a virtual phone, told over the intent what to do. Not for the game's branch.
    public sealed partial class Game
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Trial()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            using var intent = activity.Call<AndroidJavaObject>("getIntent");
            string what = intent.Call<string>("getStringExtra", "maeda") ?? "";
            var game = FindAnyObjectByType<Game>();
            game.StartCoroutine(game.Play(what));
#endif
        }

        static void Say(string when) => Debug.Log($"TRIAL {when}: coins {Save.Coins} day {Save.Unlocked} noads {Paid.NoAds} paid [{PlayerPrefs.GetString(Paid.List, "")}] book [{PlayerPrefs.GetString(Wallet.BookKey, "")}] mine {PlayerPrefs.GetString(Wallet.MineKey, "-")} blank {Wallet.Blank} switch {CloudSave.Switch} canSignIn {CloudSave.CanSignIn} outfit {PlayerPrefs.GetInt("maeda.look.outfit", -1)}");

        IEnumerator Play(string what)
        {
            Say("start " + what);
            int closed = 0;
            foreach (string step in what.Split('+'))
            {
                float t = Time.realtimeSinceStartup;
                switch (step)
                {
                    case "off": CloudSave.Enabled = false; break;
                    case "on": CloudSave.Enabled = true; break;
                    case "seed": Save.Coins += 1000; Save.Coins -= 300; Save.Unlock(20); Save.Stars(3, 3); PlayerPrefs.SetInt("maeda.look.own." + Extras.Outfits[1].id, 1); Extras.Wear(Extras.Outfits[1]); CloudSave.Touch(); PlayerPrefs.Save(); break;
                    case "earn": Save.Coins += 25; break;
                    case "noads": Paid.OwnNoAds(); break;
                    case "buy1": case "buy2": Purchases.Arrived(new[] { "maeda_coins_" + step[3] }, "trial-" + step, () => { closed++; Debug.Log($"TRIAL closed {step} after {Time.realtimeSinceStartup - t:0.0} s"); }); Say("paid " + step); break;
                    case "wait": yield return new WaitForSecondsRealtime(12f); break;
                    case "coins": yield return new WaitForSecondsRealtime(3f); ShowCoins(BackHome); yield return new WaitForSecondsRealtime(2f); break;
                    case "settings": yield return new WaitForSecondsRealtime(3f); ShowSettings(); yield return new WaitForSecondsRealtime(2f); break;
                    case "home": yield return new WaitForSecondsRealtime(3f); break;
                }
                yield return null;
            }
            Say("end " + what);
        }
    }
}
