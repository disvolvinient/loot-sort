using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace LootSort
{
    public sealed partial class Shop
    {
        [Header("Stage retry")]
        public Button retryButton, retryYes, retryNo;
        public GameObject retryPopup;
        public TMP_Text retryQuestion, retryNote;
        Image dropPreview;

        void InitializeRetry()
        {
            retryButton.onClick.AddListener(() =>
            {
                if (finished || held || unlockPopup.activeSelf || titleScreen.activeSelf) return;
                retryPopup.transform.SetAsLastSibling();
                retryPopup.SetActive(true);
            });
            retryNo.onClick.AddListener(() => retryPopup.SetActive(false));
            retryYes.onClick.AddListener(() =>
            {
                if (!retryPopup.activeSelf || finished || held) return;
                retryPopup.SetActive(false);
                Select(null);
                Highlight(null);
                int gained = stageGain;
                decimal lockedPrice = PriceMultiplier;
                stageStartGold = earnings;
                SaveProgress();
                ClearBoard();
                Begin();
                stageGain = gained;
                PriceMultiplier = lockedPrice;
                RefreshLevels();
            });
        }

        void RefreshRetryLabels()
        {
            string Label(TextKey key) => UiText.Table.Get(key, language.Japanese);
            retryButton.GetComponentInChildren<TMP_Text>(true).text = Label(TextKey.Retry);
            retryQuestion.text = Label(TextKey.RetryAsk);
            retryNote.text = Label(TextKey.RetryKeep);
            retryYes.GetComponentInChildren<TMP_Text>(true).text = Label(TextKey.Retry);
            retryNo.GetComponentInChildren<TMP_Text>(true).text = Label(TextKey.Cancel);
        }

        void ShowPreview(SlotView destination)
        {
            if (!dropPreview)
            {
                dropPreview = new GameObject("Landing preview", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                dropPreview.raycastTarget = false;
                dropPreview.preserveAspect = true;
                dropPreview.color = new Color(.8f, 1, .92f, .46f);
            }
            var rect = dropPreview.rectTransform;
            var target = destination.content.icon.rectTransform;
            if (rect.parent != target)
            {
                rect.SetParent(target, false);
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
            }
            dropPreview.sprite = held.content.item.icon;
            dropPreview.enabled = true;
        }
    }
}
