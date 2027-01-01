using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine.EventSystems;
using Spine.Unity;

public class UIManager : MonoBehaviour
{
    private const double BigWinMultiplier = 5d;
    private const double UltraBigWinMultiplier = 10d;

    [Header("References")]
    [SerializeField] private GameManager gameManager;
    [SerializeField] private PopupManager popupManager;
    [SerializeField] private JSFunctCalls jsFunctCalls;

    [Header("Loading & Intro")]
    [SerializeField] private GameObject gameScreen;



    [Header("Bet Controls")]
    [SerializeField] private TMP_Text betAmountText;
    [SerializeField] private Button betPlusButton;
    [SerializeField] private Button betMinusButton;
    [Header("Bet Controls - Portrait")]
    [SerializeField] private TMP_Text betAmountTextPortrait;
    [SerializeField] private Button betPlusButtonPortrait;
    [SerializeField] private Button betMinusButtonPortrait;

    [Header("Balance & Win")]
    [SerializeField] private TMP_Text balanceText;
    [SerializeField] private TMP_Text winAmountText;
    [SerializeField] private GameObject winTextObject;
    [SerializeField] private GameObject goodLuckObject;
    [Header("Balance & Win - Portrait")]
    [SerializeField] private TMP_Text balanceTextPortrait;
    [SerializeField] private TMP_Text winAmountTextPortrait;
    [SerializeField] private GameObject winTextObjectPortrait;
    [SerializeField] private GameObject goodLuckObjectPortrait;

    [Header("Pom Pom Celebration (free spins)")]
    [SerializeField] private GameObject pomPomCelebration;
    [SerializeField] private SpineAnimController pomPomCelebrationController;
    [SerializeField] private SkeletonDataAsset pomPomCelebrationAsset;
    [Tooltip("Clip name by multiplier. Index = multiplier.")]
    [SerializeField] private string[] pomPomCelebrationClips = { "", "X1", "X2", "X3", "X4", "X5" };
    [Tooltip("Clip that holds the number on screen after the opening clip. Index = multiplier.")]
    [SerializeField] private string[] pomPomCelebrationLoopClips = { "", "loop_x1", "loop_x2", "loop_x3", "loop_x4", "loop_x5" };
    [SerializeField] private string pomPomCelebrationGenericClip = "";
    [SerializeField] private TMP_Text pomPomCelebrationText;
    [Tooltip("Total time on screen: the opening clip at normal speed, then the loop clip.")]
    [SerializeField, Min(0.5f)] private float pomPomCelebrationDuration = 2.8f;


    [Header("Bonus Wheel")]
    [SerializeField] private GameObject wheelScreen;
    [SerializeField] private Button wheelSpinButton;
    [SerializeField] private Button wheelSpinButton2;
    [SerializeField] private Transform wheelTitleTransform;
    [SerializeField] private List<Transform> wheelTitleObjects = new List<Transform>();
    [SerializeField] private CanvasGroup transitionBackFilm;
    [SerializeField] private StarFountain wheelCoinFountain;
    [SerializeField] private Transform wheelAnticlockwiseRotatingObject;
    [SerializeField] private float wheelRotationDuration = 8f;
    private Tween wheelAnticlockwiseRotationTween;
    private List<Tween> wheelTitleTweens = new List<Tween>();
    private Dictionary<Transform, Vector3> wheelTitleInitialScales = new Dictionary<Transform, Vector3>();
    [Header("Bonus Wheel - Portrait")]
    [SerializeField] private Button wheelSpinButtonPortrait;
    [SerializeField] private Button wheelSpinButtonPortrait2;
    [SerializeField] private Transform wheelTitleTransformPortrait;
    
    [Header("Universal Win Popup")]
    [SerializeField] private GameObject universalWinPopup;
    [SerializeField] private RectTransform universalWinPopupRect;
    [SerializeField] private SkeletonGraphic winTierAnimationGraphic;
    [SerializeField] private SkeletonDataAsset bigWinSkeletonDataAsset;
    [SerializeField] private SkeletonDataAsset ultraBigWinSkeletonDataAsset;
    [SerializeField] private GameObject uwpCongratulationsTitle;

    [Header("Universal Win Popup - Banners")]
    [SerializeField] private Image uwpBannerImage;        // the child Image on Congratulations
    [SerializeField] private Sprite bigWinBannerSprite;   // Bigwin
    [SerializeField] private Sprite freeSpinBannerSprite; // your free spin banner
    [SerializeField] private Sprite freeSpinCompleteBannerSprite;  // free spin complete banner
    [SerializeField] private GameObject uwpYouWonSubtitle;
    [SerializeField] private TMP_Text uwpWinAmountText;
    [SerializeField] private GameObject uwpConfettiFx;
    [SerializeField] private TMP_Text uwpFreeSpinCountText;
    [SerializeField] private GameObject uwpFreeSpinObject;
    [SerializeField] private Button uwpTakeButton;
    [Header("Universal Win Popup - Portrait")]
    [SerializeField] private Button uwpTakeButtonPortrait;
    [Header("Universal Win Popup - Star Particle Burst")]
    [SerializeField] private StarFountain starFountain;

    [Header("Spin Button")]
    [SerializeField] private Button spinButton;
    [SerializeField] private Button stopButton;
    [Header("Spin Button - Portrait")]
    [SerializeField] private Button spinButtonPortrait;
    [SerializeField] private Button stopButtonPortrait;

    [Header("Auto Play Stop Control")]
    [SerializeField] private Button autoSpinStopButton;
    [SerializeField] private TMP_Text autoSpinRemainingText;
    [Header("Auto Play Stop Control - Portrait")]
    [SerializeField] private Button autoSpinStopButtonPortrait;
    [SerializeField] private TMP_Text autoSpinRemainingTextPortrait;

    [Header("Auto Play Panel")]
    [SerializeField] private GameObject autoPlayPanel;
    [SerializeField] private RectTransform autoPlayPanelRect;
    [SerializeField] private Button autoPlayCloseButton;
    [Header("Auto Play Selection Buttons")]
    [SerializeField] private Button autoPlay10Button;
    [SerializeField] private Button autoPlay50Button;
    [SerializeField] private Button autoPlay100Button;
    [SerializeField] private Button autoPlay200Button;
    [SerializeField] private Button autoPlay500Button;
    [SerializeField] private Button autoPlayInfiniteButton;

    [Header("Auto Play Panel - Portrait")]
    [SerializeField] private GameObject autoPlayPanelPortrait;
    [SerializeField] private RectTransform autoPlayPanelRectPortrait;
    [SerializeField] private Button autoPlayCloseButtonPortrait;
    [SerializeField] private Button autoPlay10ButtonPortrait;
    [SerializeField] private Button autoPlay50ButtonPortrait;
    [SerializeField] private Button autoPlay100ButtonPortrait;
    [SerializeField] private Button autoPlay200ButtonPortrait;
    [SerializeField] private Button autoPlay500ButtonPortrait;
    [SerializeField] private Button autoPlayInfiniteButtonPortrait;

    [Header("Settings Panel")]
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private RectTransform settingsPanelRect;
    [SerializeField] private Button settingsOpenButton;
    [SerializeField] private Button settingsCloseButton;
    [SerializeField] private Button settingsBgCloseButton;
    [SerializeField] private Button gameQuitButton;
    [Header("Settings Panel - Portrait")]
    [SerializeField] private GameObject settingsPanelPortrait;
    [SerializeField] private RectTransform settingsPanelRectPortrait;
    [SerializeField] private Button settingsOpenButtonPortrait;
    [SerializeField] private Button settingsCloseButtonPortrait;
    [SerializeField] private Button settingsBgCloseButtonPortrait;
    [SerializeField] private Button gameQuitButtonPortrait;

    [Header("Speed Buttons (Three-Layer Toggle)")]
    [SerializeField] private Button normalSpeedButton;
    [SerializeField] private Button turboSpeedButton;
    [SerializeField] private Button quickSpeedButton;
    [Header("Speed Buttons - Portrait")]
    [SerializeField] private Button normalSpeedButtonPortrait;
    [SerializeField] private Button turboSpeedButtonPortrait;
    [SerializeField] private Button quickSpeedButtonPortrait;

    [Header("Sound Panel")]
    [SerializeField] private GameObject soundPanel;
    [SerializeField] private RectTransform soundPanelRect;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private Button soundPanelCloseButton;
    [SerializeField] private Button soundPanelOpenButton;
    [SerializeField] private Button soundPanelOpenButtonPortrait;

    [Header("Game Rules Panel")]
    [SerializeField] private GameObject gameRulesPanel;
    [SerializeField] private RectTransform gameRulesPanelRect;
    [SerializeField] private Button gameRulesOpenButton;
    [SerializeField] private Button gameRulesBackButton;
    [Header("Game Rules Panel - Portrait")]
    [SerializeField] private Button gameRulesOpenButtonPortrait;

    [Header("Guide Panel")]
    [SerializeField] private GameObject guidePanel;
    [SerializeField] private RectTransform guidePanelRect;
    [SerializeField] private Button guideOpenButton;
    [SerializeField] private Button guideBackButton;
    [Header("Guide Panel - Portrait")]
    [SerializeField] private Button guideOpenButtonPortrait;

    [Header("Game Rules Dynamic Texts")]
    [SerializeField] private TMP_Text totalLineCountText;
    [SerializeField] private TMP_Text totalLineCountTextPortrait;

    // Where each server-driven text sits inside the info page, and the symbol it shows.
    private const string InfoPageContentPath = "InfoPage/InfoPage/Viewport/Content/";
    private static readonly Dictionary<string, int> InfoPagePayoutTexts = new Dictionary<string, int>
    {
        { "WorldCup/Text (TMP) (1)", 1 },                       // World Cup
        { "IconMultiPlayer/MIDDLE/Text (TMP) (2)", 2 },         // BallWing
        { "IconMultiPlayer/MIDDLE/Text (TMP) (3)", 3 },         // Medal
        { "IconMultiPlayer/MIDDLE/Text (TMP) (4)", 4 },         // Shirt
        { "IconMultiPlayer/MIDDLE/Text (TMP) (5)", 5 },         // Whistle
        { "IconMultiPlayer/MIDDLE/Text (TMP) (6)", 6 },         // Shoes
        { "IconMultiPlayer/LowSymbol/Text (TMP) (7)", 7 },      // A
        { "IconMultiPlayer/LowSymbol/Text (TMP) (8)", 8 },      // K
        { "IconMultiPlayer/LowSymbol/Text (TMP) (9)", 9 },      // Q
        { "IconMultiPlayer/LowSymbol/Text (TMP) (10)", 10 },    // J
        { "IconMultiPlayer/LowSymbol/Text (TMP) (11)", 11 },    // 10
    };
    private const string InfoPageBallWildText = "IconMultiPlayer/BallWild/Text (TMP) (3)";
    private const string InfoPageTouchdownText = "Bonus Games/Text (TMP) (1)";
    private const string InfoPageScatterText = "Bonus Games/Text (TMP) (2)";
    private const string InfoPageLinesTitle = "TextObject (4)/Text (TMP)";
    private const string InfoPageLinesText = "TextObject (4)/Text (TMP) (1)";

    [Header("Free Games Feature Panel")]
    [SerializeField] private GameObject freeGamesFeaturePanel;
    [SerializeField] private GameObject freeGamesStartPanel;
    [SerializeField] private GameObject freeGamesMidPanel;
    [SerializeField] private GameObject gameLogo;
    [SerializeField] private GameObject freeGamesTouchdownFrame;
    [SerializeField] private GameObject freeGamesEndPanel;
    [SerializeField] private GameObject freeGamesBlackFilm;
    [SerializeField] private GameObject freeGamesBrokenGlass;
    [SerializeField] private GameObject landscapeGreyFilm;
    [SerializeField] private GameObject portraitGreyFilm;
    [SerializeField] private Button freeGamesStartButtonLandscape;
    [SerializeField] private Button freeGamesStartButtonPortrait;
    [SerializeField] private Button freeGamesTakeButtonLandscape;
    [SerializeField] private Button freeGamesTakeButtonPortrait;
    [SerializeField] private TMP_Text freeGamesRemainingSpriteText;
    [SerializeField] private TMP_Text freeGamesGameWinSpriteText;
    [SerializeField] private TMP_Text freeGamesFeatureWinSpriteText;
    [SerializeField] private TMP_Text freeGamesTotalWinSpriteText;
    [SerializeField] private float freeGamesAmountCountDuration = 2f;
    [SerializeField] private float freeGamesStartDisplayDuration = 5f;
    [SerializeField, Min(0f)] private float freeGamesPanelFadeDuration = 0.5f;
    [SerializeField, Min(0f)] private float freeGamesMidPanelFadeDuration = 1f;
    [Tooltip("After TAKE: seconds to fade the free games out, and again to fade the normal game in.")]
    [SerializeField, Min(0f)] private float freeGamesExitFadeDuration = 0.5f;
    private CanvasGroup freeGamesPanelCanvasGroup;
    private Tween freeGamesPanelFadeTween;
    private CanvasGroup freeGamesMidPanelCanvasGroup;
    private Tween freeGamesMidPanelFadeTween;
    private CanvasGroup freeGamesTouchdownFrameCanvasGroup;
    private Tween freeGamesTouchdownFrameFadeTween;

    [Header("Ping Display")]
    [SerializeField] private TMP_Text pingText;
    [SerializeField] private TMP_Text pingTextPortrait;

    [Header("Platform Jackpot")]
    [SerializeField] private TMP_Text grandJackpotText;
    [SerializeField] private TMP_Text majorJackpotText;
    [SerializeField] private TMP_Text minorJackpotText;
    [SerializeField] private TMP_Text miniJackpotText;

    [Header("Platform Jackpot - Portrait")]
    [SerializeField] private TMP_Text grandJackpotTextPortrait;
    [SerializeField] private TMP_Text majorJackpotTextPortrait;
    [SerializeField] private TMP_Text minorJackpotTextPortrait;
    [SerializeField] private TMP_Text miniJackpotTextPortrait;

    [Header("Platform Jackpot - Portrait Floating Icons")]
    [SerializeField] private RectTransform grandJackpotIconPortrait;
    [SerializeField] private RectTransform majorJackpotIconPortrait;
    [SerializeField] private RectTransform minorJackpotIconPortrait;
    [SerializeField] private RectTransform miniJackpotIconPortrait;

    private const float PortraitJackpotFloatDistance = 12f;
    private const float PortraitJackpotFloatDuration = 2f;
    private readonly List<Tween> portraitJackpotIconTweens = new List<Tween>();
    private readonly Dictionary<RectTransform, Vector2> portraitJackpotIconStartPositions =
        new Dictionary<RectTransform, Vector2>();

    [Header("Expand-Shrink Controls")]
    [SerializeField] private Button expandButton;
    [SerializeField] private Button shrinkButton;
    [Header("Expand-Shrink Controls - Portrait")]
    [SerializeField] private Button expandButtonPortrait;
    [SerializeField] private Button shrinkButtonPortrait;

    private bool isExpanded = false;
    private bool isSettingsPanelOpen = false;

    private Tween balanceTween;
    private Tween winTween;
    private double totalFreeSpinWin = 0;
    private int totalFreeSpinsAwarded = 0;

    private int initialFreeSpins = 0;

    private Tween freeGamesAmountTween;
    private Coroutine freeGamesStartAnnouncementCoroutine;
    private int pendingFreeSpins;
    private double freeGamesTriggerWin;
    private double freeGamesFeatureWin;
    private double freeGamesHeldBalance;
    private bool isFreeGamesFeatureActive;
    private bool isFreeGamesEndScreenActive;
    private bool isFreeGamesAmountAnimationComplete;
    private bool isFreeGamesRetriggerStart;
    private bool isFreeGamesAwaitingStartButton;
    private bool FreeSpinControlsLocked =>
        gameManager != null && gameManager.AreFreeSpinControlsLocked;

