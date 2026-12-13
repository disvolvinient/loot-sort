using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace LootSort
{
    public sealed partial class Shop : MonoBehaviour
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
        int earnings;
        public Color selectedColor = new Color32(192, 121, 41, 255);
        SlotView selected;
        Color originalColor;
        int stageStartGold;
        bool cleared;
        public Color dropColor = new Color32(118, 164, 85, 255);
        [Min(0)] public float returnSeconds = 0.15f;
        SlotView held;
        Coroutine tapSlide;
        ShelfTarget hover;
        int pointer;
        ShopFeedback feedback;
        ShopSounds sounds;
        ShopHaptics haptics;
        ShopLanguage language;
        LanguageOverride lastLanguage;
        bool pendingClear;
        [Min(0)] public float hitPaddingDp = 5f;
        Canvas rootCanvas;
        float appliedPadding = -1;

        void Awake()
        {
            rootCanvas = GetComponentInParent<Canvas>().rootCanvas;
            language = GetComponent<ShopLanguage>();
            var saved = ShopProgress.Load(table, out inventory, out guaranteed);
            if (saved != null)
            {
                stageNumber = saved.stage;
                earnings = saved.money;
                pendingClear = saved.pendingClear;
                language.languageOverride = saved.language;
            }
            round = saved?.round ?? stageNumber;
            stageStartGold = earnings;
            lastLanguage = language.languageOverride;
            language.SetRound(round);
            LoadRent(saved);
            LoadLevels(saved);
        }

        void Update()
        {
            if (lastLanguage != language.languageOverride) SaveProgress();
            if (!titleScreen.activeSelf)
            {
                RefreshEconomy();
                UpdateChallenges();
                UpdateLevels();
            }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (debugOverlay && debugOverlay.activeSelf) UpdateDebugLabels();
#endif
        }

        void SaveProgress()
        {
            lastLanguage = language.languageOverride;
            // Keep the latest checkpoint until a clear or a confirmed mid-stage restart.
            new ShopProgress
            {
                firstRentPaid = firstRentPaid,
                nextRent = nextRent,
                clearedStages = clearedStages,
                clearedSales = clearedSales,
                settled = settled,
                paidRent = paidRent,
                levelPending = levelPending || showingLevel,
                renovation = renovation,
                unlocks = PendingItemNames(),
                stagesUntilRent = stagesUntilRent,
                money = pendingClear ? earnings : stageStartGold,
                cumulativeSales = cumulativeSales,
                shopLevel = shopLevel,
                highestTier = EarnedTier,
                stageGain = pendingClear ? stageGain : 0,
                stage = stageNumber,
                round = round,
                pendingClear = pendingClear,
                language = lastLanguage
            }.Save(inventory, guaranteed);
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public void ResetSave()
        {
            ShopProgress.Reset();
            hasBegun = false;
            if (!Application.IsPlaying(gameObject)) return;
            Highlight(null);
            if (held) Restore();
            Select(null);
            ClearBoard();
            inventory = new Inventory(table);
            offered = guaranteed = null;
            finished = cleared = pendingClear = false;
            stageNumber = round = 1;
            earnings = stageStartGold = 0;
            language.languageOverride = lastLanguage = LanguageOverride.Auto;
            language.SetRound(round);
            offer.gameObject.SetActive(false);
            clearPopup.SetActive(false);
            gameOverPopup.SetActive(false);
            hud.gameObject.SetActive(false);
            titleScreen.SetActive(true);
            demandItem = null;
            rentFailed = false;
            LoadRent(null);
            retryPopup.SetActive(false);
            ResetChallenges();
            ResetLevels();
        }
#endif

        void Start()
        {
            feedback = GetComponent<ShopFeedback>();
            sounds = GetComponent<ShopSounds>();
            haptics = GetComponent<ShopHaptics>();
            offer.stock.onClick.AddListener(() => ResolveOffer(true));
            offer.skip.onClick.AddListener(() => ResolveOffer(false));
            clearPopup.GetComponentInChildren<Button>(true).onClick.AddListener(AcknowledgeClear);
            gameOverPopup.GetComponentInChildren<Button>(true).onClick.AddListener(Continue);
            startButton.onClick.AddListener(StartGame);
            hud.InitializeEconomy(this);
            unlockAccept.onClick.AddListener(AcceptUnlock);
            InitializeRetry();
            hud.gameObject.SetActive(false);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (Debug.isDebugBuild) InstallDebugMenu();
#endif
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
            if (!finished || !offered || !paidStockOffers) return;
            if (buy)
            {
                earnings -= offered.stockCost;
                inventory.Stock(offered);
                sounds.Play(ShopSounds.Cue.Stock);
                haptics.Play(ShopHaptics.Pattern.Medium);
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
                if (paidStockOffers)
                {
                    if (inventory.Complete && !guaranteed) stageNumber++;
                }
                else stageNumber++;
            }
            else earnings = stageStartGold;
            pendingClear = settled = false;
            paidRent = 0;
            stageStartGold = earnings;
            SaveProgress();
            ClearBoard();
            Begin();
        }

        void ClearBoard()
        {
            HideGuide();
            foreach (Transform shelf in shelfArea.transform) Destroy(shelf.gameObject);
            foreach (Transform cell in counter.transform) Destroy(cell.gameObject);
            slots.Clear();
            appliedPadding = -1;
        }

        void Begin()
        {
            finished = false;
            retryButton.gameObject.SetActive(true);
            offer.gameObject.SetActive(false);
            stageStartGold = earnings;
            clearPopup.SetActive(false);
            gameOverPopup.SetActive(false);
            var stage = table.Get(stageNumber);
            int budget = CounterBudget(stage.counter, shopLevel);
            var board = pendingClear ? null : BoardGenerator.Deal(table, stageNumber, inventory.Owned, guaranteed,
                deadlineEnabled ? budget : 0);
            if (!pendingClear) stageGain = 0;
            BeginEconomy(board);
            BeginChallenges(stage, board != null, budget);
            BeginLevels();
            for (int i = 0; i < stage.shelves; i++)
            {
                var shelf = Instantiate(shelfPrefab, shelfArea.transform);
                var cells = shelf.GetComponentsInChildren<SlotView>();
                shelf.AddComponent<ShelfTarget>().Initialize(this, cells);
                slots.AddRange(cells);
            }
            for (int i = 0; i < stage.counter; i++)
                slots.Add(Instantiate(slotPrefab, counter.transform));

            GetComponent<ShopLanguage>().SetRound(round);
            hud.SetMoney(earnings, !hasBegun);
            hasBegun = true;
            for (int i = 0; i < slots.Count; i++)
            {
                slots[i].Deal(board?.front[i], board != null && i < board.back.Length ? board.back[i] : null);
                slots[i].shop = this;
            }
            CheckEnd();
            if (!finished) BeginGuide();
        }

        void LateUpdate()
        {
            UpdateGuide();
            if (slots.Count == 0) return;
            float dpi = UnityEngine.Device.Screen.dpi;
            float padding = hitPaddingDp * (dpi > 0 ? dpi / 160f : 1f) / rootCanvas.scaleFactor;
            if (Mathf.Approximately(appliedPadding, padding)) return;
            appliedPadding = padding;
            foreach (var cell in slots)
                cell.background.raycastPadding = Vector4.one * -padding;
        }

        internal SlotView NearestSlot(Vector2 point, Camera camera)
        {
            SlotView nearest = null;
            float best = float.PositiveInfinity;
            foreach (var cell in slots)
            {
                var rect = cell.background.rectTransform;
                if (!RectTransformUtility.RectangleContainsScreenPoint(rect, point, camera,
                    cell.background.raycastPadding)) continue;
                var center = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center));
                float distance = (point - center).sqrMagnitude;
                if (distance >= best) continue;
                best = distance;
                nearest = cell;
            }
            return nearest;
        }

        internal void Tap(SlotView target, PointerEventData pointer)
        {
            if (held || finished) return;
            if (selected && selected != target && target.transform.parent.TryGetComponent<ShelfTarget>(out var shelf))
            {
                TapShelf(shelf, pointer);
                return;
            }
            if (target.content.item) Select(target == selected ? null : target);
        }

        internal void TapShelf(ShelfTarget shelf, PointerEventData pointer)
        {
            if (held || finished || !selected) return;
            var target = shelf.NearestEmpty(pointer);
            if (IsEmptyShelfSlot(target)) tapSlide = StartCoroutine(Slide(selected, target));
        }

        System.Collections.IEnumerator Slide(SlotView source, SlotView target)
        {
            // Either shelf can sell or reveal a new layer, so reserve the board until landing.
            Select(null);
            held = source;
            var visual = source.content.transform;
            source.content.motion.Lift(1.07f, 0);
            visual.SetParent(transform, true);
            var from = visual.position;
            var lift = source.transform.TransformVector(Vector3.up * ((RectTransform)source.transform).rect.height * .12f);
            const float seconds = .18f;
            float start = Time.unscaledTime;
            while (true)
            {
                yield return null;
                float t = (Time.unscaledTime - start) / seconds;
                if (t >= 1) break;
                float ease = 1 - (1 - t) * (1 - t);
                visual.position = Vector3.Lerp(from, target.content.transform.position, ease)
                    + lift * Mathf.Sin(Mathf.PI * t);
            }

            tapSlide = null;
            Restore();
            Move(source, target);
        }

        bool IsEmptyShelfSlot(SlotView slot) =>
            slot && slot.shop == this && !slot.content.item &&
            slot.transform.IsChildOf(shelfArea.transform);

        void Move(SlotView source, SlotView target)
        {
            if (!IsEmptyShelfSlot(target)) return;
            Select(null);
            target.content.Show(source.content.item);
            source.content.Show(null);
            target.content.motion.Land();
            sounds.Play(ShopSounds.Cue.Drop);
            CountMove();
            bool sold = ResolveShelf(target.transform.parent);
            if (source.transform.parent != target.transform.parent && source.transform.IsChildOf(shelfArea.transform))
                sold |= ResolveShelf(source.transform.parent);
            // A matching placement gets one distinct sale pattern, including simultaneous chains.
            GuideMove(sold, source.transform.parent == counter.transform);
            if (sold) haptics.SaleShake();
            haptics.Play(sold ? ShopHaptics.Pattern.Sale : ShopHaptics.Pattern.Placement);
            CheckEnd();
        }

        internal void PickUp(SlotView source, PointerEventData e)
        {
            if (held || finished) return;
            held = source;
            sounds.Play(ShopSounds.Cue.Pick);
            pointer = e.pointerId;
            var visual = held.content.transform;
            held.content.motion.Lift(feedback.liftScale, feedback.dragAngle);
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
            tapSlide == null && held == source && pointer == e.pointerId &&
            e.button == PointerEventData.InputButton.Left;

        SlotView EmptyUnder(PointerEventData e)
        {
            var hit = e.pointerCurrentRaycast.gameObject;
            var shelf = hit ? hit.GetComponentInParent<ShelfTarget>() : null;
            return shelf ? shelf.NearestEmpty(e) : null;
        }

        void Highlight(ShelfTarget next)
        {
            if (!next && dropPreview) dropPreview.enabled = false;
            if (hover == next) return;
            if (hover) hover.Highlight(false);
            hover = next;
            if (hover) hover.Highlight(true);
        }

        internal void Drag(SlotView source, PointerEventData e)
        {
            if (!Owns(source, e)) return;
            Select(null);
            Follow(e);
            held.content.motion.Lean(e.delta.x / Mathf.Max(.001f, Time.unscaledDeltaTime));
            var target = EmptyUnder(e);
            Highlight(target ? target.transform.parent.GetComponent<ShelfTarget>() : null);
            if (target) ShowPreview(target);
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
            else
            {
                var from = source.content.transform.position;
                sounds.Play(ShopSounds.Cue.Invalid);
                Restore();
                source.content.motion.Return(from, returnSeconds);
            }
        }

        void Restore()
        {
            if (tapSlide != null)
            {
                StopCoroutine(tapSlide);
                tapSlide = null;
            }
            var visual = held.content.transform;
            visual.SetParent(held.transform, true);
            held.content.motion.ResetPose();
            held = null;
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
            cleared = slots.TrueForAll(s => !s.content.item && !s.Behind);
            if (!cleared && !deadlineFailed && slots.Exists(IsEmptyShelfSlot)) return;

            FinishBoard();
        }

        void FinishBoard()
        {
            HideGuide();
            finished = true;
            retryButton.gameObject.SetActive(false);
            sounds.Play(cleared ? ShopSounds.Cue.Clear : ShopSounds.Cue.GameOver);
            haptics.Play(cleared ? ShopHaptics.Pattern.Medium : ShopHaptics.Pattern.Double);
            if (cleared)
            {
                feedback.ClearBurst();
                pendingClear = true;
                GrantMilestones();
                guaranteed = paidStockOffers ? null : unlockedThisStage;
                SaveProgress();
                RefreshLevels();
                clearPopup.SetActive(true);
            }
            else
            {
                DiscardCelebrations();
                pendingClear = settled = false;
                SaveProgress();
                gameOverPopup.SetActive(true);
            }
        }

        void ShowClearChoice()
        {
            offered = paidStockOffers ? inventory.Offer(round, earnings) : null;
            clearPopup.SetActive(false);
            if (!offered)
            {
                offer.gameObject.SetActive(false);
                Continue();
                return;
            }
            offer.Show(offered);
            sounds.Play(ShopSounds.Cue.Offer);
            feedback.RevealOffer();
        }

        bool ResolveShelf(Transform row)
        {
            bool sold = false;
            var shelf = row.GetComponentsInChildren<SlotView>();
            bool chained = false;
            if (System.Array.TrueForAll(shelf, cell => !cell.content.item) &&
                System.Array.Exists(shelf, cell => cell.Behind))
            {
                foreach (var cell in shelf) cell.AdvanceLayer();
                chained = true;
            }
            while (shelf[0].content.item)
            {
                var item = shelf[0].content.item;
                foreach (var cell in shelf)
                    if (cell.content.item != item) return sold;
                int payout = WithCombo(SalePrice(item));
                feedback.Sale(shelf, item, payout, comboCount, language.Japanese, chained);
                sounds.Play(ShopSounds.Cue.Sale);
                sold = true;
                foreach (var cell in shelf) cell.AdvanceLayer();
                chained = true;
                earnings += payout;
                EarnSales(payout);
                hud.SetMoney(earnings);
            }
            return sold;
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
