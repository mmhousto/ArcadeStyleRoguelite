using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>The full-screen card TestAdsBackend shows. Runs on unscaled time so pauses don't stop it.</summary>
    public class TestAdOverlay : MonoBehaviour
    {
        private Action<bool> done;
        private float remaining;
        private TextMeshProUGUI countdownTxt;
        private Button closeButton;
        private bool finished;

        public static void Show(string title, bool canSkip, float seconds, Action<bool> done)
        {
            Canvas canvas = UIFactory.CreateCanvas("Test Ad", 500);
            UIFactory.EnsureEventSystem();
            DontDestroyOnLoad(canvas.gameObject);
            TestAdOverlay overlay = canvas.gameObject.AddComponent<TestAdOverlay>();
            overlay.done = done;
            overlay.remaining = seconds;
            overlay.Build(canvas.transform, title, canSkip);
        }

        private void Build(Transform canvas, string title, bool canSkip)
        {
            Image backdrop = UIFactory.CreateImage(canvas, null, new Color(0.02f, 0.02f, 0.05f, 0.97f), true);
            UIFactory.Stretch(backdrop.rectTransform);

            TextMeshProUGUI titleTxt = UIFactory.CreateText(canvas, title, 90, UITheme.Magenta, TextAnchor.MiddleCenter);
            UIFactory.Place(titleTxt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(1600f, 120f));

            countdownTxt = UIFactory.CreateText(canvas, "", 50, UITheme.White, TextAnchor.MiddleCenter, false);
            UIFactory.Place(countdownTxt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1200f, 80f));

            closeButton = UIFactory.CreateButton(canvas, "CLOSE", UITheme.Cyan, () => Finish(true), 40);
            UIFactory.Place((RectTransform)closeButton.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(canSkip ? 220f : 0f, -160f), new Vector2(380f, 100f));
            closeButton.gameObject.SetActive(false);

            if (canSkip)
            {
                Button skip = UIFactory.CreateButton(canvas, "SKIP", UITheme.White, () => Finish(false), 40);
                UIFactory.Place((RectTransform)skip.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-220f, -160f), new Vector2(380f, 100f));
            }
        }

        private void Update()
        {
            if (finished) return;

            remaining -= Time.unscaledDeltaTime;
            countdownTxt.text = remaining > 0f ? "Reward in " + Mathf.CeilToInt(remaining) : "Thanks for watching";
            if (remaining <= 0f && !closeButton.gameObject.activeSelf)
            {
                closeButton.gameObject.SetActive(true);
                UIFactory.Select(closeButton);
            }
        }

        private void Finish(bool watched)
        {
            if (finished) return;
            finished = true;
            Destroy(this.gameObject);
            done?.Invoke(watched);
        }
    }

}