    // Optimistic balance: the locally-deducted balance shown while the spin is in flight
    private double optimisticBalance = 0;
    private bool hasOptimisticBalance = false;

    [Header("Rapid Stop Cooldown")]
    [Tooltip("Seconds the player must wait before pressing Stop again after an immediate stop.")]
    [SerializeField] private float rapidStopCooldown = 1f;
    private float lastRapidStopTime = -99f;

    private int currentRulesPage = 0;
    private bool isPageAnimating;
    [Header("UI State")]
    private double currentWinDisplayValue = 0;
    private int currentWinDecimalPlaces = 0;
    private bool isSpecialWinActive = false;
    private bool isWinTierOverlayActive;
    internal bool IsSpecialWinActive => isSpecialWinActive;
    public System.Action OnSpecialWinComplete;

    // Universal Win Popup state
    private System.Action universalWinPopupCallback;
    private Coroutine uwpAutoCloseCoroutine;
    private Tween uwpWinTween;
    private Coroutine winTierAnimationCoroutine;
    [SerializeField] private float uwpAutoCloseDelay = 5f;

    private void Awake()
    {
        if (jsFunctCalls != null)
        {
            jsFunctCalls.RegisterVisibilityListener(gameObject.name);
        }
    }



    public void OnFocusChanged(string value)
    {
        bool focused = value == "1";
        Debug.Log("UNITY FOCUS CHANGED: " + value + " (focused: " + focused + ")");
        AudioManager.Instance?.SetMuteAll(!focused);
        if (gameManager != null && gameManager.socketManager != null)
        {
            gameManager.socketManager.HandleFocusChange(focused);
        }
    }

    private void Start()
    {
        InitializeFreeGamesFeaturePanel();
        SetupButtons();
        SetupAutoPlayPanel();
        SetupSettingsPanel();
        SetupGameRulesPanel();
        SetupGuidePanel();

        InitializeExpandShrink();

        if (gameScreen) gameScreen.SetActive(true);
        InitializeUI();
        StartPortraitJackpotIconAnimations();
        StartCoroutine(WaitForInitialization());
        RegisterFullscreenListener();
    }

    private void OnEnable()
    {
        OrientationChange.OnOrientationChanged += HandleOrientationChangedForWheelButtons;
    }

    private void OnDisable()
    {
        OrientationChange.OnOrientationChanged -= HandleOrientationChangedForWheelButtons;
    }

    private void HandleOrientationChangedForWheelButtons(OrientationChange.OrientationMode mode, int width, int height)
    {
        UpdateNewWheelSpinButtonsVisibility();
        UpdateFreeGamesActionButtonsVisibility();

        if (isFreeGamesFeatureActive && freeGamesFeaturePanel != null)
        {
            bool startActive =
                freeGamesStartPanel != null && freeGamesStartPanel.activeSelf;

            SetFreeGamesPanelState(
                freeGamesFeaturePanel.activeSelf,
                startActive,
                freeGamesMidPanel != null && freeGamesMidPanel.activeSelf,
                freeGamesEndPanel != null && freeGamesEndPanel.activeSelf);
        }
    }

    private void UpdateNewWheelSpinButtonsVisibility()
    {
        if (wheelScreen == null || !wheelScreen.activeInHierarchy || wheelSpinTriggered) return;

        var oc = Object.FindFirstObjectByType<OrientationChange>();
        bool isPortraitMode = (oc != null && oc.CurrentMode == OrientationChange.OrientationMode.MobilePortrait);

        if (wheelSpinButton2) wheelSpinButton2.gameObject.SetActive(!isPortraitMode);
        if (wheelSpinButtonPortrait2) wheelSpinButtonPortrait2.gameObject.SetActive(isPortraitMode);
    }

    private bool IsPortraitMode()
    {
        var orientationController = Object.FindFirstObjectByType<OrientationChange>();
        return orientationController != null &&
            orientationController.CurrentMode == OrientationChange.OrientationMode.MobilePortrait;
    }

    private void UpdateFreeGamesActionButtonsVisibility()
    {
        if (!isFreeGamesFeatureActive) return;

        bool isPortraitMode = IsPortraitMode();
        bool showStart =
            !isFreeGamesEndScreenActive &&
            isFreeGamesAwaitingStartButton &&
            pendingFreeSpins > 0;
        bool showTake = isFreeGamesEndScreenActive;

        if (freeGamesStartButtonLandscape) freeGamesStartButtonLandscape.gameObject.SetActive(showStart && !isPortraitMode);
        if (freeGamesStartButtonPortrait) freeGamesStartButtonPortrait.gameObject.SetActive(showStart && isPortraitMode);
        SetButtonInteractable(freeGamesStartButtonLandscape, freeGamesStartButtonPortrait, showStart);

        if (freeGamesTakeButtonLandscape) freeGamesTakeButtonLandscape.gameObject.SetActive(showTake && !isPortraitMode);
        if (freeGamesTakeButtonPortrait) freeGamesTakeButtonPortrait.gameObject.SetActive(showTake && isPortraitMode);
        SetButtonInteractable(
            freeGamesTakeButtonLandscape,
            freeGamesTakeButtonPortrait,
            showTake && isFreeGamesAmountAnimationComplete);
    }

    private void InitializeUI()
    {
        if (soundPanel) soundPanel.SetActive(false);
        SetGameObjectActive(autoPlayPanel, autoPlayPanelPortrait, false);
        if (autoPlayPanelRect) autoPlayPanelRect.anchoredPosition = new Vector2(autoPlayPanelRect.anchoredPosition.x, -600f);
        if (autoPlayPanelRectPortrait) autoPlayPanelRectPortrait.anchoredPosition = new Vector2(autoPlayPanelRectPortrait.anchoredPosition.x, -600f);
        SetButtonActive(autoSpinStopButton, autoSpinStopButtonPortrait, false);

        SetSpinStopButtonStates(isSpinningState: false, isInteractable: true);
        UpdateSpeedButtonsVisibility(gameManager.currentSpinSpeed);

        isSettingsPanelOpen = false;
        SetGameObjectActive(settingsPanel, settingsPanelPortrait, false);
        if (gameRulesPanel) gameRulesPanel.SetActive(false);
        if (guidePanel) guidePanel.SetActive(false);
        if (uwpWinTween != null) { uwpWinTween.Kill(); uwpWinTween = null; }
        if (starFountain != null) starFountain.StopStarBurst();
        if (universalWinPopup) universalWinPopup.SetActive(false);

        SetFreeGamesPanelState(false, false, false, false);
        StopWheelBonusEffects();
        if (wheelScreen) wheelScreen.SetActive(false);
        SetButtonActive(wheelSpinButton, wheelSpinButtonPortrait, false);
        SetButtonActive(wheelSpinButton2, wheelSpinButtonPortrait2, false);
        if (transitionBackFilm) transitionBackFilm.gameObject.SetActive(false);
        UpdatePingDisplay("-- ms");
        HidePomPomCelebration();
    }

    private void StartPortraitJackpotIconAnimations()
    {
        StopPortraitJackpotIconAnimations(true);

        RectTransform[] jackpotIcons =
        {
            grandJackpotIconPortrait,
            majorJackpotIconPortrait,
            minorJackpotIconPortrait,
            miniJackpotIconPortrait
        };

        for (int i = 0; i < jackpotIcons.Length; i++)
        {
            RectTransform icon = jackpotIcons[i];
            if (icon == null || portraitJackpotIconStartPositions.ContainsKey(icon)) continue;

            Vector2 startPosition = icon.anchoredPosition;
            portraitJackpotIconStartPositions.Add(icon, startPosition);

            Tween floatTween = icon
                .DOAnchorPosY(startPosition.y + PortraitJackpotFloatDistance, PortraitJackpotFloatDuration)
                .SetEase(Ease.InOutSine)
                .SetDelay(i * 0.3f)
                .SetLoops(-1, LoopType.Yoyo);

            portraitJackpotIconTweens.Add(floatTween);
        }
    }

    private void StopPortraitJackpotIconAnimations(bool restorePositions)
    {
        foreach (Tween tween in portraitJackpotIconTweens)
        {
            if (tween != null && tween.IsActive()) tween.Kill();
        }
        portraitJackpotIconTweens.Clear();

        if (!restorePositions) return;

        foreach (KeyValuePair<RectTransform, Vector2> entry in portraitJackpotIconStartPositions)
        {
            if (entry.Key != null) entry.Key.anchoredPosition = entry.Value;
        }
        portraitJackpotIconStartPositions.Clear();
    }

    #region Loading & Intro Sequence

    private IEnumerator WaitForInitialization()
    {
        float initializationTimeout = 20f;
        float timer = 0f;
        while (!gameManager.isInitialized && !gameManager.initializationFailed && timer < initializationTimeout)
        {
            timer += Time.deltaTime;
            yield return null;
        }

        if (gameManager.initializationFailed || !gameManager.isInitialized)
        {
            if (gameManager.socketManager != null)
            {
                gameManager.socketManager.SetRaycastBlocker(false);
            }

            if (popupManager != null)
            {
                string errorMsg = gameManager.initializationFailed ? "Game failed to initialize." : "Initialization timed out. Please check your connection.";
                popupManager.ShowErrorPopup("Connection Error", errorMsg, true);
            }
        }
        else
        {
            AudioManager.Instance?.PlayBgMusic();
        }
    }

    #endregion

    #region UI Synchronization Helpers

    private void SetTMPText(TMP_Text text1, TMP_Text text2, string content)
    {
        if (text1) text1.text = content;
        if (text2) text2.text = content;
    }

    private void SetGameObjectActive(GameObject obj1, GameObject obj2, bool active)
    {
        if (obj1) obj1.SetActive(active);
        if (obj2) obj2.SetActive(active);
    }

    private void SetButtonInteractable(Button btn1, Button btn2, bool interactable)
    {
        if (btn1) btn1.interactable = interactable;
        if (btn2) btn2.interactable = interactable;
    }

    private void SetButtonActive(Button btn1, Button btn2, bool active)
    {
        if (btn1) btn1.gameObject.SetActive(active);
        if (btn2) btn2.gameObject.SetActive(active);
    }

    #endregion

    #region Button Setup

