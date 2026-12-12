using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace LootSort
{
    public sealed class Shop : MonoBehaviour
    {
        public StageTable table;
        [Min(1)] public int stageNumber = 1;
        public GridLayoutGroup shelfArea;
        public GridLayoutGroup counter;
        public GameObject shelfPrefab;
        public SlotView slotPrefab;
        public Hud hud;
        public Button result;
        public StockOffer offer;
        public Button startButton;
        public GameObject titleScreen;
        public GameObject clearPopup;
        public GameObject gameOverPopup;
        Inventory inventory;
        LootItem offered, guaranteed;
        int round;
        bool finished;
        readonly List<SlotView> slots = new();
        int capacity;
        int earnings;
        public Color selectedColor = new Color32(192, 121, 41, 255);
        SlotView selected;
        Color originalColor;
        int stageStartGold;
        bool cleared;
        public Color dropColor = new Color32(118, 164, 85, 255);
        [Min(0)] public float returnSeconds = 0.15f;
        SlotView held, hover;
        int pointer;
        Color hoverColor;
        Vector3 restPosition;
        bool returning;

        void Start()
        {
            inventory = new Inventory(table);
            round = stageNumber;
            offer.stock.onClick.AddListener(() => ResolveOffer(true));
            offer.skip.onClick.AddListener(() => ResolveOffer(false));
            clearPopup.GetComponentInChildren<Button>(true).onClick.AddListener(Continue);
            gameOverPopup.GetComponentInChildren<Button>(true).onClick.AddListener(Continue);
            startButton.onClick.AddListener(StartGame);
            hud.gameObject.SetActive(false);
        }

        void StartGame()
        {
            if (!startButton.gameObject.activeInHierarchy) return;
            titleScreen.SetActive(false);
            hud.gameObject.SetActive(true);
            Begin();
        }

        void ResolveOffer(bool buy)
        {
            if (!finished || !offered) return;
            if (buy)
            {
                earnings -= offered.stockCost;
                inventory.Stock(offered);
                guaranteed = offered;
                stageNumber++;
            }
            else
            {
                if (!offer.skip.gameObject.activeSelf) return;
                int max = Mathf.Max(offer.minimumWait, offer.maximumWait);
                inventory.Skip(offered, round + Random.Range(offer.minimumWait, max + 1));
            }
            offered = null;
            Continue();
        }

        void Continue()
        {
            if (!finished || offered) return;
            if (cleared)
            {
                round++;
                if (inventory.Complete && !guaranteed) stageNumber++;
            }
            else earnings = stageStartGold;
            foreach (Transform shelf in shelfArea.transform) Destroy(shelf.gameObject);
            foreach (Transform cell in counter.transform) Destroy(cell.gameObject);
            slots.Clear();
            Begin();
        }

        void Begin()
        {
            finished = false;
            offer.gameObject.SetActive(false);
            stageStartGold = earnings;
            clearPopup.SetActive(false);
            gameOverPopup.SetActive(false);
            var stage = table.Get(stageNumber);
            var board = BoardGenerator.Deal(table, stageNumber, inventory.Owned, guaranteed);
            for (int i = 0; i < stage.shelves; i++)
            {
                var shelf = Instantiate(shelfPrefab, shelfArea.transform);
                slots.AddRange(shelf.GetComponentsInChildren<SlotView>());
            }
            capacity = slots.Count;
            for (int i = 0; i < stage.counter; i++)
                slots.Add(Instantiate(slotPrefab, counter.transform));

            GetComponent<ShopLanguage>().SetRound(round);
            hud.gold.text = earnings.ToString();
            for (int i = 0; i < slots.Count; i++)
            {
                slots[i].content.Show(board[i]);
                slots[i].shop = this;
            }
            CheckEnd();
        }

        internal void Tap(SlotView target)
        {
            if (held || finished) return;
            if (target.content.item)
            {
                Select(target == selected ? null : target);
                return;
            }
            if (selected) Move(selected, target);
        }

        void Move(SlotView source, SlotView target)
        {
            Select(null);
            target.content.Show(source.content.item);
            source.content.Show(null);
            if (target.transform.parent != counter.transform)
                SellIfMatched(target.transform);
            CheckEnd();
        }

        internal void PickUp(SlotView source, PointerEventData e)
        {
            if (held || finished) return;
            held = source;
            pointer = e.pointerId;
            var visual = held.content.transform;
            restPosition = visual.localPosition;
            // The item graphics ignore raycasts, so the slot below remains hittable.
            visual.SetParent(transform, true);
            visual.SetAsLastSibling();
            Follow(e);
        }

        void Follow(PointerEventData e)
        {
            if (RectTransformUtility.ScreenPointToWorldPointInRectangle(
                (RectTransform)transform, e.position, e.pressEventCamera, out var point))
                held.content.transform.position = point;
        }

        bool Owns(SlotView source, PointerEventData e) =>
            !returning && held == source && pointer == e.pointerId &&
            e.button == PointerEventData.InputButton.Left;

        SlotView EmptyUnder(PointerEventData e)
        {
            var hit = e.pointerCurrentRaycast.gameObject;
            var slot = hit ? hit.GetComponentInParent<SlotView>() : null;
            return slot && slot.shop == this && !slot.content.item ? slot : null;
        }

        void Highlight(SlotView next)
        {
            if (hover == next) return;
            if (hover) hover.background.color = hoverColor;
            hover = next;
            if (!hover) return;
            hoverColor = hover.background.color;
            hover.background.color = dropColor;
        }

        internal void Drag(SlotView source, PointerEventData e)
        {
            if (!Owns(source, e)) return;
            Select(null);
            Follow(e);
            Highlight(EmptyUnder(e));
        }

        internal void Release(SlotView source, PointerEventData e)
        {
            if (!Owns(source, e)) return;
            Highlight(null);
            if (!e.dragging)
            {
                Restore();
                return;
            }
            var target = EmptyUnder(e);
            if (target)
            {
                Restore();
                Move(source, target);
            }
            else StartCoroutine(ReturnHome());
        }

        System.Collections.IEnumerator ReturnHome()
        {
            returning = true;
            var visual = held.content.transform;
            var start = visual.position;
            for (float t = 0; t < returnSeconds; t += Time.unscaledDeltaTime)
            {
                visual.position = Vector3.Lerp(start, held.transform.TransformPoint(restPosition),
                    Mathf.SmoothStep(0, 1, t / returnSeconds));
                yield return null;
            }
            Restore();
        }

        void Restore()
        {
            var visual = held.content.transform;
            visual.SetParent(held.transform, true);
            visual.localPosition = restPosition;
            held = null;
            returning = false;
        }

        void OnDisable()
        {
            StopAllCoroutines();
            Highlight(null);
            if (held) Restore();
        }

        void CheckEnd()
        {
            // Completed triples have already been sold before checking capacity.
            cleared = slots.TrueForAll(s => !s.content.item);
            if (!cleared)
                for (int i = 0; i < capacity; i++)
                    if (!slots[i].content.item) return;

            finished = true;
            if (cleared)
            {
                guaranteed = null;
                offered = inventory.Offer(round, earnings);
                if (offered)
                {
                    offer.Show(offered);
                    return;
                }
            }
            (cleared ? clearPopup : gameOverPopup).SetActive(true);
        }

        void SellIfMatched(Transform destination)
        {
            var shelf = destination.parent.GetComponentsInChildren<SlotView>();
            var item = shelf[0].content.item;
            if (!item) return;
            foreach (var cell in shelf)
                if (cell.content.item != item) return;

            foreach (var cell in shelf)
                cell.content.Show(null);
            earnings += item.sellPrice;
            hud.gold.text = earnings.ToString();
        }

        void Select(SlotView next)
        {
            if (selected) selected.background.color = originalColor;
            selected = next;
            if (!selected) return;
            originalColor = selected.background.color;
            selected.background.color = selectedColor;
        }
    }
}
