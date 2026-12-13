using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Com.MMsGamingCo.Ricomet
{

    /// <summary>
    /// Confirms and runs "Delete my data" from Settings: the cloud save, the cloud account and
    /// the saves on this device. When it's done the game goes back to a fresh main menu.
    /// </summary>
    public class DeleteDataDialog : MonoBehaviour
    {
        #region Fields/Variables

        private const string ConfirmText =
            "This permanently deletes your progress, Shards, Prisms, unlocks and records, on this device and in the cloud, " +
            "along with your cloud player ID. It can't be undone.\n\n" +
            "One-time purchases like Remove Ads come back with Restore Purchases in the Store. Shards and Prisms you bought don't.";

        private Action onCancel;
        private TextMeshProUGUI bodyTxt;
        private Button deleteButton;
        private Button cancelButton;
        private Button doneButton;
        private bool working;

        #endregion

        #region Public Methods

        /// <summary>Builds the dialog under a canvas. Starts hidden; call Show().</summary>
        public static DeleteDataDialog Create(Transform canvas, Action onCancel)
        {
            RectTransform root = UIFactory.CreateRect("Delete Data", canvas);
            UIFactory.Stretch(root);
            UIFactory.CreateBackdrop(root);
            root.gameObject.SetActive(false);

            DeleteDataDialog dialog = root.gameObject.AddComponent<DeleteDataDialog>();
            dialog.onCancel = onCancel;
            dialog.Build(root);
            return dialog;
        }

        public void Show()
        {
            gameObject.SetActive(true);
            SetState(ConfirmText, UITheme.White, true, false);
            // Start on Cancel so a stray press can't delete anything.
            UIFactory.Select(cancelButton);
        }

        #endregion

        #region Private Methods

        private void Build(RectTransform root)
        {
            Image frame = UIFactory.CreatePanel(root, UITheme.Orange, UITheme.PanelFill, true);
            UIFactory.Place(frame.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1240f, 760f));

            TextMeshProUGUI title = UIFactory.CreateText(frame.transform, "DELETE MY DATA", 60, UITheme.Orange, TextAnchor.MiddleCenter);
            UIFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(1100f, 80f));

            bodyTxt = UIFactory.CreateText(frame.transform, ConfirmText, 32, UITheme.White, TextAnchor.UpperLeft, false, false);
            UIFactory.Place(bodyTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -130f), new Vector2(1100f, 420f));
            UIFactory.FitText(bodyTxt, 24f);

            deleteButton = UIFactory.CreateButton(frame.transform, "Delete", UITheme.Orange, Delete, 38);
            UIFactory.Place((RectTransform)deleteButton.transform, new Vector2(0.5f, 0f), new Vector2(1f, 0f), new Vector2(-15f, 40f), new Vector2(440f, 100f));
            cancelButton = UIFactory.CreateButton(frame.transform, "Cancel", UITheme.White, Cancel, 38);
            UIFactory.Place((RectTransform)cancelButton.transform, new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(15f, 40f), new Vector2(440f, 100f));
            doneButton = UIFactory.CreateButton(frame.transform, "OK", UITheme.Cyan, Finish, 38);
            UIFactory.Place((RectTransform)doneButton.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(440f, 100f));
        }

        private void SetState(string message, Color color, bool confirming, bool done)
        {
            bodyTxt.text = message;
            UIFactory.SetTextColor(bodyTxt, color);
            deleteButton.gameObject.SetActive(confirming);
            cancelButton.gameObject.SetActive(confirming);
            doneButton.gameObject.SetActive(done);
        }

        private async void Delete()
        {
            if (working) return;

            working = true;
            SetState("Deleting your data...", UITheme.White, false, false);
            string error = await ProfileService.DeleteAllData();
            working = false;
            if (this == null) return;

            if (error != null)
            {
                SetState(error, UITheme.Orange, true, false);
                UIFactory.Select(cancelButton);
                return;
            }

            SetState("Your data has been deleted. Ricomet will start fresh.", UITheme.Cyan, false, true);
            UIFactory.Select(doneButton);
        }

        private void Cancel()
        {
            if (working) return;
            gameObject.SetActive(false);
            onCancel?.Invoke();
        }

        private void Finish()
        {
            // Reload the menu (leaving a paused run too) so nothing shows the old profile.
            if (PauseMenu.Instance != null) PauseMenu.Instance.Close();
            GameFlow.ToMainMenu();
        }

        private void Update()
        {
            if (!working && cancelButton.gameObject.activeSelf && GameInput.BackPressed()) Cancel();
        }

        #endregion
    }

}
