using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class TutorialSpotlightManager : MonoBehaviour
{
    public static TutorialSpotlightManager main;

    public enum TutorialStep
    {
        None,
        PlaceUnit,
        WaitForWave2,
        ExplainSpecialTile,
        ExplainSellUnit,
        WaitForDraft,
        ExplainDraftCards,
        Completed
    }

    [Header("Canvas & Spotlight (4 Panel Gelap)")]
    public Canvas mainCanvas;
    public GameObject spotlightRoot;
    public RectTransform dimTop;
    public RectTransform dimBottom;
    public RectTransform dimLeft;
    public RectTransform dimRight;
    [Range(0.005f, 0.05f)] public float spotlightPadding = 0.015f;
    public float spotlightLerpSpeed = 12f;

    [Header("Karakter Kanan (Gaya PvZ)")]
    public GameObject characterPanel;
    public RectTransform characterPortrait;
    public TextMeshProUGUI dialogueText;
    [Tooltip("Opsional: otomatis dicari di dalam CharacterPanel agar klik Skip tidak dianggap lanjut.")]
    public RectTransform skipButtonRect;
    [Tooltip("Jarak dari tepi atas layar saat CharacterPanel otomatis menghindar ke Kanan Atas.")]
    public float topDodgeMarginY = 30f;
    [Tooltip("Jeda singkat (detik) sebelum input klik/tombol bisa melanjutkannya.")]
    public float inputUnlockDelay = 0.35f;

    [Header("UI yang Disembunyikan Saat Tutorial Muncul")]
    public GameObject[] uiToHideDuringOverlay;

    [Header("Kursor Animasi Berulang")]
    public RectTransform ghostCursor;
    public Image ghostCursorImage;
    public float dragMoveDuration = 1.15f;

    [Header("Target Petak Unit Wave 1 (Opsional)")]
    [Tooltip("Tarik 1 petak rumput yang bagus di dekat jalan. Jika kosong, akan otomatis dicari.")]
    public Transform targetUnitTile;
    public Vector2 worldTileHighlightSize = new Vector2(1.25f, 1.25f);

    private const string PREF_TUTORIAL_DONE = "TutorialCompleted_PvZ";
    private TutorialStep currentStep = TutorialStep.None;
    private bool isPendingStart = false;
    private float inputUnlockTime = 0f;

    // Area lubang spotlight dalam koordinat layar ternormalisasi (0..1)
    private Vector4 currentHole = new Vector4(0f, 0f, 1f, 1f);
    private Vector4 targetHole = new Vector4(0f, 0f, 1f, 1f);

    // Posisi bawaan CharacterPanel untuk fitur auto-hindar
    private RectTransform characterPanelRect;
    private Vector2 defaultPanelAnchorMin;
    private Vector2 defaultPanelAnchorMax;
    private Vector2 defaultPanelPivot;
    private Vector2 defaultPanelAnchoredPos;
    private Vector4 defaultPanelBounds;
    private bool hasCapturedPanelDefault = false;

    // Proteksi agar klik penutup tutorial tidak tidak sengaja memilih Kartu Draft
    private CanvasGroup lockedDraftCanvasGroup;
    private bool prevDraftBlocksRaycasts = true;

    private GameObject firstPlacedUnit;
    private Transform activeSpecialTileTarget;
    private RectTransform activeDraftContainer;
    private Coroutine cursorCoroutine;
    private Coroutine bounceCoroutine;
    private Vector3 portraitDefaultScale = Vector3.one;

    public bool IsTutorialActive => isPendingStart || (currentStep != TutorialStep.None && currentStep != TutorialStep.Completed);
    public bool IsWaitingForWave1Start => isPendingStart || currentStep == TutorialStep.PlaceUnit;
    public bool IsWaitingForWave2Tutorial => currentStep == TutorialStep.ExplainSpecialTile || currentStep == TutorialStep.ExplainSellUnit;
    public bool IsOverlayVisible => spotlightRoot != null && spotlightRoot.activeSelf;

    private void Awake()
    {
        main = this;
        isPendingStart = PlayerPrefs.GetInt(PREF_TUTORIAL_DONE, 0) == 0;

        if (characterPortrait != null)
            portraitDefaultScale = characterPortrait.localScale;

        if (characterPanel != null)
        {
            characterPanelRect = characterPanel.GetComponent<RectTransform>();
            if (characterPanelRect != null)
            {
                defaultPanelAnchorMin = characterPanelRect.anchorMin;
                defaultPanelAnchorMax = characterPanelRect.anchorMax;
                defaultPanelPivot = characterPanelRect.pivot;
                defaultPanelAnchoredPos = characterPanelRect.anchoredPosition;
            }

            // Cari SkipButton otomatis jika belum diisi di Inspector
            if (skipButtonRect == null)
            {
                Button[] buttons = characterPanel.GetComponentsInChildren<Button>(true);
                foreach (Button btn in buttons)
                {
                    if (btn.name.ToLower().Contains("skip"))
                    {
                        skipButtonRect = btn.GetComponent<RectTransform>();
                        break;
                    }
                }
            }
        }
    }

    private void Start()
    {
        if (PlayerPrefs.GetInt(PREF_TUTORIAL_DONE, 0) == 1)
        {
            CompleteTutorial(false);
            return;
        }

        if (mainCanvas == null) mainCanvas = GetComponentInParent<Canvas>();
        StartCoroutine(BeginWave1TutorialRoutine());
    }

    private void OnDestroy()
    {
        RestoreDraftCardsNow();
    }

    private IEnumerator BeginWave1TutorialRoutine()
    {
        yield return null;
        Canvas.ForceUpdateCanvases();

        CaptureDefaultPanelBounds();

        if (targetUnitTile == null && BuildManager.main != null)
        {
            targetUnitTile = FindFallbackGrassTile();
        }

        SetStep(TutorialStep.PlaceUnit);
    }

    private void CaptureDefaultPanelBounds()
    {
        if (characterPanelRect == null) return;
        ResetCharacterPanelToDefault();
        defaultPanelBounds = GetUINormalizedBounds(characterPanelRect, 0.03f);
        hasCapturedPanelDefault = true;
    }

    private void Update()
    {
        if (!IsTutorialActive || spotlightRoot == null || !spotlightRoot.activeSelf) return;

        // Cek input lanjut ("tekan tombol apa saja / klik") untuk langkah penjelasan
        if (currentStep == TutorialStep.ExplainSpecialTile && IsContinueInputPressed(true))
        {
            AdvanceExplanationStep();
            return;
        }
        else if (currentStep == TutorialStep.ExplainSellUnit && IsContinueInputPressed(false))
        {
            AdvanceExplanationStep();
            return;
        }
        else if (currentStep == TutorialStep.ExplainDraftCards && IsContinueInputPressed(true))
        {
            AdvanceExplanationStep();
            return;
        }

        UpdateTargetHoleForCurrentStep();

        currentHole = Vector4.Lerp(currentHole, targetHole, Time.unscaledDeltaTime * spotlightLerpSpeed);
        ApplyHoleToDimPanels(currentHole);
    }

    private bool IsContinueInputPressed(bool allowRightClick)
    {
        if (Time.unscaledTime < inputUnlockTime) return false;
        if (!Input.anyKeyDown) return false;

        // Abaikan Escape supaya tidak bentrok dengan menu Pause
        if (Input.GetKeyDown(KeyCode.Escape)) return false;

        // Saat tutorial Jual Unit, klik kanan dibiarkan untuk mekanik tahan jual
        if (!allowRightClick && Input.GetMouseButtonDown(1)) return false;

        // Jika pemain menekan SkipButton, biarkan SkipTutorial() yang berjalan
        if (Input.GetMouseButtonDown(0) && IsPointerOverSkipButton()) return false;

        return true;
    }

    private bool IsPointerOverSkipButton()
    {
        if (skipButtonRect == null || !skipButtonRect.gameObject.activeInHierarchy) return false;
        Camera cam = (mainCanvas != null && mainCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
            ? mainCanvas.worldCamera
            : null;
        return RectTransformUtility.RectangleContainsScreenPoint(skipButtonRect, Input.mousePosition, cam);
    }

    private void SetStep(TutorialStep newStep)
    {
        bool wasHidden = !IsOverlayVisible;
        isPendingStart = false;
        currentStep = newStep;
        inputUnlockTime = Time.unscaledTime + inputUnlockDelay;
        StopCursorAnimation();

        switch (currentStep)
        {
            case TutorialStep.PlaceUnit:
                ShowOverlay(true);
                SetDialogue("Hei! Musuh datang.\nTarik kartu Unit Tempur ke petak rumput!");
                StartDragCursorLoop();
                break;

            case TutorialStep.WaitForWave2:
            case TutorialStep.WaitForDraft:
                ShowOverlay(false);
                ResetCharacterPanelToDefault();
                break;

            case TutorialStep.ExplainSpecialTile:
                ShowOverlay(true);
                SetDialogue("Lihat petak bercahaya itu!\nUnit di atasnya dapat Bonus Stat!\n<size=78%><color=#5C4033>(Klik tombol apa saja untuk lanjut)</color></size>");
                if (activeSpecialTileTarget != null)
                    StartTapCursorOnWorld(activeSpecialTileTarget);
                break;

            case TutorialStep.ExplainSellUnit:
                ShowOverlay(true);
                SetDialogue("Butuh koin atau mau pindah?\nTahan Klik Kanan di unit untuk Jual (+50% Gold)!\n<size=78%><color=#5C4033>(tekan tombol lain untuk lanjut)</color></size>");
                if (firstPlacedUnit != null)
                    StartHoldCursorOnWorld(firstPlacedUnit.transform);
                break;

            case TutorialStep.ExplainDraftCards:
                ShowOverlay(true);
                LockDraftCards(activeDraftContainer);
                SetDialogue("Wave 3 lewat! Pilih 1 Kartu Buff\npermanen ini untuk memperkuat timmu!\n<size=78%><color=#5C4033>(Klik tombol apa saja untuk memilih)</color></size>");
                if (activeDraftContainer != null)
                    StartSweepCursorOnUI(activeDraftContainer);
                break;

            case TutorialStep.Completed:
                ShowOverlay(false);
                ResetCharacterPanelToDefault();
                UnlockDraftCardsDelayed();
                break;
        }

        UpdateTargetHoleForCurrentStep();

        if (IsOverlayVisible)
        {
            if (currentStep == TutorialStep.ExplainSpecialTile || currentStep == TutorialStep.ExplainSellUnit)
                AdjustCharacterPanelToAvoidHole(targetHole);
            else
                ResetCharacterPanelToDefault();

            if (wasHidden)
            {
                currentHole = targetHole;
                ApplyHoleToDimPanels(currentHole);
            }
        }
    }

    private void AdvanceExplanationStep()
    {
        if (currentStep == TutorialStep.ExplainSpecialTile)
        {
            TryStartSellTutorial();
        }
        else if (currentStep == TutorialStep.ExplainSellUnit)
        {
            SetStep(TutorialStep.WaitForDraft);
        }
        else if (currentStep == TutorialStep.ExplainDraftCards)
        {
            // Tutup tutorial dulu supaya semua kartu Draft terlihat penuh & siap dipilih
            CompleteTutorial(true);
        }
    }

    private void UpdateTargetHoleForCurrentStep()
    {
        switch (currentStep)
        {
            case TutorialStep.PlaceUnit:
                bool isHoldingTower = BuildManager.main != null && BuildManager.main.IsBuilding();
                if (isHoldingTower && targetUnitTile != null)
                {
                    targetHole = GetWorldNormalizedBounds(targetUnitTile.position, worldTileHighlightSize);
                }
                else
                {
                    RectTransform firstCardRect = GetFirstHandCardRect();
                    if (firstCardRect != null)
                        targetHole = GetUINormalizedBounds(firstCardRect);
                    else if (targetUnitTile != null)
                        targetHole = GetWorldNormalizedBounds(targetUnitTile.position, worldTileHighlightSize);
                }
                break;

            case TutorialStep.ExplainSpecialTile:
                if (activeSpecialTileTarget != null)
                    targetHole = GetWorldNormalizedBounds(activeSpecialTileTarget.position, worldTileHighlightSize);
                break;

            case TutorialStep.ExplainSellUnit:
                if (firstPlacedUnit != null)
                    targetHole = GetWorldNormalizedBounds(firstPlacedUnit.transform.position, worldTileHighlightSize);
                break;

            case TutorialStep.ExplainDraftCards:
                if (activeDraftContainer != null)
                    targetHole = GetUINormalizedBounds(activeDraftContainer);
                break;
        }
    }

    // --- PEMANGGILAN DARI SKRIP GAME LAIN ---

    public void NotifyUnitPlaced(GameObject placedUnit, bool placedOnSpecialTile)
    {
        if (firstPlacedUnit == null && placedUnit != null)
            firstPlacedUnit = placedUnit;

        if (currentStep == TutorialStep.PlaceUnit)
        {
            SetStep(TutorialStep.WaitForWave2);
        }
    }

    public void NotifyWave2Started()
    {
        if (currentStep != TutorialStep.WaitForWave2) return;

        activeSpecialTileTarget = FindActiveSpecialTile();
        if (activeSpecialTileTarget != null)
        {
            SetStep(TutorialStep.ExplainSpecialTile);
        }
        else
        {
            TryStartSellTutorial();
        }
    }

    // Tetap dipertahankan agar aman jika masih ada tombol yang terhubung
    public void OnClickNextStep()
    {
        AdvanceExplanationStep();
    }

    public void NotifyUnitSold()
    {
        if (currentStep == TutorialStep.ExplainSellUnit)
        {
            SetStep(TutorialStep.WaitForDraft);
        }
    }

    public void NotifyFirstDraftOpened(RectTransform draftCardsContainer)
    {
        if (!IsTutorialActive || currentStep == TutorialStep.Completed) return;

        activeDraftContainer = draftCardsContainer;
        SetStep(TutorialStep.ExplainDraftCards);
    }

    public void NotifyFirstDraftPicked()
    {
        if (currentStep == TutorialStep.ExplainDraftCards)
        {
            CompleteTutorial(true);
        }
    }

    public void SkipTutorial()
    {
        CompleteTutorial(true);
    }

    private void TryStartSellTutorial()
    {
        if (firstPlacedUnit == null)
        {
            SellableTower anyTower = FindFirstObjectByType<SellableTower>();
            if (anyTower != null) firstPlacedUnit = anyTower.gameObject;
        }

        if (firstPlacedUnit != null)
            SetStep(TutorialStep.ExplainSellUnit);
        else
            SetStep(TutorialStep.WaitForDraft);
    }

    private void CompleteTutorial(bool saveProgress)
    {
        isPendingStart = false;
        StopCursorAnimation();
        currentStep = TutorialStep.Completed;
        ShowOverlay(false);
        ResetCharacterPanelToDefault();
        UnlockDraftCardsDelayed();

        if (saveProgress)
        {
            PlayerPrefs.SetInt(PREF_TUTORIAL_DONE, 1);
            PlayerPrefs.Save();
        }
    }

    // --- PROTEKSI KLIK KARTU DRAFT ---

    private void LockDraftCards(RectTransform container)
    {
        if (container == null) return;
        lockedDraftCanvasGroup = container.GetComponent<CanvasGroup>();
        if (lockedDraftCanvasGroup == null)
            lockedDraftCanvasGroup = container.gameObject.AddComponent<CanvasGroup>();

        prevDraftBlocksRaycasts = lockedDraftCanvasGroup.blocksRaycasts;
        lockedDraftCanvasGroup.blocksRaycasts = false;
    }

    private void UnlockDraftCardsDelayed()
    {
        if (lockedDraftCanvasGroup == null) return;
        if (gameObject.activeInHierarchy)
            StartCoroutine(UnlockDraftCardsNextFrame());
        else
            RestoreDraftCardsNow();
    }

    private IEnumerator UnlockDraftCardsNextFrame()
    {
        // Tunggu 1 frame agar klik penutup tutorial tidak memicu klik kartu di bawahnya
        yield return null;
        RestoreDraftCardsNow();
    }

    private void RestoreDraftCardsNow()
    {
        if (lockedDraftCanvasGroup != null)
        {
            lockedDraftCanvasGroup.blocksRaycasts = prevDraftBlocksRaycasts;
            lockedDraftCanvasGroup = null;
        }
    }

    // --- VISUAL: SPOTLIGHT, AUTO-HINDAR & KARAKTER ---

    private void ShowOverlay(bool active)
    {
        if (spotlightRoot != null) spotlightRoot.SetActive(active);
        if (characterPanel != null) characterPanel.SetActive(active);
        if (!active && ghostCursor != null) ghostCursor.gameObject.SetActive(false);

        if (uiToHideDuringOverlay != null)
        {
            foreach (GameObject uiObj in uiToHideDuringOverlay)
            {
                if (uiObj != null) uiObj.SetActive(!active);
            }
        }
    }

    private void AdjustCharacterPanelToAvoidHole(Vector4 hole)
    {
        if (characterPanelRect == null || !hasCapturedPanelDefault) return;

        Rect holeRect = Rect.MinMaxRect(hole.x, hole.y, hole.z, hole.w);
        Rect panelRect = Rect.MinMaxRect(defaultPanelBounds.x, defaultPanelBounds.y, defaultPanelBounds.z, defaultPanelBounds.w);

        if (holeRect.Overlaps(panelRect))
        {
            characterPanelRect.anchorMin = new Vector2(1f, 1f);
            characterPanelRect.anchorMax = new Vector2(1f, 1f);
            characterPanelRect.pivot = new Vector2(1f, 1f);
            characterPanelRect.anchoredPosition = new Vector2(defaultPanelAnchoredPos.x, -Mathf.Abs(topDodgeMarginY));
        }
        else
        {
            ResetCharacterPanelToDefault();
        }
    }

    private void ResetCharacterPanelToDefault()
    {
        if (characterPanelRect == null) return;
        characterPanelRect.anchorMin = defaultPanelAnchorMin;
        characterPanelRect.anchorMax = defaultPanelAnchorMax;
        characterPanelRect.pivot = defaultPanelPivot;
        characterPanelRect.anchoredPosition = defaultPanelAnchoredPos;
    }

    private void SetDialogue(string message)
    {
        if (dialogueText != null) dialogueText.text = message;

        if (characterPortrait != null && gameObject.activeInHierarchy)
        {
            if (bounceCoroutine != null) StopCoroutine(bounceCoroutine);
            bounceCoroutine = StartCoroutine(CharacterTalkBounceRoutine());
        }
    }

    private IEnumerator CharacterTalkBounceRoutine()
    {
        float duration = 0.28f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Sin((elapsed / duration) * Mathf.PI);
            characterPortrait.localScale = portraitDefaultScale * (1f + 0.08f * t);
            yield return null;
        }
        characterPortrait.localScale = portraitDefaultScale;
    }

    private void ApplyHoleToDimPanels(Vector4 hole)
    {
        float xMin = Mathf.Clamp01(hole.x);
        float yMin = Mathf.Clamp01(hole.y);
        float xMax = Mathf.Clamp01(hole.z);
        float yMax = Mathf.Clamp01(hole.w);

        SetPanelAnchors(dimTop,    new Vector2(0f, yMax),   new Vector2(1f, 1f));
        SetPanelAnchors(dimBottom, new Vector2(0f, 0f),     new Vector2(1f, yMin));
        SetPanelAnchors(dimLeft,   new Vector2(0f, yMin),   new Vector2(xMin, yMax));
        SetPanelAnchors(dimRight,  new Vector2(xMax, yMin), new Vector2(1f, yMax));
    }

    private void SetPanelAnchors(RectTransform panel, Vector2 min, Vector2 max)
    {
        if (panel == null) return;
        panel.anchorMin = min;
        panel.anchorMax = max;
        panel.offsetMin = Vector2.zero;
        panel.offsetMax = Vector2.zero;
    }

    // --- VISUAL: KURSOR ANIMASI BERULANG ---

    private void StopCursorAnimation()
    {
        if (cursorCoroutine != null)
        {
            StopCoroutine(cursorCoroutine);
            cursorCoroutine = null;
        }
        if (ghostCursor != null)
        {
            ghostCursor.gameObject.SetActive(false);
            ghostCursor.localScale = Vector3.one;
        }
    }

    private void StartDragCursorLoop()
    {
        if (ghostCursor == null) return;
        ghostCursor.gameObject.SetActive(true);
        cursorCoroutine = StartCoroutine(DragCursorRoutine());
    }

    private IEnumerator DragCursorRoutine()
    {
        while (currentStep == TutorialStep.PlaceUnit)
        {
            RectTransform cardRect = GetFirstHandCardRect();
            if (cardRect == null || targetUnitTile == null)
            {
                yield return null;
                continue;
            }

            Vector2 startNorm = GetUICenterNormalized(cardRect);
            Vector2 endNorm = GetWorldCenterNormalized(targetUnitTile.position);

            SetCursorNormalizedPos(startNorm);
            SetCursorAlpha(1f);
            ghostCursor.localScale = Vector3.one;
            yield return WaitUnscaled(0.25f);

            ghostCursor.localScale = Vector3.one * 0.82f;
            yield return WaitUnscaled(0.15f);

            float elapsed = 0f;
            while (elapsed < dragMoveDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / dragMoveDuration);
                SetCursorNormalizedPos(Vector2.Lerp(startNorm, endNorm, t));
                yield return null;
            }

            ghostCursor.localScale = Vector3.one;
            yield return WaitUnscaled(0.3f);

            float fadeTime = 0.25f;
            elapsed = 0f;
            while (elapsed < fadeTime)
            {
                elapsed += Time.unscaledDeltaTime;
                SetCursorAlpha(1f - (elapsed / fadeTime));
                yield return null;
            }

            yield return WaitUnscaled(0.25f);
        }
    }

    private void StartTapCursorOnWorld(Transform worldTarget)
    {
        if (ghostCursor == null || worldTarget == null) return;
        ghostCursor.gameObject.SetActive(true);
        cursorCoroutine = StartCoroutine(TapCursorRoutine(() =>
            worldTarget != null ? GetWorldCenterNormalized(worldTarget.position) : new Vector2(0.5f, 0.5f)));
    }

    private void StartHoldCursorOnWorld(Transform worldTarget)
    {
        if (ghostCursor == null || worldTarget == null) return;
        ghostCursor.gameObject.SetActive(true);
        cursorCoroutine = StartCoroutine(HoldCursorRoutine(() =>
            worldTarget != null ? GetWorldCenterNormalized(worldTarget.position) : new Vector2(0.5f, 0.5f)));
    }

    private IEnumerator TapCursorRoutine(System.Func<Vector2> getPos)
    {
        SetCursorAlpha(1f);
        while (true)
        {
            SetCursorNormalizedPos(getPos());
            ghostCursor.localScale = Vector3.one;
            yield return WaitUnscaled(0.35f);

            ghostCursor.localScale = Vector3.one * 0.78f;
            yield return WaitUnscaled(0.18f);

            ghostCursor.localScale = Vector3.one * 1.05f;
            yield return WaitUnscaled(0.15f);
        }
    }

    private IEnumerator HoldCursorRoutine(System.Func<Vector2> getPos)
    {
        SetCursorAlpha(1f);
        while (true)
        {
            SetCursorNormalizedPos(getPos());
            ghostCursor.localScale = Vector3.one;
            yield return WaitUnscaled(0.35f);

            ghostCursor.localScale = Vector3.one * 0.75f;
            yield return WaitUnscaled(0.6f);

            ghostCursor.localScale = Vector3.one * 1.05f;
            yield return WaitUnscaled(0.2f);
        }
    }

    private void StartSweepCursorOnUI(RectTransform container)
    {
        if (ghostCursor == null || container == null) return;
        ghostCursor.gameObject.SetActive(true);
        cursorCoroutine = StartCoroutine(SweepCursorRoutine(container));
    }

    private IEnumerator SweepCursorRoutine(RectTransform container)
    {
        SetCursorAlpha(1f);
        while (container != null)
        {
            Vector4 bounds = GetUINormalizedBounds(container);
            Vector2 leftPoint = new Vector2(Mathf.Lerp(bounds.x, bounds.z, 0.2f), (bounds.y + bounds.w) * 0.5f);
            Vector2 rightPoint = new Vector2(Mathf.Lerp(bounds.x, bounds.z, 0.8f), (bounds.y + bounds.w) * 0.5f);

            float elapsed = 0f;
            float dur = 1.1f;
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.PingPong(elapsed / (dur * 0.5f), 1f));
                SetCursorNormalizedPos(Vector2.Lerp(leftPoint, rightPoint, t));
                yield return null;
            }
        }
    }

    private void SetCursorNormalizedPos(Vector2 normPos)
    {
        if (ghostCursor == null) return;
        ghostCursor.anchorMin = normPos;
        ghostCursor.anchorMax = normPos;
        ghostCursor.anchoredPosition = Vector2.zero;
    }

    private void SetCursorAlpha(float alpha)
    {
        if (ghostCursorImage == null) return;
        Color c = ghostCursorImage.color;
        c.a = alpha;
        ghostCursorImage.color = c;
    }

    private IEnumerator WaitUnscaled(float seconds)
    {
        float elapsed = 0f;
        while (elapsed < seconds)
        {
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
    }

    // --- HELPER KOORDINAT & PENCARIAN TARGET ---

    private RectTransform GetFirstHandCardRect()
    {
        if (BalatroDeckManager.main == null || BalatroDeckManager.main.spawnedCards == null) return null;

        foreach (BalatroCard card in BalatroDeckManager.main.spawnedCards)
        {
            if (card != null)
                return card.GetComponent<RectTransform>();
        }
        return null;
    }

    private Transform FindFallbackGrassTile()
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(Vector2.zero, 20f, BuildManager.main.normalLapakLayer);
        Transform best = null;
        float bestDist = float.MaxValue;
        foreach (Collider2D hit in hits)
        {
            float d = hit.transform.position.sqrMagnitude;
            if (d < bestDist)
            {
                bestDist = d;
                best = hit.transform;
            }
        }
        return best;
    }

    private Transform FindActiveSpecialTile()
    {
        SpecialTile[] tiles = FindObjectsByType<SpecialTile>(FindObjectsSortMode.None);
        Transform fallbackTile = null;
        Rect panelRect = Rect.MinMaxRect(defaultPanelBounds.x, defaultPanelBounds.y, defaultPanelBounds.z, defaultPanelBounds.w);

        foreach (SpecialTile tile in tiles)
        {
            if (tile == null || tile.bonusType == TileBonusType.Normal) continue;

            if (fallbackTile == null) fallbackTile = tile.transform;

            if (hasCapturedPanelDefault)
            {
                Vector4 tileBounds = GetWorldNormalizedBounds(tile.transform.position, worldTileHighlightSize);
                Rect tileRect = Rect.MinMaxRect(tileBounds.x, tileBounds.y, tileBounds.z, tileBounds.w);
                if (!tileRect.Overlaps(panelRect))
                    return tile.transform;
            }
            else
            {
                return tile.transform;
            }
        }

        return fallbackTile;
    }

    private Vector4 GetUINormalizedBounds(RectTransform rect, float customPadding = -1f)
    {
        float pad = customPadding >= 0f ? customPadding : spotlightPadding;
        Vector3[] corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        Camera cam = (mainCanvas != null && mainCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
            ? mainCanvas.worldCamera
            : null;

        float minX = 1f, minY = 1f, maxX = 0f, maxY = 0f;
        for (int i = 0; i < 4; i++)
        {
            Vector2 sp = RectTransformUtility.WorldToScreenPoint(cam, corners[i]);
            float nx = sp.x / Screen.width;
            float ny = sp.y / Screen.height;
            minX = Mathf.Min(minX, nx);
            minY = Mathf.Min(minY, ny);
            maxX = Mathf.Max(maxX, nx);
            maxY = Mathf.Max(maxY, ny);
        }

        return new Vector4(
            Mathf.Clamp01(minX - pad),
            Mathf.Clamp01(minY - pad),
            Mathf.Clamp01(maxX + pad),
            Mathf.Clamp01(maxY + pad)
        );
    }

    private Vector2 GetUICenterNormalized(RectTransform rect)
    {
        Vector4 b = GetUINormalizedBounds(rect);
        return new Vector2((b.x + b.z) * 0.5f, (b.y + b.w) * 0.5f);
    }

    private Vector4 GetWorldNormalizedBounds(Vector3 worldPos, Vector2 worldSize)
    {
        if (Camera.main == null) return new Vector4(0.4f, 0.4f, 0.6f, 0.6f);

        Vector3 bl = Camera.main.WorldToViewportPoint(worldPos - new Vector3(worldSize.x * 0.5f, worldSize.y * 0.5f, 0f));
        Vector3 tr = Camera.main.WorldToViewportPoint(worldPos + new Vector3(worldSize.x * 0.5f, worldSize.y * 0.5f, 0f));

        return new Vector4(
            Mathf.Clamp01(bl.x - spotlightPadding),
            Mathf.Clamp01(bl.y - spotlightPadding),
            Mathf.Clamp01(tr.x + spotlightPadding),
            Mathf.Clamp01(tr.y + spotlightPadding)
        );
    }

    private Vector2 GetWorldCenterNormalized(Vector3 worldPos)
    {
        if (Camera.main == null) return new Vector2(0.5f, 0.5f);
        Vector3 vp = Camera.main.WorldToViewportPoint(worldPos);
        return new Vector2(Mathf.Clamp01(vp.x), Mathf.Clamp01(vp.y));
    }

    [ContextMenu("Reset Tutorial Progress")]
    public void ResetTutorialProgress()
    {
        PlayerPrefs.DeleteKey(PREF_TUTORIAL_DONE);
        PlayerPrefs.Save();
        Debug.Log("Progress Tutorial di-reset!");
    }
}