    private void SetupButtons()
    {
        // Bet buttons
        if (betPlusButton)  betPlusButton.onClick.AddListener(() => gameManager.IncreaseBet());
        if (betMinusButton) betMinusButton.onClick.AddListener(() => gameManager.DecreaseBet());
        if (betPlusButtonPortrait)  betPlusButtonPortrait.onClick.AddListener(() => gameManager.IncreaseBet());
        if (betMinusButtonPortrait) betMinusButtonPortrait.onClick.AddListener(() => gameManager.DecreaseBet());

        // Spin button
        if (spinButton)
        {
            var holdHandler = spinButton.GetComponent<SpinButtonHoldHandler>();
            if (holdHandler != null)
            {
                holdHandler.OnClick.AddListener(OnSpinButtonPressed);
                holdHandler.OnHoldThreeSeconds.AddListener(OnSpinButtonHeld);
            }
            else
            {
                spinButton.onClick.AddListener(OnSpinButtonPressed);
            }
        }
        if (spinButtonPortrait)
        {
            var holdHandler = spinButtonPortrait.GetComponent<SpinButtonHoldHandler>();
            if (holdHandler != null)
            {
                holdHandler.OnClick.AddListener(OnSpinButtonPressed);
                holdHandler.OnHoldThreeSeconds.AddListener(OnSpinButtonHeld);
            }
            else
            {
                spinButtonPortrait.onClick.AddListener(OnSpinButtonPressed);
            }
        }

        // Stop button
        if (stopButton) stopButton.onClick.AddListener(OnStopButtonPressed);
        if (stopButtonPortrait) stopButtonPortrait.onClick.AddListener(OnStopButtonPressed);

        // Auto spin stop button
        if (autoSpinStopButton)
        {
            autoSpinStopButton.onClick.AddListener(() =>
            {
                if (FreeSpinControlsLocked) return;
                AudioManager.Instance?.PlayAutoplayStop();
                gameManager.StopAutoPlay();
            });
        }
        if (autoSpinStopButtonPortrait)
        {
            autoSpinStopButtonPortrait.onClick.AddListener(() =>
            {
                if (FreeSpinControlsLocked) return;
                AudioManager.Instance?.PlayAutoplayStop();
                gameManager.StopAutoPlay();
            });
        }

        if (autoPlayCloseButton) autoPlayCloseButton.onClick.AddListener(CloseAutoPlayPanel);
        if (autoPlayCloseButtonPortrait) autoPlayCloseButtonPortrait.onClick.AddListener(CloseAutoPlayPanel);

        if (gameQuitButton) gameQuitButton.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); OnExitButtonPressed(); });
        if (gameQuitButtonPortrait) gameQuitButtonPortrait.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); OnExitButtonPressed(); });

        if (expandButton) expandButton.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); OnExpand(); });
        if (shrinkButton) shrinkButton.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); OnShrink(); });
        if (expandButtonPortrait) expandButtonPortrait.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); OnExpand(); });
        if (shrinkButtonPortrait) shrinkButtonPortrait.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); OnShrink(); });

        // Take button for universal win popup
        if (uwpTakeButton) uwpTakeButton.onClick.AddListener(OnUniversalWinTakeButtonClicked);
        if (uwpTakeButtonPortrait) uwpTakeButtonPortrait.onClick.AddListener(OnUniversalWinTakeButtonClicked);

        // These existing wheel Start buttons are also the orientation-specific
        // Start controls for the Free Games feature.
        if (freeGamesStartButtonLandscape) freeGamesStartButtonLandscape.onClick.AddListener(OnWheelOrFreeGamesStartButtonClicked);
        if (freeGamesStartButtonPortrait) freeGamesStartButtonPortrait.onClick.AddListener(OnWheelOrFreeGamesStartButtonClicked);
        if (wheelSpinButton2) wheelSpinButton2.onClick.AddListener(OnWheelSpinClicked);
        if (wheelSpinButtonPortrait2) wheelSpinButtonPortrait2.onClick.AddListener(OnWheelSpinClicked);

        // Speed buttons setup (Three-layer Toggle)
        if (normalSpeedButton) normalSpeedButton.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); SetSpeedMode(SpinSpeed.Turbo); });
        if (turboSpeedButton)  turboSpeedButton.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); SetSpeedMode(SpinSpeed.QuickSpin); });
        if (quickSpeedButton)  quickSpeedButton.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); SetSpeedMode(SpinSpeed.Normal); });
        if (normalSpeedButtonPortrait) normalSpeedButtonPortrait.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); SetSpeedMode(SpinSpeed.Turbo); });
        if (turboSpeedButtonPortrait)  turboSpeedButtonPortrait.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); SetSpeedMode(SpinSpeed.QuickSpin); });
        if (quickSpeedButtonPortrait)  quickSpeedButtonPortrait.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); SetSpeedMode(SpinSpeed.Normal); });
    }

    private void SetupAutoPlayPanel()
    {
        if (autoPlay10Button)       autoPlay10Button.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); StartAutoplayWithRounds(10); });
        if (autoPlay50Button)       autoPlay50Button.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); StartAutoplayWithRounds(50); });
        if (autoPlay100Button)      autoPlay100Button.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); StartAutoplayWithRounds(100); });
        if (autoPlay200Button)      autoPlay200Button.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); StartAutoplayWithRounds(200); });
        if (autoPlay500Button)      autoPlay500Button.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); StartAutoplayWithRounds(500); });
        if (autoPlayInfiniteButton) autoPlayInfiniteButton.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); StartAutoplayWithRounds(-1); });

        if (autoPlay10ButtonPortrait)       autoPlay10ButtonPortrait.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); StartAutoplayWithRounds(10); });
        if (autoPlay50ButtonPortrait)       autoPlay50ButtonPortrait.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); StartAutoplayWithRounds(50); });
        if (autoPlay100ButtonPortrait)      autoPlay100ButtonPortrait.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); StartAutoplayWithRounds(100); });
        if (autoPlay200ButtonPortrait)      autoPlay200ButtonPortrait.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); StartAutoplayWithRounds(200); });
        if (autoPlay500ButtonPortrait)      autoPlay500ButtonPortrait.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); StartAutoplayWithRounds(500); });
        if (autoPlayInfiniteButtonPortrait) autoPlayInfiniteButtonPortrait.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); StartAutoplayWithRounds(-1); });
    }
    internal IEnumerator PlayPomPomCelebration(int multiplier)
    {
        if (pomPomCelebration == null) yield break;

        string clip = multiplier > 0 && multiplier < pomPomCelebrationClips.Length
            ? pomPomCelebrationClips[multiplier] : null;
        bool showText = string.IsNullOrWhiteSpace(clip);   // no art for this number
        if (showText) clip = pomPomCelebrationGenericClip;

        isSpecialWinActive = true;
        pomPomCelebration.SetActive(true);
        if (pomPomCelebrationText)
        {
            pomPomCelebrationText.gameObject.SetActive(showText);
            pomPomCelebrationText.text = "X" + multiplier;
        }

        bool animated = pomPomCelebrationController != null &&
            pomPomCelebrationAsset != null && !string.IsNullOrWhiteSpace(clip) &&
            pomPomCelebrationController.BeginSynchronizedPlayback(pomPomCelebrationAsset, clip);

        Debug.Log($"[PomPom] Celebration X{multiplier}: clip='{clip}' animated={animated} visible={pomPomCelebration.activeInHierarchy}");

        AudioManager.Instance?.PlayPomPomAllWins();

        string loopClip = !showText && pomPomCelebrationLoopClips != null && multiplier < pomPomCelebrationLoopClips.Length
            ? pomPomCelebrationLoopClips[multiplier] : null;
        float clipLength = animated ? GetPomPomClipLength(clip) : 0f;
        float loopLength = GetPomPomClipLength(loopClip);
        float duration = Mathf.Max(0.5f, pomPomCelebrationDuration, clipLength);
        float clipStart = 0f;
        bool isLooping = false;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            if (animated && !isLooping && elapsed >= clipLength && loopLength > 0f &&
                pomPomCelebrationController.BeginSynchronizedPlayback(pomPomCelebrationAsset, loopClip))
            {
                isLooping = true;
                clipStart = clipLength;
                clipLength = loopLength;
            }

            if (animated)
            {
                float clipTime = elapsed - clipStart;
                // Without a loop clip, hold the last frame instead of opening again.
                if (!isLooping) clipTime = Mathf.Min(clipTime, clipLength * 0.999f);
                pomPomCelebrationController.SetSynchronizedTime(clipTime, clipLength);
            }
            elapsed += Time.deltaTime;
            yield return null;
        }

        if (animated) pomPomCelebrationController.Stop();
        HidePomPomCelebration();
        isSpecialWinActive = false;
    }

    private float GetPomPomClipLength(string clipName)
    {
        if (pomPomCelebrationAsset == null || string.IsNullOrWhiteSpace(clipName)) return 0f;
        return pomPomCelebrationAsset.GetSkeletonData(false)?.FindAnimation(clipName)?.Duration ?? 0f;
    }

    private void HidePomPomCelebration()
    {
        if (pomPomCelebration) pomPomCelebration.SetActive(false);
    }

    private void SetupSettingsPanel()
    {
        if (settingsOpenButton) settingsOpenButton.onClick.AddListener(() => { 
            AudioManager.Instance?.PlayButton(); 
            if (isSettingsPanelOpen)
                CloseSettingsPanel();
            else
                OpenSettingsPanel();
        });
        if (settingsOpenButtonPortrait) settingsOpenButtonPortrait.onClick.AddListener(() => { 
            AudioManager.Instance?.PlayButton(); 
            if (isSettingsPanelOpen)
                CloseSettingsPanel();
            else
                OpenSettingsPanel();
        });

        if (settingsCloseButton) settingsCloseButton.onClick.AddListener(() => { 
            AudioManager.Instance?.PlayButton(); 
            CloseSettingsPanel(); 
        });
        if (settingsCloseButtonPortrait) settingsCloseButtonPortrait.onClick.AddListener(() => { 
            AudioManager.Instance?.PlayButton(); 
            CloseSettingsPanel(); 
        });
        if (settingsBgCloseButton) settingsBgCloseButton.onClick.AddListener(() => { 
            AudioManager.Instance?.PlayButton(); 
            CloseSettingsPanel(); 
        });
        if (settingsBgCloseButtonPortrait) settingsBgCloseButtonPortrait.onClick.AddListener(() => { 
            AudioManager.Instance?.PlayButton(); 
            CloseSettingsPanel(); 
        });

        SetButtonActive(settingsOpenButton, settingsOpenButtonPortrait, true);
        SetButtonActive(settingsCloseButton, settingsCloseButtonPortrait, false);
        SetButtonActive(settingsBgCloseButton, settingsBgCloseButtonPortrait, false);

        // Sound panel buttons & sliders
        if (soundPanelOpenButton) soundPanelOpenButton.onClick.AddListener(OpenSoundPanel);
        if (soundPanelOpenButtonPortrait) soundPanelOpenButtonPortrait.onClick.AddListener(OpenSoundPanel);
        if (soundPanelCloseButton) soundPanelCloseButton.onClick.AddListener(CloseSoundPanel);

        if (musicSlider)
        {
            if (AudioManager.Instance != null) musicSlider.value = AudioManager.Instance.MusicVolume;
            musicSlider.onValueChanged.AddListener(OnMusicSliderChanged);
        }
        if (sfxSlider)
        {
            if (AudioManager.Instance != null) sfxSlider.value = AudioManager.Instance.SfxVolume;
            sfxSlider.onValueChanged.AddListener(OnSfxSliderChanged);
        }
    }

    private void SetupGameRulesPanel()
    {
        if (gameRulesOpenButton) gameRulesOpenButton.onClick.AddListener(OpenGameRulesPanel);
        if (gameRulesOpenButtonPortrait) gameRulesOpenButtonPortrait.onClick.AddListener(OpenGameRulesPanel);

        if (gameRulesBackButton) gameRulesBackButton.onClick.AddListener(() => { AudioManager.Instance?.PlayPopupClose(); CloseGameRulesPanel(); });
    }

    private void SetupGuidePanel()
    {
        if (guideOpenButton) guideOpenButton.onClick.AddListener(OpenGuidePanel);
        if (guideOpenButtonPortrait) guideOpenButtonPortrait.onClick.AddListener(OpenGuidePanel);

        if (guideBackButton) guideBackButton.onClick.AddListener(() => { AudioManager.Instance?.PlayPopupClose(); CloseGuidePanel(); });
    }

    #endregion

    #region Game Events

    internal void OnGameInitialized()
    {
        currentWinDisplayValue = 0;
        UpdateBetDisplay();
        UpdateBalanceDisplay();
        UpdateWinDisplay(0);
    }

    internal void OnSpinStarted()
    {
        if (isWinTierOverlayActive)
            HideWinTierOverlay();

        AudioManager.Instance?.PlaySpinStart();

        if (gameManager.isInFreeSpins)
        {
            SetSpinStopButtonStates(isSpinningState: true, isInteractable: false);
        }
        else
        {
            SetSpinStopButtonStates(isSpinningState: true, isInteractable: true);
            SetBetControlsEnabled(false);
            SetButtonInteractable(settingsOpenButton, settingsOpenButtonPortrait, true);
            if (winTween != null) { winTween.Kill(); winTween = null; }
            UpdateWinDisplay(0);
        }

        UpdateBalanceDisplay();

        CloseAutoPlayPanelImmediate();
    }

    internal void OnSpinResultReceived()
    {
        if (gameManager.isAutoPlaying)
        {
            SetSpinStopButtonStates(isSpinningState: true, isInteractable: true);
        }
        else if (gameManager.isInFreeSpins)
        {
            SetSpinStopButtonStates(isSpinningState: true, isInteractable: false);
        }
        else
        {
            SetSpinStopButtonStates(isSpinningState: true, isInteractable: true);
        }
    }

    internal void DisableSpinButtonInteraction()
    {
        SetButtonInteractable(spinButton, spinButtonPortrait, false);
    }

    internal void OnSpinStopping(SpinResult result = null)
    {
        UpdateBalanceDisplay();
        if (result != null)
        {
            if (gameManager != null && gameManager.isInFreeSpins)
            {
                // Refresh the server's cumulative total even on a losing spin.
                AnimateWinUpdate(GetRunningFreeGamesWin());
            }
            else
            {
                AnimateWinUpdate(result.winAmount);
            }

            TryShowWinTierPopup(result.winAmount);
        }
    }

    internal bool TryShowWinTierPopup(double spinWinAmount)
    {
        if (gameManager == null)
        {
            Debug.LogError("[UIManager] GameManager is not assigned; cannot evaluate the win tier.", this);
            return false;
        }

        if (spinWinAmount <= 0)
            return false;

        double totalPay = gameManager.GetTotalPay();
        if (totalPay <= 0)
        {
            Debug.LogError("[UIManager] Total Pay must be greater than zero to evaluate the win tier.", this);
            return false;
        }

        if (spinWinAmount < totalPay * BigWinMultiplier)
            return false;

        bool isUltraBigWin = spinWinAmount >= totalPay * UltraBigWinMultiplier;
        string tierName = isUltraBigWin ? "ULTRA BIGWIN" : "BIGWIN";
        Debug.Log($"[UIManager] Showing {tierName}: win {spinWinAmount}, total pay {totalPay}, multiplier {spinWinAmount / totalPay:0.##}x.", this);
        SkeletonDataAsset animationAsset = isUltraBigWin
            ? ultraBigWinSkeletonDataAsset
            : bigWinSkeletonDataAsset;
        Spine.SkeletonData skeletonData = animationAsset != null
            ? animationAsset.GetSkeletonData(false)
            : null;

        if (universalWinPopup == null || popupManager == null ||
            winTierAnimationGraphic == null ||
            skeletonData == null ||
            skeletonData.FindAnimation("start") == null ||
            skeletonData.FindAnimation("loop") == null ||
            skeletonData.FindAnimation("end") == null)
        {
            Debug.LogError("[UIManager] Win tier overlay needs its popup layer, Spine graphic, and start/loop/end animations assigned.", this);
            return false;
        }

        ShowWinTierOverlay(spinWinAmount);
        winTierAnimationCoroutine = StartCoroutine(PlayWinTierAnimation(animationAsset));
        return true;
    }

    private void ShowWinTierOverlay(double winAmount)
    {
        if (isWinTierOverlayActive)
            HideWinTierOverlay();
        else
            StopWinTierAnimation();

        if (uwpWinTween != null)
        {
            uwpWinTween.Kill();
            uwpWinTween = null;
        }

        if (uwpAutoCloseCoroutine != null)
        {
            StopCoroutine(uwpAutoCloseCoroutine);
            uwpAutoCloseCoroutine = null;
        }

        isWinTierOverlayActive = true;
        isSpecialWinActive = false;
        universalWinPopupCallback = null;
        if (uwpCongratulationsTitle) uwpCongratulationsTitle.SetActive(false);
        if (uwpYouWonSubtitle) uwpYouWonSubtitle.SetActive(false);
        if (uwpWinAmountText) uwpWinAmountText.gameObject.SetActive(true);
        if (uwpFreeSpinCountText) uwpFreeSpinCountText.gameObject.SetActive(false);
        if (uwpFreeSpinObject) uwpFreeSpinObject.SetActive(false);
        SetButtonActive(uwpTakeButton, uwpTakeButtonPortrait, false);
        SetButtonInteractable(uwpTakeButton, uwpTakeButtonPortrait, false);

        winTierAnimationGraphic.raycastTarget = false;
        popupManager.SetUniversalWinPopupLayerActive(true, allowUnderlyingInteraction: true);
        universalWinPopup.transform.SetAsLastSibling();
        universalWinPopup.SetActive(true);
        if (universalWinPopupRect)
            universalWinPopupRect.localScale = Vector3.one;
        StartWinPopupConfetti();
        if (uwpWinAmountText != null)
        {
            RectTransform winAmountRect = uwpWinAmountText.GetComponent<RectTransform>();
            if (winAmountRect != null)
            {
                Vector2 position = winAmountRect.anchoredPosition;
                position.y = -90f;
                winAmountRect.anchoredPosition = position;
            }

            AnimateUniversalWinAmount(winAmount);
        }
    }

    private void StartWinPopupConfetti()
    {
        if (uwpConfettiFx == null)
        {
            Debug.LogError("[UIManager] Confetti_FX is not assigned; the win popup background animation cannot play.", this);
            return;
        }

        SkeletonGraphic confettiGraphic = uwpConfettiFx.GetComponent<SkeletonGraphic>();
        if (confettiGraphic == null)
        {
            Debug.LogError("[UIManager] Confetti_FX must have a SkeletonGraphic component.", this);
            return;
        }

        uwpConfettiFx.SetActive(true);
        confettiGraphic.rectTransform.localScale = Vector3.one;
        confettiGraphic.Initialize(false);
        Spine.SkeletonData skeletonData = confettiGraphic.SkeletonData;
        Spine.Skeleton skeleton = confettiGraphic.Skeleton;
        Spine.AnimationState animationState = confettiGraphic.AnimationState;
        Spine.Animation animation = skeletonData != null
            ? skeletonData.FindAnimation("animation")
            : null;
        if (skeleton == null || animationState == null || animation == null)
        {
            Debug.LogError("[UIManager] Confetti_FX could not initialize its 'animation' Spine animation.", this);
            return;
        }

        confettiGraphic.freeze = false;
        confettiGraphic.raycastTarget = false;
        animationState.ClearTracks();
        skeleton.SetToSetupPose();
        Spine.TrackEntry track = animationState.SetAnimation(0, animation, true);
        if (track != null)
            track.MixDuration = 0f;
    }

    private IEnumerator PlayWinTierAnimation(SkeletonDataAsset animationAsset)
    {
        SkeletonGraphic graphic = winTierAnimationGraphic;
        graphic.gameObject.SetActive(true);
        graphic.skeletonDataAsset = animationAsset;
        graphic.Initialize(true);
        graphic.color = Color.white;
        graphic.freeze = false;

        Spine.SkeletonData skeletonData = graphic.SkeletonData;
        Spine.Skeleton skeleton = graphic.Skeleton;
        Spine.AnimationState animationState = graphic.AnimationState;
        if (skeletonData == null || skeleton == null || animationState == null)
        {
            Debug.LogError("[UIManager] Could not initialize the selected win tier Spine skeleton.", this);
            winTierAnimationCoroutine = null;
            HideWinTierOverlay();
            yield break;
        }

        Spine.Animation startAnimation = skeletonData.FindAnimation("start");
        Spine.Animation loopAnimation = skeletonData.FindAnimation("loop");
        Spine.Animation endAnimation = skeletonData.FindAnimation("end");
        if (startAnimation == null ||
            loopAnimation == null || endAnimation == null)
        {
            Debug.LogError("[UIManager] Could not initialize the selected win tier Spine animation.", this);
            winTierAnimationCoroutine = null;
            HideWinTierOverlay();
            yield break;
        }

        animationState.ClearTracks();
        skeleton.SetToSetupPose();
        Spine.TrackEntry startTrack = animationState.SetAnimation(0, "start", false);
        if (startTrack != null) startTrack.MixDuration = 0f;
        yield return new WaitForSeconds(startAnimation.Duration);

        if (universalWinPopup == null || !universalWinPopup.activeInHierarchy)
        {
            winTierAnimationCoroutine = null;
            HideWinTierOverlay();
            yield break;
        }

        Spine.TrackEntry loopTrack = animationState.SetAnimation(0, "loop", true);
        if (loopTrack != null) loopTrack.MixDuration = 0f;
        float loopDuration = Mathf.Max(
            0f,
            uwpAutoCloseDelay - startAnimation.Duration - endAnimation.Duration - 0.4f);
        if (loopDuration > 0f) yield return new WaitForSeconds(loopDuration);

        if (universalWinPopup == null || !universalWinPopup.activeInHierarchy)
        {
            winTierAnimationCoroutine = null;
            HideWinTierOverlay();
            yield break;
        }

        Spine.TrackEntry endTrack = animationState.SetAnimation(0, "end", false);
        if (endTrack != null) endTrack.MixDuration = 0f;
        yield return new WaitForSeconds(endAnimation.Duration);

        graphic.gameObject.SetActive(false);
        winTierAnimationCoroutine = null;
        HideWinTierOverlay();
    }

    private void HideWinTierOverlay()
    {
        if (!isWinTierOverlayActive) return;

        isWinTierOverlayActive = false;
        isSpecialWinActive = false;
        StopWinTierAnimation();
        StopWinPopupConfetti();
        if (uwpWinTween != null)
        {
            uwpWinTween.Kill();
            uwpWinTween = null;
        }
        if (uwpWinAmountText != null)
            uwpWinAmountText.gameObject.SetActive(false);
        if (winTierAnimationGraphic != null)
            winTierAnimationGraphic.raycastTarget = true;
        if (universalWinPopup != null)
            universalWinPopup.SetActive(false);
        popupManager?.SetUniversalWinPopupLayerActive(false);
    }

    private void StopWinPopupConfetti()
    {
        if (uwpConfettiFx == null)
            return;

        SkeletonGraphic confettiGraphic = uwpConfettiFx.GetComponent<SkeletonGraphic>();
        if (confettiGraphic != null)
        {
            confettiGraphic.AnimationState?.ClearTracks();
            confettiGraphic.freeze = true;
        }

        uwpConfettiFx.SetActive(false);
    }

    private void StopWinTierAnimation()
    {
        if (winTierAnimationCoroutine != null)
        {
            StopCoroutine(winTierAnimationCoroutine);
            winTierAnimationCoroutine = null;
        }

        if (winTierAnimationGraphic != null)
        {
            winTierAnimationGraphic.AnimationState?.ClearTracks();
            winTierAnimationGraphic.freeze = true;
            winTierAnimationGraphic.gameObject.SetActive(false);
        }
    }

    internal void OnSpinCompleted(SpinResult result = null)
    {
        // OnSpinStopping owns the bottom WIN count-up for every spin. Do not
        // snap that tween to its final value when this event follows it.
        UpdateBalanceDisplay();

        if (FreeSpinControlsLocked)
        {
            SetSpinStopButtonStates(isSpinningState: false, isInteractable: false);
            UpdateFreeGamesActionButtonsVisibility();
            return;
        }

        if (gameManager.isAutoPlaying)
        {
            SetSpinStopButtonStates(isSpinningState: true, isInteractable: true);
        }
        else if (gameManager.isInFreeSpins)
        {
            SetSpinStopButtonStates(isSpinningState: true, isInteractable: false);
        }
        else
        {
            bool hasConfirmedFreeSpinTrigger = result?.freeSpinData != null &&
                result.freeSpinData.isTriggered;
            SetSpinStopButtonStates(
                isSpinningState: false,
                isInteractable: !hasConfirmedFreeSpinTrigger);

            SetBetControlsEnabled(true);
            SetButtonInteractable(settingsOpenButton, settingsOpenButtonPortrait, true);
        }
    }

    internal void EnableControlsAfterWinAnimation()
    {
        if (isSpecialWinActive) return;

        if (FreeSpinControlsLocked)
        {
            SetSpinStopButtonStates(isSpinningState: false, isInteractable: false);
            UpdateFreeGamesActionButtonsVisibility();
            return;
        }

        if (gameManager.isAutoPlaying)
        {
            SetSpinStopButtonStates(isSpinningState: true, isInteractable: true);
        }
        else if (gameManager.isInFreeSpins)
        {
            SetSpinStopButtonStates(isSpinningState: true, isInteractable: false);
        }
        else
        {
            SetBetControlsEnabled(true);
            SetButtonInteractable(settingsOpenButton, settingsOpenButtonPortrait, true);
            SetSpinStopButtonStates(isSpinningState: false, isInteractable: true);
        }
    }

    #endregion

    #region Spin Button

    public void OnSpinButtonPressed()
    {
        if (FreeSpinControlsLocked) return;

        if (gameManager.isAutoPlaying)
        {
            AudioManager.Instance?.PlayAutoplayStop();
            gameManager.StopAutoPlay();
            return;
        }

        if (!gameManager.IsSpinning())
        {
            gameManager.RequestSpin();
        }
    }

    private void OnStopButtonPressed()
    {
        if (FreeSpinControlsLocked) return;

        if (gameManager.isAutoPlaying)
        {
            AudioManager.Instance?.PlayAutoplayStop();
            gameManager.StopAutoPlay();
            return;
        }

        if (gameManager.IsSpinning())
        {
            // Rapid-stop cooldown: prevent the player from spamming the stop button
            if (Time.unscaledTime - lastRapidStopTime < rapidStopCooldown)
                return;

            lastRapidStopTime = Time.unscaledTime;
            AudioManager.Instance?.PlaySpinStop();
            gameManager.RequestStop();
        }
    }

    internal void DisableSpinButtonDuringStop()
    {
        if (gameManager != null && gameManager.isInFreeSpins)
        {
            SetSpinStopButtonStates(isSpinningState: false, isInteractable: false);
            return;
        }

        if (gameManager.isAutoPlaying)
        {
            SetButtonActive(spinButton, spinButtonPortrait, false);
            SetButtonActive(stopButton, stopButtonPortrait, false);
            SetButtonActive(autoSpinStopButton, autoSpinStopButtonPortrait, true);
            SetButtonInteractable(autoSpinStopButton, autoSpinStopButtonPortrait, false);
        }
        else
        {
            SetButtonActive(autoSpinStopButton, autoSpinStopButtonPortrait, false);
            SetButtonActive(spinButton, spinButtonPortrait, false);
            SetButtonActive(stopButton, stopButtonPortrait, true);
            SetButtonInteractable(stopButton, stopButtonPortrait, false);
        }
    }

    internal void SetSpinStopButtonStates(bool isSpinningState, bool isInteractable)
    {
        // Keep normal play controls locked through the final presentation.
        if (FreeSpinControlsLocked)
        {
            SetBetControlsEnabled(false);
            SetButtonActive(autoSpinStopButton, autoSpinStopButtonPortrait, false);
            SetButtonActive(stopButton, stopButtonPortrait, false);
            bool showSpinStatus = !isFreeGamesAwaitingStartButton && !isFreeGamesEndScreenActive;
            SetButtonActive(spinButton, spinButtonPortrait, showSpinStatus);
            SetButtonInteractable(spinButton, spinButtonPortrait, false);
            return;
        }

        /*if (gameManager.currentState == GameState.ShowingWin &&
            !gameManager.isAutoPlaying)
        {
            isInteractable = false;
        }*/

        if (gameManager.isAutoPlaying)
        {
            SetButtonActive(spinButton, spinButtonPortrait, false);
            SetButtonActive(stopButton, stopButtonPortrait, false);
            SetButtonActive(autoSpinStopButton, autoSpinStopButtonPortrait, true);
            SetButtonInteractable(autoSpinStopButton, autoSpinStopButtonPortrait, isInteractable);
        }
        else
        {
            SetButtonActive(autoSpinStopButton, autoSpinStopButtonPortrait, false);
            
            if (isSpinningState)
            {
                SetButtonActive(spinButton, spinButtonPortrait, false);
                SetButtonActive(stopButton, stopButtonPortrait, true);
                SetButtonInteractable(stopButton, stopButtonPortrait, isInteractable);
            }
            else
            {
                SetButtonActive(stopButton, stopButtonPortrait, false);
                SetButtonActive(spinButton, spinButtonPortrait, true);
                SetButtonInteractable(spinButton, spinButtonPortrait, isInteractable);
            }
        }
    }

    #endregion

    #region Bet Controls

    internal void UpdateBetDisplay()
    {
        if (gameManager.gameConfig == null) return;

        double totalPay = gameManager.GetTotalPay();

        if (betAmountText) betAmountText.text = FormatAmount(totalPay);
        if (betAmountTextPortrait) betAmountTextPortrait.text = "TOTAL PAY : " + FormatAmount(totalPay);

        UpdateBetButtonStates();
        UpdateGameRulesDynamicTexts();
    }

    private void UpdateBetButtonStates()
    {
        SetBetControlsEnabled(true);
    }

    #endregion

    #region Auto Play Panel

    public void OnSpinButtonHeld()
    {
        if (FreeSpinControlsLocked) return;

        if (gameManager.currentState == GameState.Idle && !gameManager.isAutoPlaying)
        {
            AudioManager.Instance?.PlayButton();
            OpenAutoPlayPanel();
        }
    }

    private void OpenAutoPlayPanel()
    {
        if (FreeSpinControlsLocked) return;

        AudioManager.Instance?.PlayAutoplayPanelOpen();
        if (isSettingsPanelOpen)
            CloseSettingsPanelImmediate();

        SetGameObjectActive(autoPlayPanel, autoPlayPanelPortrait, true);
        if (autoPlayPanelRect)
        {
            autoPlayPanelRect.anchoredPosition = new Vector2(autoPlayPanelRect.anchoredPosition.x, -600f);
            autoPlayPanelRect.DOAnchorPosY(0f, 0.35f).SetEase(Ease.OutCubic);
        }
        if (autoPlayPanelRectPortrait)
        {
            autoPlayPanelRectPortrait.anchoredPosition = new Vector2(autoPlayPanelRectPortrait.anchoredPosition.x, -600f);
            autoPlayPanelRectPortrait.DOAnchorPosY(0f, 0.35f).SetEase(Ease.OutCubic);
        }
    }

    private void CloseAutoPlayPanel()
    {
        AudioManager.Instance?.PlayPopupClose();

        if (autoPlayPanelRect)
        {
            autoPlayPanelRect.DOAnchorPosY(-600f, 0.35f).SetEase(Ease.InCubic).OnComplete(() =>
            {
                if (autoPlayPanel) autoPlayPanel.SetActive(false);
            });
        }
        else
        {
            if (autoPlayPanel) autoPlayPanel.SetActive(false);
        }

        if (autoPlayPanelRectPortrait)
        {
            autoPlayPanelRectPortrait.DOAnchorPosY(-600f, 0.35f).SetEase(Ease.InCubic).OnComplete(() =>
            {
                if (autoPlayPanelPortrait) autoPlayPanelPortrait.SetActive(false);
            });
        }
        else
        {
            if (autoPlayPanelPortrait) autoPlayPanelPortrait.SetActive(false);
        }
    }

    private void StartAutoplayWithRounds(int rounds)
    {
        if (FreeSpinControlsLocked) return;

        CloseAutoPlayPanel();
        gameManager.StartAutoPlay(rounds);
    }

    internal void OnAutoPlayStarted()
    {
        UpdateAutoPlayCount();
        SetSpinStopButtonStates(isSpinningState: true, isInteractable: true);
        SetBetControlsEnabled(false);
    }

    internal void OnAutoPlayStopped()
    {
        if (FreeSpinControlsLocked)
        {
            SetSpinStopButtonStates(isSpinningState: false, isInteractable: false);
            UpdateFreeGamesActionButtonsVisibility();
            return;
        }

        SetButtonActive(autoSpinStopButton, autoSpinStopButtonPortrait, false);

        bool isRoundActive = gameManager.IsSpinning() || gameManager.lastResult != null;

        if (!isRoundActive && !gameManager.isInFreeSpins)
        {
            SetSpinStopButtonStates(isSpinningState: false, isInteractable: true);
            SetBetControlsEnabled(true);
            SetButtonInteractable(settingsOpenButton, settingsOpenButtonPortrait, true);
        }
        else if (isRoundActive)
        {
            SetButtonActive(spinButton, spinButtonPortrait, false);
            SetButtonActive(stopButton, stopButtonPortrait, false);
            SetButtonActive(autoSpinStopButton, autoSpinStopButtonPortrait, true);
            SetButtonInteractable(autoSpinStopButton, autoSpinStopButtonPortrait, false);
        }
    }

    internal void UpdateAutoPlayCount()
    {
        string displayStr = "";
        if (gameManager.autoPlayTotalRounds == -1 || gameManager.autoPlayRemainingRounds < 0)
        {
            displayStr = "∞";
        }
        else
        {
            displayStr = $"{gameManager.autoPlayRemainingRounds}";
        }

        SetTMPText(autoSpinRemainingText, autoSpinRemainingTextPortrait, displayStr);
    }

    #endregion

    #region Spin Speed Universal Toggle Logic

    public void SetSpeedMode(SpinSpeed speed)
    {
        gameManager.SetSpinSpeed(speed);
        UpdateSpeedButtonsVisibility(speed);
    }

    private void UpdateSpeedButtonsVisibility(SpinSpeed speed)
    {
        SetButtonActive(normalSpeedButton, normalSpeedButtonPortrait, speed == SpinSpeed.Normal);
        SetButtonActive(turboSpeedButton, turboSpeedButtonPortrait, speed == SpinSpeed.Turbo);
        SetButtonActive(quickSpeedButton, quickSpeedButtonPortrait, speed == SpinSpeed.QuickSpin);
    }

    #endregion

    #region Sound Panel

    private void OpenSoundPanel()
    {
        AudioManager.Instance?.PlayButton();
        if (soundPanel == null) return;
        soundPanel.SetActive(true);
        if (soundPanelRect != null)
        {
            AnimatePopupOpen(soundPanelRect);
        }
        if (musicSlider && AudioManager.Instance != null)
        {
            musicSlider.value = AudioManager.Instance.MusicVolume;
        }
        if (sfxSlider && AudioManager.Instance != null)
        {
            sfxSlider.value = AudioManager.Instance.SfxVolume;
        }
    }

    private void CloseSoundPanel()
    {
        if (soundPanel == null || !soundPanel.activeSelf) return;
        if (soundPanelRect != null)
        {
            AnimatePopupClose(soundPanelRect, () =>
            {
                soundPanel.SetActive(false);
            });
        }
        else
        {
            soundPanel.SetActive(false);
        }
    }

    private void OnMusicSliderChanged(float val)
    {
        AudioManager.Instance?.SetMusicVolume(val);
    }

    private void OnSfxSliderChanged(float val)
    {
        AudioManager.Instance?.SetSfxVolume(val);
    }

    #endregion

    #region Settings Panel

    private void OpenSettingsPanel()
    {
        if ((autoPlayPanel && autoPlayPanel.activeSelf) || (autoPlayPanelPortrait && autoPlayPanelPortrait.activeSelf))
            CloseAutoPlayPanelImmediate();

        isSettingsPanelOpen = true;

        SetButtonActive(settingsOpenButton, settingsOpenButtonPortrait, false);
        SetButtonActive(settingsCloseButton, settingsCloseButtonPortrait, true);
        SetButtonActive(settingsBgCloseButton, settingsBgCloseButtonPortrait, true);

        if (settingsPanel)
        {
            settingsPanel.SetActive(true);
            CanvasGroup cg = settingsPanel.GetComponent<CanvasGroup>();
            if (cg == null) cg = settingsPanel.AddComponent<CanvasGroup>();
            cg.DOKill();
            cg.DOFade(1f, 0.35f);
        }

        if (settingsPanelPortrait)
        {
            settingsPanelPortrait.SetActive(true);
            CanvasGroup cg = settingsPanelPortrait.GetComponent<CanvasGroup>();
            if (cg == null) cg = settingsPanelPortrait.AddComponent<CanvasGroup>();
            cg.DOKill();
            cg.DOFade(1f, 0.35f);
        }
    }

    private void CloseSettingsPanel()
    {
        isSettingsPanelOpen = false;

        SetButtonActive(settingsOpenButton, settingsOpenButtonPortrait, true);
        SetButtonActive(settingsCloseButton, settingsCloseButtonPortrait, false);
        SetButtonActive(settingsBgCloseButton, settingsBgCloseButtonPortrait, false);

        if (settingsPanel)
        {
            CanvasGroup cg = settingsPanel.GetComponent<CanvasGroup>();
            if (cg == null) cg = settingsPanel.AddComponent<CanvasGroup>();
            cg.DOKill();
            cg.DOFade(0f, 0.35f).OnComplete(() =>
            {
                settingsPanel.SetActive(false);
            });
        }

        if (settingsPanelPortrait)
        {
            CanvasGroup cg = settingsPanelPortrait.GetComponent<CanvasGroup>();
            if (cg == null) cg = settingsPanelPortrait.AddComponent<CanvasGroup>();
            cg.DOKill();
            cg.DOFade(0f, 0.35f).OnComplete(() =>
            {
                settingsPanelPortrait.SetActive(false);
            });
        }
    }

    private void CloseSettingsPanelImmediate()
    {
        isSettingsPanelOpen = false;

        SetButtonActive(settingsOpenButton, settingsOpenButtonPortrait, true);
        SetButtonActive(settingsCloseButton, settingsCloseButtonPortrait, false);
        SetButtonActive(settingsBgCloseButton, settingsBgCloseButtonPortrait, false);

        if (settingsPanel)
        {
            CanvasGroup cg = settingsPanel.GetComponent<CanvasGroup>();
            if (cg != null)
            {
                cg.DOKill();
                cg.alpha = 0f;
            }
            settingsPanel.SetActive(false);
        }

        if (settingsPanelPortrait)
        {
            CanvasGroup cg = settingsPanelPortrait.GetComponent<CanvasGroup>();
            if (cg != null)
            {
                cg.DOKill();
                cg.alpha = 0f;
            }
            settingsPanelPortrait.SetActive(false);
        }
    }

    private void CloseAutoPlayPanelImmediate()
    {
        if (autoPlayPanelRect) autoPlayPanelRect.localScale = Vector3.one;
        if (autoPlayPanelRectPortrait) autoPlayPanelRectPortrait.localScale = Vector3.one;
        SetGameObjectActive(autoPlayPanel, autoPlayPanelPortrait, false);
    }

    #endregion

    #region Game Rules Panel

    private void OpenGameRulesPanel()
    {
        if (isSettingsPanelOpen)
        {
            CloseSettingsPanelImmediate();
        }
        ShowGameRulesPanel();
    }

    private void ShowGameRulesPanel()
    {
        if (gameRulesPanel == null) return;
        gameRulesPanel.SetActive(true);
        ResetPanelScrollToTop(gameRulesPanel);
    }

    private void CloseGameRulesPanel()
    {
        if (gameRulesPanel == null) return;
        gameRulesPanel.SetActive(false);
    }

    #endregion

    #region Guide Panel

    private void OpenGuidePanel()
    {
        if (isSettingsPanelOpen)
        {
            CloseSettingsPanelImmediate();
        }
        ShowGuidePanel();
    }

    private void ShowGuidePanel()
    {
        if (guidePanel == null) return;
        guidePanel.SetActive(true);
        ResetPanelScrollToTop(guidePanel);
    }

    private static void ResetPanelScrollToTop(GameObject panel)
    {
        ScrollRect scrollRect = panel.GetComponentInChildren<ScrollRect>(true);
        if (scrollRect == null) return;

        Canvas.ForceUpdateCanvases();
        scrollRect.StopMovement();
        scrollRect.verticalNormalizedPosition = 1f;
    }

    private void CloseGuidePanel()
    {
        if (guidePanel == null) return;
        guidePanel.SetActive(false);
    }

    #endregion

    #region Free Spins Flow

    private void InitializeFreeGamesFeaturePanel()
    {
        if (freeGamesFeaturePanel != null)
        {
            freeGamesPanelCanvasGroup = freeGamesFeaturePanel.GetComponent<CanvasGroup>();
            if (freeGamesPanelCanvasGroup == null)
                freeGamesPanelCanvasGroup = freeGamesFeaturePanel.AddComponent<CanvasGroup>();
        }

        if (freeGamesMidPanel != null)
        {
            freeGamesMidPanelCanvasGroup = freeGamesMidPanel.GetComponent<CanvasGroup>();
            if (freeGamesMidPanelCanvasGroup == null)
                freeGamesMidPanelCanvasGroup = freeGamesMidPanel.AddComponent<CanvasGroup>();
        }

        if (freeGamesTouchdownFrame != null)
        {
            freeGamesTouchdownFrameCanvasGroup = freeGamesTouchdownFrame.GetComponent<CanvasGroup>();
            if (freeGamesTouchdownFrameCanvasGroup == null)
                freeGamesTouchdownFrameCanvasGroup = freeGamesTouchdownFrame.AddComponent<CanvasGroup>();
        }

        bool hasAllReferences =
            freeGamesFeaturePanel != null &&
            freeGamesStartPanel != null &&
            freeGamesMidPanel != null &&
            freeGamesEndPanel != null &&
            freeGamesBlackFilm != null &&
            freeGamesBrokenGlass != null &&
            freeGamesStartButtonLandscape != null &&
            freeGamesStartButtonPortrait != null &&
            freeGamesTakeButtonLandscape != null &&
            freeGamesTakeButtonPortrait != null &&
            freeGamesRemainingSpriteText != null &&
            freeGamesTotalWinSpriteText != null;

        if (!hasAllReferences)
        {
            Debug.LogError("One or more explicit Free Games UI references are missing. Falling back to the old free-spin UI.");
            freeGamesFeaturePanel = null;
        }
    }

    private void SetFreeGamesPanelState(bool rootActive, bool startActive, bool midActive, bool endActive)
    {
        bool fadeIn = rootActive && freeGamesFeaturePanel != null && !freeGamesFeaturePanel.activeSelf;
        bool showMidPanel = rootActive && midActive;
        bool fadeMidIn = showMidPanel && freeGamesMidPanel != null && !freeGamesMidPanel.activeSelf;
        bool showTouchdownFrame = rootActive && (midActive || endActive);
        bool fadeTouchdownFrameIn = showTouchdownFrame &&
            freeGamesTouchdownFrame != null && !freeGamesTouchdownFrame.activeSelf;
        if (!rootActive)
        {
            if (freeGamesPanelFadeTween != null)
            {
                freeGamesPanelFadeTween.Kill();
                freeGamesPanelFadeTween = null;
            }

            if (freeGamesPanelCanvasGroup != null)
                freeGamesPanelCanvasGroup.alpha = 1f;
        }

        if (!showMidPanel)
        {
            if (freeGamesMidPanelFadeTween != null)
            {
                freeGamesMidPanelFadeTween.Kill();
                freeGamesMidPanelFadeTween = null;
            }

            if (freeGamesMidPanelCanvasGroup != null)
                freeGamesMidPanelCanvasGroup.alpha = 1f;
        }

        if (!showTouchdownFrame)
        {
            if (freeGamesTouchdownFrameFadeTween != null)
            {
                freeGamesTouchdownFrameFadeTween.Kill();
                freeGamesTouchdownFrameFadeTween = null;
            }

            if (freeGamesTouchdownFrameCanvasGroup != null)
                freeGamesTouchdownFrameCanvasGroup.alpha = 1f;
        }

        if (freeGamesFeaturePanel) freeGamesFeaturePanel.SetActive(rootActive);
        if (fadeIn) FadeInFreeGamesFeaturePanel();
        if (freeGamesStartPanel)
        {
            freeGamesStartPanel.SetActive(startActive);

            // This picture is wider than a portrait screen at full size.
            const float portraitTextScale = 0.85f;
            Transform cheerLeaderText = freeGamesStartPanel.transform.Find("HalfTime_BG/CheerLeaderText");
            if (cheerLeaderText)
                cheerLeaderText.localScale = Vector3.one * (IsPortraitMode() ? portraitTextScale : 1f);
        }
        if (freeGamesMidPanel) freeGamesMidPanel.SetActive(showMidPanel);
        if (fadeMidIn) FadeInFreeGamesMidPanel();
        UpdateFreeGamesMidPresentation(rootActive, midActive);
        if (freeGamesEndPanel) freeGamesEndPanel.SetActive(endActive);

        if (freeGamesBlackFilm)
        {
            if (freeGamesBlackFilm.transform is RectTransform filmRect)
            {
                filmRect.sizeDelta = IsPortraitMode()
                    ? new Vector2(1500f, 3500f)
                    : new Vector2(1920f, 1080f);
            }

            freeGamesBlackFilm.SetActive(rootActive && (startActive || endActive));
        }

        if (freeGamesBrokenGlass) freeGamesBrokenGlass.SetActive(rootActive && endActive);
        if (landscapeGreyFilm) landscapeGreyFilm.SetActive(false);
        if (portraitGreyFilm) portraitGreyFilm.SetActive(false);
        if (freeGamesTouchdownFrame) freeGamesTouchdownFrame.SetActive(showTouchdownFrame);
        if (fadeTouchdownFrameIn) FadeInFreeGamesTouchdownFrame();
    }

    private void FadeInFreeGamesFeaturePanel()
    {
        if (freeGamesPanelCanvasGroup == null) return;

        if (freeGamesPanelFadeTween != null)
        {
            freeGamesPanelFadeTween.Kill();
            freeGamesPanelFadeTween = null;
        }

        float duration = Mathf.Max(0f, freeGamesPanelFadeDuration);
        freeGamesPanelCanvasGroup.alpha = duration > 0f ? 0f : 1f;
        if (duration <= 0f) return;

        freeGamesPanelFadeTween = freeGamesPanelCanvasGroup
            .DOFade(1f, duration)
            .SetEase(Ease.OutSine)
            .SetLink(freeGamesFeaturePanel, LinkBehaviour.KillOnDisable)
            .OnComplete(() => freeGamesPanelFadeTween = null);
    }

    private void FadeInFreeGamesMidPanel()
    {
        if (freeGamesMidPanelCanvasGroup == null) return;

        if (freeGamesMidPanelFadeTween != null)
        {
            freeGamesMidPanelFadeTween.Kill();
            freeGamesMidPanelFadeTween = null;
        }

        float duration = Mathf.Max(0f, freeGamesMidPanelFadeDuration);
        freeGamesMidPanelCanvasGroup.alpha = duration > 0f ? 0f : 1f;
        if (duration <= 0f) return;

        freeGamesMidPanelFadeTween = freeGamesMidPanelCanvasGroup
            .DOFade(1f, duration)
            .SetEase(Ease.OutSine)
            .SetLink(freeGamesMidPanel, LinkBehaviour.KillOnDisable)
            .OnComplete(() => freeGamesMidPanelFadeTween = null);
    }

    private void FadeInFreeGamesTouchdownFrame()
    {
        if (freeGamesTouchdownFrameCanvasGroup == null) return;

        if (freeGamesTouchdownFrameFadeTween != null)
        {
            freeGamesTouchdownFrameFadeTween.Kill();
            freeGamesTouchdownFrameFadeTween = null;
        }

        float duration = Mathf.Max(0f, freeGamesMidPanelFadeDuration);
        freeGamesTouchdownFrameCanvasGroup.alpha = duration > 0f ? 0f : 1f;
        if (duration <= 0f) return;

        freeGamesTouchdownFrameFadeTween = freeGamesTouchdownFrameCanvasGroup
            .DOFade(1f, duration)
            .SetEase(Ease.OutSine)
            .SetLink(freeGamesTouchdownFrame, LinkBehaviour.KillOnDisable)
            .OnComplete(() => freeGamesTouchdownFrameFadeTween = null);
    }

    private void UpdateFreeGamesMidPresentation(bool rootActive, bool midActive)
    {
        bool isPortraitMode = IsPortraitMode();

        if (freeGamesMidPanel &&
            freeGamesMidPanel.transform is RectTransform midRect)
        {
            midRect.anchoredPosition = isPortraitMode
                ? new Vector2(810f, 340f)
                : Vector2.zero;

            // That offset is only for the spins-left banner. Undo it for the pom pom
            // celebration, which sits in the same panel but belongs over the reels.
            if (pomPomCelebration &&
                pomPomCelebration.transform is RectTransform celebrationRect &&
                celebrationRect.parent == midRect)
            {
                celebrationRect.anchoredPosition = -midRect.anchoredPosition;
            }
        }

        /*if (gameLogo)
        {
            gameLogo.SetActive(!(rootActive && midActive && isPortraitMode));
        }*/

        if (gameLogo)
        {
            gameLogo.SetActive(!(rootActive && midActive));
        }
    }

    internal void OnFreeSpinsStarted(int spins, double triggeringGameWin, bool resumeExisting = false)
    {
        OnFreeSpinsTriggered(spins, triggeringGameWin, resumeExisting);
    }

    internal void OnFreeSpinsTriggered(int spinsAwarded, double triggeringGameWin = 0, bool resumeExisting = false)
    {
        if (isWinTierOverlayActive)
            HideWinTierOverlay();

        SetBetControlsEnabled(false);
        CloseAutoPlayPanelImmediate();

        if (freeGamesFeaturePanel == null)
        {
            ShowUniversalWinPopup(WinPopupType.FreeSpinTrigger, 0, spinsAwarded, () =>
            {
                StartFreeSpinsSequence(spinsAwarded);
            });
            if (uwpAutoCloseCoroutine != null)
            {
                StopCoroutine(uwpAutoCloseCoroutine);
                uwpAutoCloseCoroutine = null;
            }
            return;
        }

        pendingFreeSpins = spinsAwarded;
        totalFreeSpinWin = 0;
        freeGamesTriggerWin = System.Math.Max(0, triggeringGameWin);
        freeGamesFeatureWin = 0;
        freeGamesHeldBalance = gameManager != null && gameManager.playerData != null
            ? gameManager.playerData.balance
            : 0;
        isFreeGamesFeatureActive = true;
        isFreeGamesEndScreenActive = false;
        isFreeGamesAmountAnimationComplete = false;
        isFreeGamesRetriggerStart = false;
        isFreeGamesAwaitingStartButton = false;


        if (freeGamesAmountTween != null)
        {
            freeGamesAmountTween.Kill();
            freeGamesAmountTween = null;
        }

        if (resumeExisting)
        {
            if (freeGamesStartAnnouncementCoroutine != null)
            {
                StopCoroutine(freeGamesStartAnnouncementCoroutine);
                freeGamesStartAnnouncementCoroutine = null;
            }

            ShowFreeGamesMidAwaitingStart();
            UpdateBalanceDisplay();
            Debug.Log($"[FreeGames] Restored server session to Mid with {spinsAwarded} games remaining. Waiting for START.");
            return;
        }

        SetFreeGamesPanelState(true, true, false, false);
        Debug.Log($"[FreeGames] Showing Start panel with {spinsAwarded} awarded spins.");

        // Keep Spin as a disabled status button during the announcement.
        // Mid reveals the Start button after the announcement finishes.
        SetSpinStopButtonStates(isSpinningState: false, isInteractable: false);
        SetButtonActive(wheelSpinButton2, wheelSpinButtonPortrait2, false);
        UpdateFreeGamesActionButtonsVisibility();

        UpdateFreeGamesRemainingSprite(spinsAwarded);
        UpdateBalanceDisplay();
        BeginFreeGamesStartAnnouncement();
    }

    internal void OnFreeSpinsRetriggered(int spinsAwarded)
    {
        SetBetControlsEnabled(false);

        if (freeGamesFeaturePanel == null)
        {
            ShowUniversalWinPopup(WinPopupType.FreeSpinTrigger, 0, spinsAwarded, () =>
            {
                gameManager.ContinueFreeSpinsAfterRetrigger();
            });
            if (uwpAutoCloseCoroutine != null)
            {
                StopCoroutine(uwpAutoCloseCoroutine);
                uwpAutoCloseCoroutine = null;
            }
            return;
        }

        pendingFreeSpins = spinsAwarded;
        totalFreeSpinsAwarded += spinsAwarded;
        isFreeGamesRetriggerStart = true;
        isFreeGamesEndScreenActive = false;
        isFreeGamesAwaitingStartButton = false;

        // Preserve the held balance, cumulative WIN, feature awards, and all
        // previously played free-game totals. Only switch the visible state.
        SetFreeGamesPanelState(true, true, false, false);
        Debug.Log($"[FreeGames] Retriggered {spinsAwarded} more games. Showing Start panel again.");

        // Retriggers use the same disabled Spin during their announcement.
        SetSpinStopButtonStates(isSpinningState: false, isInteractable: false);
        SetButtonActive(wheelSpinButton2, wheelSpinButtonPortrait2, false);
        UpdateFreeGamesActionButtonsVisibility();

        // Do not reveal the server's increased remaining count yet. It is
        // applied by ContinueFreeSpinsSequence after the player presses Start.
        UpdateBalanceDisplay();
        BeginFreeGamesStartAnnouncement();
    }

    private void BeginFreeGamesStartAnnouncement()
    {
        if (freeGamesStartAnnouncementCoroutine != null)
        {
            StopCoroutine(freeGamesStartAnnouncementCoroutine);
        }

        freeGamesStartAnnouncementCoroutine = StartCoroutine(FreeGamesStartAnnouncementSequence());
    }

    private IEnumerator FreeGamesStartAnnouncementSequence()
    {
        yield return new WaitForSeconds(Mathf.Max(0f, freeGamesStartDisplayDuration));
        freeGamesStartAnnouncementCoroutine = null;

        if (!isFreeGamesFeatureActive || isFreeGamesEndScreenActive || pendingFreeSpins <= 0)
        {
            yield break;
        }

        ShowFreeGamesMidAwaitingStart();
        gameManager?.PlayScatterFlip();
    }

    private void ShowFreeGamesMidAwaitingStart()
    {
        SetFreeGamesPanelState(true, false, true, false);
        isFreeGamesAwaitingStartButton = true;

        SetButtonActive(spinButton, spinButtonPortrait, false);
        SetButtonActive(stopButton, stopButtonPortrait, false);
        SetButtonActive(autoSpinStopButton, autoSpinStopButtonPortrait, false);
        SetButtonActive(wheelSpinButton2, wheelSpinButtonPortrait2, false);

        if (!isFreeGamesRetriggerStart)
        {
            totalFreeSpinsAwarded = Mathf.Max(0,
                gameManager.CurrentFreeGamesState?.totalSpins ?? pendingFreeSpins);
            initialFreeSpins = totalFreeSpinsAwarded;
            UpdateFreeSpinCount(gameManager.freeSpinsUsed, totalFreeSpinsAwarded);
            double runningWin = GetRunningFreeGamesWin();
            UpdateWinDisplay(runningWin, GetWinDecimalPlaces(runningWin));
        }

        UpdateFreeGamesActionButtonsVisibility();
        Debug.Log("[FreeGames] Mid panel ready. Waiting for START before requesting free games.");
    }

    private void OnFreeGamesStartButtonClicked(bool playButtonSound = true)
    {
        if (!isFreeGamesFeatureActive ||
            isFreeGamesEndScreenActive ||
            !isFreeGamesAwaitingStartButton ||
            pendingFreeSpins <= 0) return;

        if (playButtonSound)
            AudioManager.Instance?.PlayButton();
        int spinsToStart = pendingFreeSpins;
        bool resumeAfterRetrigger = isFreeGamesRetriggerStart;
        pendingFreeSpins = 0;
        isFreeGamesRetriggerStart = false;
        isFreeGamesAwaitingStartButton = false;
        SetButtonActive(freeGamesStartButtonLandscape, freeGamesStartButtonPortrait, false);
        SetButtonActive(wheelSpinButton2, wheelSpinButtonPortrait2, false);

        if (resumeAfterRetrigger)
        {
            ContinueFreeSpinsSequence();
        }
        else
        {
            StartFreeSpinsSequence(spinsToStart);
        }
    }

    private void StartFreeSpinsSequence(int spinsAwarded)
    {
        totalFreeSpinWin = 0;
        totalFreeSpinsAwarded = Mathf.Max(0, gameManager.CurrentFreeGamesState?.totalSpins ?? spinsAwarded);
        initialFreeSpins = totalFreeSpinsAwarded;
        
        SetFreeGamesPanelState(true, false, true, false);
        Debug.Log("[FreeGames] START pressed. Beginning automatic free games from Mid.");
        UpdateFreeSpinCount(gameManager.freeSpinsUsed, totalFreeSpinsAwarded);
        double runningWin = GetRunningFreeGamesWin();
        UpdateWinDisplay(runningWin, GetWinDecimalPlaces(runningWin));

        // Show Spin as a disabled status indicator while free games run.
        SetSpinStopButtonStates(isSpinningState: false, isInteractable: false);
        gameManager.StartFirstFreeSpin();
    }

    private void ContinueFreeSpinsSequence()
    {
        SetFreeGamesPanelState(true, false, true, false);
        Debug.Log("[FreeGames] START pressed after retrigger. Resuming Mid without resetting the accumulated WIN.");
        UpdateFreeSpinCount(gameManager.freeSpinsUsed, totalFreeSpinsAwarded);

        // Keep the cumulative bottom-bar WIN exactly where the previous spin
        // finished and resume automatic games with the normal disabled Spin.
        SetSpinStopButtonStates(isSpinningState: false, isInteractable: false);
        gameManager.ContinueFreeSpinsAfterRetrigger();
    }

    internal void OnFreeSpinsEnded(double serverTotalRoundWin, int serverTotalSpinsUsed)
    {
        SetBetControlsEnabled(false);
        initialFreeSpins = 0;
        totalFreeSpinsAwarded = 0;

        if (freeGamesFeaturePanel == null)
        {
            ShowUniversalWinPopup(WinPopupType.FreeSpinComplete, serverTotalRoundWin, 0, () =>
            {
                StartCoroutine(EndFreeSpinsTransitionSequence());
            });
            if (uwpAutoCloseCoroutine != null)
            {
                StopCoroutine(uwpAutoCloseCoroutine);
                uwpAutoCloseCoroutine = null;
            }
            return;
        }

        ShowFreeGamesEndScreen(serverTotalRoundWin);
    }

    private void ShowFreeGamesEndScreen(double freeSpinWin)
    {
        freeSpinWin = System.Math.Max(0, freeSpinWin);
        isFreeGamesEndScreenActive = true;
        isFreeGamesAmountAnimationComplete = false;
        isFreeGamesAwaitingStartButton = false;
        isSpecialWinActive = true;

        if (freeGamesStartAnnouncementCoroutine != null)
        {
            StopCoroutine(freeGamesStartAnnouncementCoroutine);
            freeGamesStartAnnouncementCoroutine = null;
        }
        SetFreeGamesPanelState(true, false, false, true);
        Debug.Log("[FreeGames] Showing End with the existing BlackFilm and BrokenGlass.");

        SetButtonActive(spinButton, spinButtonPortrait, false);
        SetButtonActive(stopButton, stopButtonPortrait, false);
        SetButtonActive(autoSpinStopButton, autoSpinStopButtonPortrait, false);
        SetButtonActive(wheelSpinButton2, wheelSpinButtonPortrait2, false);

        SetBetControlsEnabled(false);
        SetButtonInteractable(settingsOpenButton, settingsOpenButtonPortrait, false);

        // The existing bottom-bar Take stays visible while the amounts count up.
        UpdateFreeGamesActionButtonsVisibility();

        // Game Win belongs to the base-game spin that triggered Free Games.
        // Feature Win contains everything won during the free-game session.
        ServerFreeGamesState state = gameManager?.CurrentFreeGamesState;
        double gameWin = System.Math.Max(0, state?.gameWin ?? freeGamesTriggerWin);
        double featureWin = System.Math.Max(0, state?.featureWin ?? state?.totalWinCash
            ?? (freeSpinWin + freeGamesFeatureWin));
        double totalWin = System.Math.Max(0, state?.totalWin ?? (gameWin + featureWin));
        SetFreeGamesEndAmounts(0, 0, 0);

        if (freeGamesAmountTween != null) freeGamesAmountTween.Kill();
        float amountDuration = Mathf.Max(0.01f, freeGamesAmountCountDuration);

        Sequence amounts = DOTween.Sequence();
        amounts.Append(DOVirtual.Float(0f, 1f, amountDuration, progress =>
            SetFreeGamesEndAmounts(gameWin * progress, 0, 0))
            .SetEase(Ease.Linear));
        amounts.Append(DOVirtual.Float(0f, 1f, amountDuration, progress =>
            SetFreeGamesEndAmounts(gameWin, featureWin * progress, 0))
            .SetEase(Ease.Linear));
        amounts.Append(DOVirtual.Float(0f, 1f, amountDuration, progress =>
            SetFreeGamesEndAmounts(gameWin, featureWin, totalWin * progress))
            .SetEase(Ease.Linear));
        amounts.OnComplete(() =>
        {
            SetFreeGamesEndAmounts(gameWin, featureWin, totalWin);
            freeGamesAmountTween = null;
            CompleteFreeGamesSummary();
        });
        freeGamesAmountTween = amounts;
    }

    private void CompleteFreeGamesSummary()
    {
        isFreeGamesAmountAnimationComplete = true;
        UpdateFreeGamesActionButtonsVisibility();
    }

    private void SetFreeGamesEndAmounts(double gameWin, double featureWin, double totalWin)
    {
        if (freeGamesGameWinSpriteText) freeGamesGameWinSpriteText.text = FormatSpriteAmount(gameWin);
        if (freeGamesFeatureWinSpriteText) freeGamesFeatureWinSpriteText.text = FormatSpriteAmount(featureWin);
        if (freeGamesTotalWinSpriteText) freeGamesTotalWinSpriteText.text = FormatSpriteAmount(totalWin);
    }

    private void OnFreeGamesTakeButtonClicked()
    {
        if (!isFreeGamesEndScreenActive || !isFreeGamesAmountAnimationComplete) return;

        AudioManager.Instance?.PlayTakeButton();
        AudioManager.Instance?.PlayMainBg();   // the free spins music plays until TAKE
        if (freeGamesAmountTween != null)
        {
            freeGamesAmountTween.Kill();
            freeGamesAmountTween = null;
        }
        SetButtonInteractable(freeGamesTakeButtonLandscape, freeGamesTakeButtonPortrait, false);
        SetButtonActive(freeGamesTakeButtonLandscape, freeGamesTakeButtonPortrait, false);

        isFreeGamesEndScreenActive = false;
        isFreeGamesFeatureActive = false;
        isFreeGamesAmountAnimationComplete = false;
        isSpecialWinActive = false;
        isFreeGamesRetriggerStart = false;
        isFreeGamesAwaitingStartButton = false;
        freeGamesTriggerWin = 0;
        pendingFreeSpins = 0;

        // The server has already credited every free-game result. Reveal that
        // authoritative final balance now instead of adding the win a second time.
        if (gameManager != null && gameManager.playerData != null)
        {
            AnimateBalanceUpdate(gameManager.playerData.balance, freeGamesHeldBalance);
        }

        // Show the normal bottom bar. Spin stays greyed out until the fade is finished.
        UpdateWinDisplay(0);
        SetSpinStopButtonStates(isSpinningState: false, isInteractable: false);
        StartCoroutine(ReturnToNormalGameSequence());
    }

    /// <summary>Fades the free games out, resets the reels while hidden, then fades the normal game in.</summary>
    private IEnumerator ReturnToNormalGameSequence()
    {
        const float hiddenTime = 0.3f;
        List<CanvasGroup> groups = new List<CanvasGroup>();
        AddFadeGroup(groups, freeGamesFeaturePanel);          // parent holds the reels and the free games panel
        AddFadeGroup(groups, freeGamesTakeButtonLandscape);   // parent is the bottom bar
        AddFadeGroup(groups, freeGamesTakeButtonPortrait);

        foreach (CanvasGroup group in groups) group.blocksRaycasts = false;
        yield return FadeGroups(groups, 1f, 0f);

        SetFreeGamesPanelState(false, false, false, false);
        gameManager?.ShowNormalReels();
        yield return new WaitForSeconds(hiddenTime);

        yield return FadeGroups(groups, 0f, 1f);
        foreach (CanvasGroup group in groups) group.blocksRaycasts = true;

        FinishFreeSpinsImmediately();
    }

    private static void AddFadeGroup(List<CanvasGroup> groups, Object child)
    {
        Transform childTransform = child is GameObject childObject ? childObject.transform : (child as Component)?.transform;
        if (childTransform == null || childTransform.parent == null) return;

        GameObject target = childTransform.parent.gameObject;
        if (!target.TryGetComponent(out CanvasGroup group)) group = target.AddComponent<CanvasGroup>();
        if (!groups.Contains(group)) groups.Add(group);
    }

    private IEnumerator FadeGroups(List<CanvasGroup> groups, float from, float to)
    {
        float elapsed = 0f;
        while (elapsed < freeGamesExitFadeDuration)
        {
            float alpha = Mathf.Lerp(from, to, elapsed / freeGamesExitFadeDuration);
            foreach (CanvasGroup group in groups) group.alpha = alpha;
            elapsed += Time.deltaTime;
            yield return null;
        }
        foreach (CanvasGroup group in groups) group.alpha = to;
    }

    private void FinishFreeSpinsImmediately()
    {
        gameManager?.CompleteFreeSpinPresentation();

        // The reels have already faded in, so no black-film transition is needed.
        if (transitionBackFilm != null)
        {
            transitionBackFilm.DOKill();
            transitionBackFilm.alpha = 0f;
            transitionBackFilm.gameObject.SetActive(false);
        }

        UpdateWinDisplay(0);
        SetSpinStopButtonStates(isSpinningState: false, isInteractable: true);
        SetButtonInteractable(settingsOpenButton, settingsOpenButtonPortrait, true);
        SetBetControlsEnabled(true);

        if (gameManager != null && gameManager.ShouldResumeAutoPlay())
        {
            gameManager.ResumeAutoPlay();
        }
    }

    private IEnumerator EndFreeSpinsTransitionSequence()
    {
        AudioManager.Instance?.PlayMainBg();

        // 1. Fade in back film
        if (transitionBackFilm != null)
        {
            transitionBackFilm.gameObject.SetActive(true);
            transitionBackFilm.alpha = 0f;
            yield return transitionBackFilm.DOFade(1f, 0.5f).WaitForCompletion();
            yield return new WaitForSeconds(0.2f);
        }

        // 2. Setup main slot UI state behind back film
        // Reset win display for base game after free spins end
        UpdateWinDisplay(0);

        gameManager?.ShowNormalReels();
        gameManager?.CompleteFreeSpinPresentation();
        SetSpinStopButtonStates(isSpinningState: false, isInteractable: true);
        SetButtonInteractable(settingsOpenButton, settingsOpenButtonPortrait, true);
        SetBetControlsEnabled(true);

        // 3. Fade out back film
        if (transitionBackFilm != null)
        {
            yield return transitionBackFilm.DOFade(0f, 0.5f).WaitForCompletion();
            transitionBackFilm.gameObject.SetActive(false);
        }

        // 4. Resume autoplay if it was active before free spins and has leftover rounds
        if (gameManager != null && gameManager.ShouldResumeAutoPlay())
        {
            gameManager.ResumeAutoPlay();
        }
    }

    internal void UpdateFreeSpinCount(int playedSpins, int totalSpins = -1)
    {
        if (totalSpins > 0)
        {
            totalFreeSpinsAwarded = totalSpins;
        }

        int remaining = gameManager != null && gameManager.isInFreeSpins
            ? gameManager.freeSpinsRemaining
            : Mathf.Max(0, totalFreeSpinsAwarded - playedSpins);
        UpdateFreeGamesRemainingSprite(remaining);
    }

    private void UpdateFreeGamesRemainingSprite(int remaining)
    {
        if (freeGamesRemainingSpriteText)
        {
            freeGamesRemainingSpriteText.text = FormatSpriteInteger(Mathf.Max(0, remaining));
        }
    }

    private string FormatSpriteInteger(int value)
    {
        return FormatSpriteCharacters(Mathf.Max(0, value).ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    private string FormatSpriteAmount(double amount)
    {
        string fixedAmount = System.Math.Max(0, amount).ToString(
            "0.00",
            System.Globalization.CultureInfo.InvariantCulture);
        return FormatSpriteCharacters(fixedAmount);
    }

    private string FormatSpriteCharacters(string value)
    {
        System.Text.StringBuilder builder = new System.Text.StringBuilder(value.Length * 10);
        foreach (char character in value)
        {
            if (character >= '0' && character <= '9')
            {
                builder.Append("<sprite=").Append(character - '0').Append('>');
            }
            else if (character == '.')
            {
                // NUMBERS 2 uses sprite index 10 for the decimal point.
                builder.Append("<sprite=10>");
            }
        }
        return builder.ToString();
    }

    #endregion

    #region Expand / Shrink

    private void InitializeExpandShrink()
    {
        SetExpandShrinkButtons(isExpanded: false);
    }

    private void OnExpand()
    {
        isExpanded = true;
        jsFunctCalls?.RequestExpandGame();
        SetExpandShrinkButtons(isExpanded: true);
    }

    private void OnShrink()
    {
        isExpanded = false;
        jsFunctCalls?.RequestShrinkGame();
        SetExpandShrinkButtons(isExpanded: false);
    }

    private void SetExpandShrinkButtons(bool isExpanded)
    {
        SetButtonActive(expandButton, expandButtonPortrait, !isExpanded);
        SetButtonActive(shrinkButton, shrinkButtonPortrait, isExpanded);
    }

    private void RegisterFullscreenListener()
    {
        jsFunctCalls?.RegisterFullscreenListener(gameObject.name);
    }

    internal void OnFullscreenChanged(string isFullscreen)
    {
        bool newExpandedState = isFullscreen == "1";
        Debug.Log($"[UI] OnFullscreenChanged callback: isFullscreen={isFullscreen}, newState={newExpandedState}");

        if (isExpanded != newExpandedState)
        {
            isExpanded = newExpandedState;
            SetExpandShrinkButtons(isExpanded);
            Debug.Log($"[UI] Button states synced to fullscreen: {(isExpanded ? "EXPANDED" : "SHRINK")}");
        }
    }
    
    #endregion

    #region Popup Animations (Generic)

    private void AnimatePopupOpen(RectTransform popupRect)
    {
        if (!popupRect) return;
        popupRect.localScale = Vector3.zero;
        popupRect.DOScale(1.4f, 0.3f).SetEase(Ease.OutBack);
    }

    private void AnimatePopupClose(RectTransform popupRect, System.Action onComplete)
    {
        if (!popupRect) return;

        AudioManager.Instance?.PlayPopupClose();

        Sequence closeSeq = DOTween.Sequence();
        closeSeq.Append(popupRect.DOScale(1.1f, 0.1f));
        closeSeq.Append(popupRect.DOScale(0f, 0.2f).SetEase(Ease.InBack));
        closeSeq.OnComplete(() =>
        {
            popupRect.localScale = new Vector3(1.4f, 1.4f, 1.4f);
            onComplete?.Invoke();
        });
    }

    #endregion

    #region Display Updates

    internal void UpdatePingDisplay(int pingMs)
    {
        SetTMPText(pingText, pingTextPortrait, $"{pingMs} ms");
    }

    internal void UpdatePingDisplay(string content)
    {
        SetTMPText(pingText, pingTextPortrait, content);
    }

    internal void UpdateJackpotDisplay(JackpotValues values)
    {
        if (values == null) return;

        SetTMPText(grandJackpotText, grandJackpotTextPortrait, FormatJackpotValue(values.grandJackpot));
        SetTMPText(majorJackpotText, majorJackpotTextPortrait, FormatJackpotValue(values.majorJackpot));
        SetTMPText(minorJackpotText, minorJackpotTextPortrait, FormatJackpotValue(values.minorJackpot));
        SetTMPText(miniJackpotText, miniJackpotTextPortrait, FormatJackpotValue(values.miniJackpot));
    }

    private string FormatJackpotValue(string val)
    {
        if (string.IsNullOrEmpty(val)) return "$0.00";
        return val.StartsWith("$") ? val : "$" + val;
    }

    internal void UpdateBalanceDisplay()
    {
        double balanceToDisplay = isFreeGamesFeatureActive
            ? freeGamesHeldBalance
            : gameManager.playerData.balance;
        SetTMPText(balanceText, balanceTextPortrait, "BALANCE : " + FormatAmount(balanceToDisplay));
    }

    private void UpdateWinDisplay(double amount, int? decimalPlaces = null)
    {
        if (decimalPlaces.HasValue)
        {
            currentWinDecimalPlaces = Mathf.Clamp(decimalPlaces.Value, 0, 3);
        }

        currentWinDisplayValue = amount;
        if (winAmountText) winAmountText.text = FormatWinAmount(amount, currentWinDecimalPlaces);
        if (winAmountTextPortrait) winAmountTextPortrait.text = "WIN " + FormatWinAmount(amount, currentWinDecimalPlaces);

        bool showWinText = amount > 0 || (gameManager != null && gameManager.isInFreeSpins);

        if (showWinText)
        {
            SetGameObjectActive(goodLuckObject, goodLuckObjectPortrait, false);
            SetGameObjectActive(winTextObject, winTextObjectPortrait, true);
        }
        else
        {
            SetGameObjectActive(goodLuckObject, goodLuckObjectPortrait, true);
            SetGameObjectActive(winTextObject, winTextObjectPortrait, false);
        }
    }

    private void AnimateBalanceUpdate(double newBalance, double startBalance = -1f, float durationOverride = -1f)
    {
        if (balanceTween != null) balanceTween.Kill();
        hasOptimisticBalance = false;
        double balanceToDisplay = isFreeGamesFeatureActive ? freeGamesHeldBalance : newBalance;
        SetTMPText(balanceText, balanceTextPortrait, "BALANCE : " + FormatAmount(balanceToDisplay));
    }

    private void AnimateWinUpdate(double targetWin, float duration = 0.8f)
    {
        if (winTween != null) winTween.Kill();

        targetWin = System.Math.Max(0, targetWin);
        int targetDecimalPlaces = GetWinDecimalPlaces(targetWin);
        currentWinDecimalPlaces = targetDecimalPlaces;
        double startWin = currentWinDisplayValue;
        if (duration <= 0f || System.Math.Abs(targetWin - startWin) < 0.000001d)
        {
            UpdateWinDisplay(targetWin, targetDecimalPlaces);
            winTween = null;
            return;
        }

        winTween = DOTween.To(
                () => currentWinDisplayValue,
                value => UpdateWinDisplay(value, targetDecimalPlaces),
                targetWin,
                duration)
            .SetEase(Ease.OutCubic)
            .OnComplete(() =>
            {
                UpdateWinDisplay(targetWin, targetDecimalPlaces);
                winTween = null;
            });
    }

    #endregion

    #region Helper Methods

    private string FormatAmount(double amount)
    {
        return amount.ToString("0.###");
    }

    private string FormatWinAmount(double amount, int decimalPlaces)
    {
        string format = decimalPlaces > 0
            ? "0." + new string('0', decimalPlaces)
            : "0";
        return amount.ToString(format, System.Globalization.CultureInfo.InvariantCulture);
    }

    private int GetWinDecimalPlaces(double amount)
    {
        double rounded = System.Math.Round(System.Math.Abs(amount), 3);
        string value = rounded.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
        int decimalPoint = value.IndexOf('.');
        return decimalPoint >= 0 ? value.Length - decimalPoint - 1 : 0;
    }

    private double GetRunningFreeGamesWin()
    {
        ServerFreeGamesState state = gameManager?.CurrentFreeGamesState;
        if (state?.totalWin != null)
            return System.Math.Max(0, state.totalWin.Value);

        double freeGamesWin = gameManager != null ? gameManager.CurrentFreeSpinWin : 0;
        return System.Math.Max(0, freeGamesTriggerWin + freeGamesWin + freeGamesFeatureWin);
    }

    private void SetBetControlsEnabled(bool enabled)
    {
        bool allowChanges = enabled && !FreeSpinControlsLocked;
        SetButtonInteractable(betPlusButton, betPlusButtonPortrait, allowChanges);
        SetButtonInteractable(betMinusButton, betMinusButtonPortrait, allowChanges);
    }

    #endregion

    #region Dynamic Game Rules Updates

    private void UpdateGameRulesDynamicTexts()
    {
        if (gameManager.gameConfig == null) return;

        if (totalLineCountText != null)
        {
            totalLineCountText.text = gameManager.gameConfig.paylineCount.ToString();
        }
        if (totalLineCountTextPortrait != null)
        {
            totalLineCountTextPortrait.text = gameManager.gameConfig.paylineCount.ToString();
        }

        if (gameRulesPanel == null || gameManager.gameConfig.symbols == null) return;

        GameConfig config = gameManager.gameConfig;
        foreach (KeyValuePair<string, int> entry in InfoPagePayoutTexts)
            SetInfoPageText(entry.Key, InfoPageText.Payouts(config, entry.Value));

        SetInfoPageText(InfoPageBallWildText, InfoPageText.Descriptions(config, 0));
        SetInfoPageText(InfoPageTouchdownText, InfoPageText.Descriptions(config, 12, 13));
        SetInfoPageText(InfoPageScatterText, InfoPageText.Descriptions(config, 14, 15));
        SetInfoPageText(InfoPageLinesTitle, $"{config.paylineCount} LINES TO WIN\nWhat are line wins?", false);
        SetInfoPageText(InfoPageLinesText, "Line wins awarded for\nleft to right adjacent\nsymbols on a win line", false);
    }

    /// <summary>Shows the server's text. Keeps the typed one when the server sent nothing.</summary>
    private void SetInfoPageText(string textPath, string value, bool wrap = true)
    {
        if (string.IsNullOrWhiteSpace(value)) return;

        Transform target = gameRulesPanel.transform.Find(InfoPageContentPath + textPath);
        if (target != null && target.TryGetComponent(out TMP_Text text))
        {
            text.text = value;
            if (!wrap) text.textWrappingMode = TextWrappingModes.NoWrap;   // has its own line breaks
        }
        else
            Debug.LogWarning($"[InfoPage] Text '{textPath}' was not found. Was it renamed or moved?", this);
    }

    #endregion

    #region Cleanup

    private void OnDestroy()
    {
        StopPortraitJackpotIconAnimations(true);
        if (balanceTween != null) balanceTween.Kill();
        if (winTween != null) winTween.Kill();
        if (freeGamesAmountTween != null) freeGamesAmountTween.Kill();
        DOTween.KillAll();
    }

    #endregion

    #region Connection Popup Management

    private void OnExitButtonPressed()
    {
        if (popupManager != null)
        {
            popupManager.ShowExitGamePopup();
        }
        else if (gameManager != null)
        {
            gameManager.ExitGame();
        }
    }

    #endregion

    #region Bonus Game

    internal void TriggerUSpinBonus(USpinResultData resultData, System.Action onComplete)
    {
        StartCoroutine(USpinBonusSequence(resultData, onComplete));
    }

    private bool wheelSpinTriggered = false;

    private void OnWheelOrFreeGamesStartButtonClicked()
    {
        if (isFreeGamesFeatureActive && !isFreeGamesEndScreenActive && pendingFreeSpins > 0)
        {
            OnFreeGamesStartButtonClicked();
            return;
        }

        OnWheelSpinClicked();
    }

    private void OnWheelSpinClicked()
    {
        if (wheelSpinTriggered) return;
        wheelSpinTriggered = true;
        SetButtonInteractable(wheelSpinButton, wheelSpinButtonPortrait, false);
        SetButtonInteractable(wheelSpinButton2, wheelSpinButtonPortrait2, false);
        SetButtonActive(wheelSpinButton2, wheelSpinButtonPortrait2, false);
    }

    private IEnumerator USpinBonusSequence(USpinResultData resultData, System.Action onComplete)
    {
        // 1. Fade in back film
        if (transitionBackFilm != null)
        {
            transitionBackFilm.gameObject.SetActive(true);
            transitionBackFilm.alpha = 0f;
            yield return transitionBackFilm.DOFade(1f, 0.5f).WaitForCompletion();
            yield return new WaitForSeconds(0.5f);
        }
        
        // 2. Open spin wheel screen
        wheelSpinTriggered = false;
        if (wheelScreen) wheelScreen.SetActive(true);
        StartWheelBonusEffects();
        
        // Hide normal spin/stop buttons, show wheel spin button
        SetSpinStopButtonStates(isSpinningState: false, isInteractable: false);
        SetButtonActive(spinButton, spinButtonPortrait, false);
        SetButtonActive(autoSpinStopButton, autoSpinStopButtonPortrait, false);
        SetButtonActive(wheelSpinButton, wheelSpinButtonPortrait, true);
        SetButtonInteractable(wheelSpinButton, wheelSpinButtonPortrait, true);
        UpdateNewWheelSpinButtonsVisibility();
        SetButtonInteractable(wheelSpinButton2, wheelSpinButtonPortrait2, true);

        // 3. Fade out back film
        if (transitionBackFilm != null)
        {
            yield return transitionBackFilm.DOFade(0f, 0.5f).WaitForCompletion();
            transitionBackFilm.gameObject.SetActive(false);
        }

        // 4. Wait for user to click wheel spin
        yield return new WaitUntil(() => wheelSpinTriggered);

        // No controller-driven wheel animation is used here.
        yield return new WaitForSeconds(0.5f);

        // 6. Handle the two possibilities
        if (resultData.type == "FREE_GAMES")
        {
            // Show freespin trigger popup BEFORE backfilm transition
            bool takePressed = false;
            ShowUniversalWinPopup(WinPopupType.FreeSpinTrigger, 0, resultData.freeGamesAwarded, () =>
            {
                takePressed = true;
            });
            yield return new WaitUntil(() => takePressed);

            // Blackfilm transition fade in to cover the screen
            if (transitionBackFilm != null)
            {
                transitionBackFilm.gameObject.SetActive(true);
                transitionBackFilm.alpha = 0f;
                yield return transitionBackFilm.DOFade(1f, 0.5f).WaitForCompletion();
                yield return new WaitForSeconds(0.5f);
            }
            
            // Turn off wheel screen behind blackfilm
            StopWheelBonusEffects();
            if (wheelScreen) wheelScreen.SetActive(false);
            
            // Setup free spin mode/UI behind blackfilm
            if (gameManager != null)
            {
                if (gameManager.isInFreeSpins)
                {
                    gameManager.freeSpinsRemaining += resultData.freeGamesAwarded;
                    int updatedTotalSpins = totalFreeSpinsAwarded + resultData.freeGamesAwarded;
                    UpdateFreeSpinCount(gameManager.freeSpinsUsed, updatedTotalSpins);
                }
                else
                {
                    if (gameManager.isAutoPlaying)
                    {
                        int prevTotal = gameManager.autoPlayTotalRounds;
                        int prevRemaining = gameManager.autoPlayRemainingRounds;
                        gameManager.StopAutoPlay();
                        gameManager.wasAutoPlayingBeforeFreeSpins = true;
                        gameManager.savedAutoPlayTotalRounds = prevTotal;
                        gameManager.savedAutoPlayRemainingRounds = (prevTotal != -1) ? (prevRemaining - 1) : -1;
                    }

                    gameManager.isInFreeSpins = true;
                    gameManager.freeSpinsRemaining = resultData.freeGamesAwarded;
                    gameManager.freeSpinsUsed = 0;
                    initialFreeSpins = resultData.freeGamesAwarded;
                    totalFreeSpinsAwarded = resultData.freeGamesAwarded;
                    
                    UpdateFreeSpinCount(0, resultData.freeGamesAwarded);
                    UpdateWinDisplay(0);
                    
                    SetSpinStopButtonStates(isSpinningState: true, isInteractable: false);
                    SetBetControlsEnabled(false);
                    SetButtonInteractable(settingsOpenButton, settingsOpenButtonPortrait, true);

                    if (gameManager.lastResult != null && gameManager.lastResult.freeSpinData != null)
                    {
                        gameManager.lastResult.freeSpinData.isTriggered = false;
                    }
                }
            }

            // Blackfilm transition fade out revealing free spin setup
            if (transitionBackFilm != null)
            {
                yield return transitionBackFilm.DOFade(0f, 0.5f).WaitForCompletion();
                transitionBackFilm.gameObject.SetActive(false);
            }
        }
        else // MULTIPLIER / CREDITS
        {
            if (gameManager != null && gameManager.isInFreeSpins)
            {
                freeGamesFeatureWin += System.Math.Max(0, resultData.winInCash);
            }

            bool takePressed = false;
            ShowUniversalWinPopup(WinPopupType.RegularWin, resultData.winInCash, 0, () =>
            {
                takePressed = true;
            });
            yield return new WaitUntil(() => takePressed);

            if (gameManager != null && gameManager.lastResult != null)
            {
                double prevBalance = gameManager.playerData.balance;
                gameManager.playerData.balance += resultData.winInCash;

                double targetWin = gameManager.isInFreeSpins
                    ? GetRunningFreeGamesWin()
                    : gameManager.lastResult.winAmount + resultData.winInCash;
                AnimateWinUpdate(targetWin);
                AnimateBalanceUpdate(gameManager.playerData.balance, prevBalance);
            }
            
            if (transitionBackFilm != null)
            {
                transitionBackFilm.gameObject.SetActive(true);
                transitionBackFilm.alpha = 0f;
                yield return transitionBackFilm.DOFade(1f, 0.5f).WaitForCompletion();
                yield return new WaitForSeconds(0.5f);
            }
            
            StopWheelBonusEffects();
            if (wheelScreen) wheelScreen.SetActive(false);
            
            if (transitionBackFilm != null)
            {
                yield return transitionBackFilm.DOFade(0f, 0.5f).WaitForCompletion();
                transitionBackFilm.gameObject.SetActive(false);
            }
        }

        SetButtonActive(wheelSpinButton, wheelSpinButtonPortrait, false);
        SetButtonActive(wheelSpinButton2, wheelSpinButtonPortrait2, false);
        if (gameManager == null || !gameManager.isInFreeSpins)
        {
            if (gameManager != null && gameManager.isAutoPlaying)
            {
                OnAutoPlayStarted();
            }
            else
            {
                SetSpinStopButtonStates(isSpinningState: false, isInteractable: true);
            }
        }
        else
        {
            SetSpinStopButtonStates(isSpinningState: true, isInteractable: false);
        }

        onComplete?.Invoke();
    }

    #endregion

    #region Universal Win Popup

    internal void ShowUniversalWinPopup(WinPopupType type, double winAmount, int freeSpinCount = 0, System.Action onTakePressed = null)
    {
        if (universalWinPopup == null) return;
        if (popupManager == null)
        {
            Debug.LogError("[UIManager] PopupManager must be assigned to show the universal win popup.", this);
            return;
        }

        if (isWinTierOverlayActive)
            HideWinTierOverlay();

        popupManager.SetUniversalWinPopupLayerActive(true);
        StopWinTierAnimation();
        isWinTierOverlayActive = false;
        if (winTierAnimationGraphic != null)
            winTierAnimationGraphic.raycastTarget = true;
        isSpecialWinActive = true;
        universalWinPopupCallback = onTakePressed;

        if (uwpWinTween != null)
        {
            uwpWinTween.Kill();
            uwpWinTween = null;
        }

        if (uwpCongratulationsTitle) uwpCongratulationsTitle.SetActive(false);
        if (uwpYouWonSubtitle) uwpYouWonSubtitle.SetActive(false);
        if (uwpWinAmountText) uwpWinAmountText.gameObject.SetActive(false);
        if (uwpFreeSpinCountText) uwpFreeSpinCountText.gameObject.SetActive(false);
        if (uwpFreeSpinObject) uwpFreeSpinObject.SetActive(false);

        switch (type)
        {
            case WinPopupType.FreeSpinTrigger:
                if (uwpBannerImage && freeSpinBannerSprite) uwpBannerImage.sprite = freeSpinBannerSprite;
                if (uwpCongratulationsTitle) uwpCongratulationsTitle.SetActive(true);
                if (uwpYouWonSubtitle) uwpYouWonSubtitle.SetActive(true);
                if (uwpFreeSpinCountText)
                {
                    uwpFreeSpinCountText.gameObject.SetActive(true);
                    uwpFreeSpinCountText.text = freeSpinCount.ToString();
                }
                if (uwpFreeSpinObject) uwpFreeSpinObject.SetActive(true);
                break;

            case WinPopupType.RegularWin:
                if (uwpBannerImage && bigWinBannerSprite) uwpBannerImage.sprite = bigWinBannerSprite;
                if (uwpCongratulationsTitle) uwpCongratulationsTitle.SetActive(true);
                if (uwpYouWonSubtitle) uwpYouWonSubtitle.SetActive(true);
                if (uwpWinAmountText)
                {
                    uwpWinAmountText.gameObject.SetActive(true);
                    uwpWinAmountText.text = FormatAmount(winAmount);
                }
                break;

            case WinPopupType.MoneyBagCollect:
                if (uwpBannerImage && bigWinBannerSprite) uwpBannerImage.sprite = bigWinBannerSprite;
                if (uwpCongratulationsTitle) uwpCongratulationsTitle.SetActive(true);
                if (uwpYouWonSubtitle) uwpYouWonSubtitle.SetActive(true);
                if (uwpWinAmountText)
                {
                    uwpWinAmountText.gameObject.SetActive(true);
                    uwpWinAmountText.text = FormatAmount(winAmount);
                }
                break;

            case WinPopupType.FreeSpinComplete:
                if (uwpBannerImage && freeSpinCompleteBannerSprite) uwpBannerImage.sprite = freeSpinCompleteBannerSprite;
                if (uwpCongratulationsTitle) uwpCongratulationsTitle.SetActive(true);
                if (uwpYouWonSubtitle) uwpYouWonSubtitle.SetActive(true);
                if (uwpWinAmountText)
                {
                    uwpWinAmountText.gameObject.SetActive(true);
                    uwpWinAmountText.text = FormatAmount(winAmount);
                }
                break;
        }

        if (uwpWinAmountText)
        {
            RectTransform winAmountRect = uwpWinAmountText.GetComponent<RectTransform>();
            if (winAmountRect != null)
            {
                Vector2 pos = winAmountRect.anchoredPosition;
                pos.y = -90f;
                winAmountRect.anchoredPosition = pos;
            }
        }

        SetSpinStopButtonStates(isSpinningState: false, isInteractable: false);

        SetButtonActive(uwpTakeButton, uwpTakeButtonPortrait, true);
        SetButtonInteractable(uwpTakeButton, uwpTakeButtonPortrait, true);

        universalWinPopup.transform.SetAsLastSibling();
        universalWinPopup.SetActive(true);
        StartWinPopupConfetti();
        if (universalWinPopupRect)
        {
            universalWinPopupRect.localScale = Vector3.zero;
            Sequence openSeq = DOTween.Sequence();
            openSeq.Append(universalWinPopupRect.DOScale(1.2f, 0.5f).SetEase(Ease.OutCubic));
            openSeq.Append(universalWinPopupRect.DOScale(1f, 0.3f).SetEase(Ease.InOutSine));
        }

        if (starFountain != null) starFountain.PlayStarBurst();

        AnimateUniversalWinAmount(winAmount);

        if (uwpAutoCloseCoroutine != null) StopCoroutine(uwpAutoCloseCoroutine);
        uwpAutoCloseCoroutine = StartCoroutine(AutoCloseUniversalWinPopup());
    }

    private void AnimateUniversalWinAmount(double winAmount)
    {
        if (uwpWinAmountText == null || !uwpWinAmountText.gameObject.activeSelf || winAmount <= 0)
            return;

        int decimals = GetDecimalPlaces(winAmount);
        string formatStr = decimals > 0 ? "0." + new string('0', decimals) : "0";
        uwpWinAmountText.text = FormatUniversalWinAmountText(0, formatStr);

        const float countUpDuration = 1.0f;
        uwpWinTween = DOVirtual.Float(0f, (float)winAmount, countUpDuration, value =>
        {
            if (uwpWinAmountText != null)
                uwpWinAmountText.text = FormatUniversalWinAmountText(value, formatStr);
        }).OnComplete(() =>
        {
            if (uwpWinAmountText != null)
                uwpWinAmountText.text = FormatUniversalWinAmountText(winAmount, formatStr);
            uwpWinTween = null;
        });
    }

    private string FormatUniversalWinAmountText(double amount, string format)
    {
        string value = amount.ToString(format, System.Globalization.CultureInfo.InvariantCulture);
        if (uwpWinAmountText == null || uwpWinAmountText.spriteAsset == null)
            return value;

        uwpWinAmountText.richText = true;
        // Pick digits by position: the sprite names in this asset are one digit off.
        return FormatSpriteCharacters(value);
    }

    private int GetDecimalPlaces(double amount)
    {
        double rounded = System.Math.Round(amount, 4);
        string str = rounded.ToString(System.Globalization.CultureInfo.InvariantCulture);
        int dotIndex = str.IndexOf('.');
        if (dotIndex < 0) return 0;
        return str.Length - dotIndex - 1;
    }

    private IEnumerator AutoCloseUniversalWinPopup()
    {
        yield return new WaitForSeconds(uwpAutoCloseDelay);
        uwpAutoCloseCoroutine = null;
        CloseUniversalWinPopup();
    }

    private void OnUniversalWinTakeButtonClicked()
    {
        if (isFreeGamesEndScreenActive)
        {
            OnFreeGamesTakeButtonClicked();
            return;
        }

        AudioManager.Instance?.PlayTakeButton();
        CloseUniversalWinPopup();
    }

    private void CloseUniversalWinPopup()
    {
        if (universalWinPopup == null || !universalWinPopup.activeSelf) return;

        StopWinTierAnimation();

        if (uwpWinTween != null)
        {
            uwpWinTween.Kill();
            uwpWinTween = null;
        }

        if (starFountain != null) starFountain.StopStarBurst();

        if (uwpAutoCloseCoroutine != null)
        {
            StopCoroutine(uwpAutoCloseCoroutine);
            uwpAutoCloseCoroutine = null;
        }

        System.Action callback = universalWinPopupCallback;
        universalWinPopupCallback = null;

        SetButtonInteractable(uwpTakeButton, uwpTakeButtonPortrait, false);

        if (universalWinPopupRect)
        {
            Sequence closeSeq = DOTween.Sequence();
            closeSeq.Append(universalWinPopupRect.DOScale(1.1f, 0.1f));
            closeSeq.Append(universalWinPopupRect.DOScale(0f, 0.2f).SetEase(Ease.InBack));
            closeSeq.OnComplete(() =>
            {
                universalWinPopupRect.localScale = Vector3.one;
                universalWinPopup.SetActive(false);
                popupManager?.SetUniversalWinPopupLayerActive(false);

                SetButtonActive(uwpTakeButton, uwpTakeButtonPortrait, false);
                isSpecialWinActive = false;
                EnableControlsAfterWinAnimation();

                callback?.Invoke();
            });
        }
        else
        {
            universalWinPopup.SetActive(false);
            popupManager?.SetUniversalWinPopupLayerActive(false);
            SetButtonActive(uwpTakeButton, uwpTakeButtonPortrait, false);
            isSpecialWinActive = false;
            EnableControlsAfterWinAnimation();

            callback?.Invoke();
        }
    }

    #endregion

    #region Bonus Wheel Effects

    internal void StartWheelBonusEffects()
    {
        var oc = Object.FindFirstObjectByType<OrientationChange>();
        
        if (wheelCoinFountain != null)
        {
            wheelCoinFountain.PlayStarBurst();
        }

        if (wheelAnticlockwiseRotatingObject != null)
        {
            if (wheelAnticlockwiseRotationTween != null)
            {
                wheelAnticlockwiseRotationTween.Kill();
                wheelAnticlockwiseRotationTween = null;
            }

            // Continuous anticlockwise rotation (positive Z rotation 0 to 360 degrees)
            wheelAnticlockwiseRotationTween = wheelAnticlockwiseRotatingObject
                .DORotate(new Vector3(0f, 0f, 360f), wheelRotationDuration, RotateMode.FastBeyond360)
                .SetEase(Ease.Linear)
                .SetLoops(-1, LoopType.Incremental);
        }

        // Title object popping loop animation (1 -> 1.2 -> 1 scale in loop)
        List<Transform> titlesToAnimate = new List<Transform>();
        if (wheelTitleTransform != null) titlesToAnimate.Add(wheelTitleTransform);
        if (wheelTitleTransformPortrait != null) titlesToAnimate.Add(wheelTitleTransformPortrait);
        if (wheelTitleObjects != null)
        {
            foreach (var t in wheelTitleObjects)
            {
                if (t != null && !titlesToAnimate.Contains(t)) titlesToAnimate.Add(t);
            }
        }

        if (wheelTitleTweens == null) wheelTitleTweens = new List<Tween>();
        else wheelTitleTweens.Clear();

        if (wheelTitleInitialScales == null) wheelTitleInitialScales = new Dictionary<Transform, Vector3>();

        foreach (var t in titlesToAnimate)
        {
            if (t == null) continue;
            t.DOKill();
            if (!wheelTitleInitialScales.ContainsKey(t))
            {
                wheelTitleInitialScales[t] = t.localScale;
            }
            Vector3 initScale = wheelTitleInitialScales[t];
            t.localScale = initScale;

            Tween titleTween = t.DOScale(initScale * 1.2f, 0.6f)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo);

            wheelTitleTweens.Add(titleTween);
        }
    }

    internal void StopWheelBonusEffects()
    {
        if (wheelCoinFountain != null)
        {
            wheelCoinFountain.StopStarBurst();
        }

        if (wheelAnticlockwiseRotationTween != null)
        {
            wheelAnticlockwiseRotationTween.Kill();
            wheelAnticlockwiseRotationTween = null;
        }

        if (wheelTitleTweens != null)
        {
            foreach (var tween in wheelTitleTweens)
            {
                if (tween != null && tween.IsActive())
                {
                    tween.Kill();
                }
            }
            wheelTitleTweens.Clear();
        }

        if (wheelTitleInitialScales != null)
        {
            foreach (var kvp in wheelTitleInitialScales)
            {
                if (kvp.Key != null)
                {
                    kvp.Key.DOKill();
                    kvp.Key.localScale = kvp.Value;
                }
            }
        }
    }

    #endregion
}
