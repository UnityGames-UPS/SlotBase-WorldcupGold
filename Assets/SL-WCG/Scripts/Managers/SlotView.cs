using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Serialization;
using DG.Tweening;
using Spine.Unity;

public class SlotView : MonoBehaviour
{
    private const int ScatterCountForAnticipation = 2;
    private const int VisibleRowCount = 4;
    private const float ReelStartY = 1181f;
    private const float ReelResetY = 1181f;
    private const float ReelEndY = -1172f;
    private const float LandingStartOffset = 350f;
    private const float LandingDuration = 0.25f;
    private const float NormalStopSpacing = 0.2f;
    private const float ResultAssignmentProgress = 0.95f;
    private const float KickBallGlowWidthScale = 1.27f;
    private const float KickBallGlowHeightScale = 1.74f;
    private const int KickBallSymbolId = 13;
    private const int ShoesBallSymbolId = 12;
    private const int BallWildSymbolId = 0;
    private const int FuturePlaceholderSymbolId = 15;

    [Header("References")]
    [SerializeField] private GameManager gameManager;

    [Header("Win Line Presentation")]
    [Tooltip("Line1 through Line40, in server lineIndex order (0 through 39).")]
    [SerializeField] private List<GameObject> winLineObjects = new List<GameObject>(40);
    [SerializeField] private TMPro.TMP_Text winAmountTopText;
    [SerializeField] private TMPro.TMP_Text winAmountMidText;
    [SerializeField] private TMPro.TMP_Text winAmountLowerMidText;
    [SerializeField] private TMPro.TMP_Text winAmountBottomText;
    [SerializeField] private bool showWinBoxes = false;
    [SerializeField] private bool showWinLines = false;

    [Header("Wild Clip")]
    [SerializeField] private string wildClipName = "idle2";
    private readonly List<int> wildTriggerRows = new List<int>();
    private float wildPanelDuration;
    private Coroutine wildTriggerClipCoroutine;

    [Header("Existing Winboxes - Five Reels, Four Rows Each")]
    [Tooltip("Winbox/Slot through Slot (4), with each reel's Images 1 through 4 in top-to-bottom order.")]
    [SerializeField] private List<ReelImages> winBoxImages = new List<ReelImages>(5);

    [Header("Symbol Sprites - Assign by Name")]
    [FormerlySerializedAs("spriteLantern"), SerializeField] private Sprite symbolWildSprite;       // ID: 0
    [FormerlySerializedAs("spriteHammer"), SerializeField] private Sprite symbolWorldCupSprite;    // ID: 1
    [SerializeField] private Sprite symbolBallWingSprite;       // ID: 2
    [SerializeField] private Sprite symbolMedalSprite;      // ID: 3
    [SerializeField] private Sprite symbolShirtSprite;     // ID: 4
    [SerializeField] private Sprite symbolWhistleSprite;    // ID: 5
    [SerializeField] private Sprite symbolShoes1Sprite;           // ID: 6
    [SerializeField] private Sprite symbolASprite;           // ID: 7
    [SerializeField] private Sprite symbolKSprite;           // ID: 8
    [SerializeField] private Sprite symbolQSprite;           // ID: 9
    [SerializeField] private Sprite symbolJSprite;         // ID: 10
    [SerializeField] private Sprite symbolTenSprite;        // ID: 11
    [SerializeField] private Sprite symbolShoesBallSprite;      // ID: 12
    [SerializeField] private Sprite symbolKickBallSprite;        // ID: 13
    [SerializeField] private Sprite symbolScatterSprite;    // ID: 14
    [SerializeField] private Sprite symbolFutureSprite;     // ID: 15
    // Internal array built from named sprites
    private Sprite[] symbolSprites;

    [Header("Reel Containers")]
    [SerializeField] private Transform[] reelTransforms;

    [Header("Spin Strip Images (fixed symbols; never changed while spinning)")]
    [SerializeField] private List<ReelImages> reelImagesList;

    [System.Serializable]
    private sealed class ResultReelImages
    {
        public Image top;
        public Image upperMiddle;
        public Image lowerMiddle;
        public Image bottom;
    }

    [Header("Result Cells - Five Reels, Four Rows Each")]
    [Tooltip("Assign the four visible Images on reel 1, in top-to-bottom server row order.")]
    [SerializeField] private ResultReelImages reel1ResultImages = new ResultReelImages();
    [SerializeField] private ResultReelImages reel2ResultImages = new ResultReelImages();
    [SerializeField] private ResultReelImages reel3ResultImages = new ResultReelImages();
    [SerializeField] private ResultReelImages reel4ResultImages = new ResultReelImages();
    [SerializeField] private ResultReelImages reel5ResultImages = new ResultReelImages();

    [Header("Win Animation Layer - SlotAnimHolderTest")]
    [Tooltip("Five columns with four row containers each, containing SpineAnimController children.")]
    [SerializeField] private Transform slotAnimHolder;
    [Tooltip("Placed above the reels and below the win animation layer.")]
    [SerializeField] private GameObject winBackgroundMask;

    [Header("Spine Assets - Symbol ID Order")]
    [SerializeField] private SkeletonDataAsset[] symbolSpineAssets = new SkeletonDataAsset[16];
    [Tooltip("Win clip names aligned with symbolSpineAssets by symbol ID. Leave ID 15 empty while it is a placeholder.")]
    [SerializeField] private string[] symbolWinAnimationNames = new string[16];
    [Tooltip("Idle clip names aligned with symbolSpineAssets by symbol ID. Blank entries keep the regular static sprite.")]
    [SerializeField] private string[] symbolIdleAnimationNames = new string[16];

    [Header("Wild Panel Effect")]
    [SerializeField] private GameObject shoesKickballBanner;

    private readonly SpineAnimController[,] symbolControllers = new SpineAnimController[5, VisibleRowCount];
    private readonly RectTransform[,] animationCells = new RectTransform[5, VisibleRowCount];

    [System.Serializable]
    private sealed class SpinModeSettings
    {
        [Tooltip("Minimum full passes per reel. Server latency and anticipation can add passes.")]
        [Min(1)] public int resetsBeforeStopping;
        [Tooltip("Average UI units per second over a full pass. Flash easing varies the speed within each pass.")]
        [Min(1f)] public float movementSpeed;

        public SpinModeSettings(int resets, float speed)
        {
            resetsBeforeStopping = resets;
            movementSpeed = speed;
        }
    }

    [Header("Spin Modes")]
    [SerializeField] private SpinModeSettings normal = new SpinModeSettings(2, 1800f);
    [InspectorName("Fast (Turbo)"), SerializeField] private SpinModeSettings turbo = new SpinModeSettings(2, 2600f);
    [InspectorName("Skip (Quick)"), SerializeField] private SpinModeSettings quick = new SpinModeSettings(1, 5200f);

    [Header("Win Animation Settings")]
    [SerializeField] private float winPopDuration = 0.4f;
    [SerializeField] private int winPopRepeat = 3;


    [Header("Scatter Anticipation")]
    [Tooltip("Anticipation visuals for reels 2 through 5, in that order.")]
    [SerializeField] private GameObject[] scatterAnticipationObjects = new GameObject[4];
    [SerializeField, Min(0f)] private float scatterAnticipationDuration = 3f;
    [SerializeField, Min(0f)] private float scatterAnticipationSoundFadeDuration = 0.4f;
    [SerializeField] private Sprite[] kickBallAnticipationGlowFrames = new Sprite[0];
    [Tooltip("Optional row glow objects for reel 3, top-to-bottom. If empty, Slot_2Row1 through Slot_2Row4 are found under Anticipation.")]
    [SerializeField] private GameObject[] kickBallAnticipationRowObjects = new GameObject[VisibleRowCount];
    [SerializeField] private GameObject kickBallAnticipationTwoRows;
    private const int ScatterCountForHitSound = 3;


    [Header("Win Animation Settings")]
    [SerializeField] private float winAnimationDuration = 3.0f; // Total duration each win symbol animation plays
    [SerializeField] private float winSymbolLoopDuration = 1.5f;
    [SerializeField] private int winSymbolLoopCount = 3;
    [Tooltip("Delay before starting an individual symbol win animation.")]
    [SerializeField] private float winLineBoxToAnimationDelay = 0.05f;

    [Header("Symbol Info Card")]
    [SerializeField] private SymbolInfoCard symbolInfoCard;


    private List<Tween> spinTweens = new List<Tween>();
    private List<Tween> winTweens = new List<Tween>();
    private List<int> reelCycleCount = new List<int>();
    private readonly float[] reelCycleBaseDurations = new float[5];
    private readonly bool[] reelIsAnticipating = new bool[5];
    private readonly bool[] reelHasStopped = new bool[5];
    private List<List<int>> pendingResultMatrix;
    private readonly bool[] reelResultPrepared = new bool[5];
    private bool manualStopRequested;
    private bool suppressIdlePlayback;
    private bool kickBallAnticipationActive;
    private Transform kickBallAnticipationOverlayRoot;
    private readonly bool[] kickBallAnticipationResultWasEnabled = new bool[VisibleRowCount];
    private readonly bool[] kickBallAnticipationResultHidden = new bool[VisibleRowCount];
    private readonly ImageAnimation[] kickBallAnticipationAnimations = new ImageAnimation[VisibleRowCount];
    private readonly GameObject[] kickBallAnticipationObjects = new GameObject[VisibleRowCount];
    private Coroutine stopSpinCoroutine;
    private Coroutine winAnimationCoroutine;
    private Coroutine loopingWinSymbolsCoroutine;
    private Coroutine wildPanelPlaybackCoroutine;
    private readonly List<SpineAnimController> wildPanelControllers = new List<SpineAnimController>();
    private readonly List<int> wildStarterCells = new List<int>();


    internal List<List<int>> currentDisplayMatrix;

    private bool isSpinning;

    #region Initialization

    private void Awake()
    {
        BuildSymbolSpriteArray();
        BindSpinStripImages();
        HasValidResultCells(true);
        BindResultAndAnimationLayer();
        ValidateScatterAnticipationObjects();
        InitializeKickBallAnticipationVisuals();
        HasValidWinBoxes(true);
        HideAllWinBoxes();
        InitializeReels();
    }

    private void Start()
    {
        if (symbolSprites == null || symbolSprites.Length == 0)
        {
            BuildSymbolSpriteArray();
        }
        DisableAllOverlays();
        SetWinBackgroundMaskVisible(false);
        HideWinLinePresentation();
        StopAllScatterAnticipationVisuals();
        SetupSymbolButtons();
        PlayIdleAnimations();
    }

    private void DisableAllOverlays()
    {
        StopWildPanelEffects();
        StopKickBallAnticipationVisual();
        StopAnimationOverlays();
        if (symbolInfoCard) symbolInfoCard.HideCard();
    }

    private void SetupSymbolButtons()
    {
        if (reelImagesList == null) return;
        for (int col = 0; col < reelImagesList.Count; col++)
        {
            for (int row = 0; row < VisibleRowCount; row++)
            {
                Image img = GetNormalResultImage(col, row);
                if (img != null)
                {
                    SymbolButtonHandler btnHandler = img.GetComponent<SymbolButtonHandler>();
                    if (btnHandler == null)
                    {
                        btnHandler = img.gameObject.AddComponent<SymbolButtonHandler>();
                    }
                    btnHandler.Init(col, row, this);
                }
            }
        }
    }

    private void BindSpinStripImages()
    {
        if (HasCompleteSpinStrips()) return;

        reelImagesList = new List<ReelImages>(5);
        int columnCount = reelTransforms == null ? 0 : Mathf.Min(5, reelTransforms.Length);

        for (int col = 0; col < columnCount; col++)
        {
            ReelImages strip = new ReelImages();
            strip.images.Clear();
            Transform reelTransform = reelTransforms[col];

            if (reelTransform != null)
            {
                for (int childIndex = 0; childIndex < reelTransform.childCount; childIndex++)
                {
                    Image image = reelTransform.GetChild(childIndex).GetComponent<Image>();
                    if (image != null) strip.images.Add(image);
                }
            }

            reelImagesList.Add(strip);
        }

        if (!HasCompleteSpinStrips())
            Debug.LogError("[SlotView] Each regular reel must contain at least 4 Image children.");
    }

    private bool HasCompleteSpinStrips()
    {
        if (reelImagesList == null || reelImagesList.Count < 5) return false;

        for (int col = 0; col < 5; col++)
        {
            ReelImages strip = reelImagesList[col];
            if (strip == null || strip.images == null || strip.images.Count < VisibleRowCount) return false;
            for (int index = 0; index < strip.images.Count; index++)
                if (strip.images[index] == null) return false;
        }

        return true;
    }

    private bool HasValidResultCells(bool logErrors)
    {
        if (reelTransforms == null || reelTransforms.Length != 5 || !HasCompleteSpinStrips())
        {
            if (logErrors)
                Debug.LogError("[SlotView] Assign five reel containers and their spin-strip Images before spinning.", this);
            return false;
        }

        HashSet<Image> assignedImages = new HashSet<Image>();
        for (int column = 0; column < 5; column++)
        {
            for (int row = 0; row < VisibleRowCount; row++)
            {
                Image image = GetNormalResultImage(column, row);
                if (image == null || reelTransforms[column] == null ||
                    !image.transform.IsChildOf(reelTransforms[column]) ||
                    !reelImagesList[column].images.Contains(image) || !assignedImages.Add(image))
                {
                    if (logErrors)
                        Debug.LogError($"[SlotView] Result cell on reel {column + 1}, row {row + 1} is missing, duplicated, or belongs to another reel. Assign Top through Bottom under Result Cells.", this);
                    return false;
                }
            }
        }

        return true;
    }
    private bool IsWildTriggerRow(int row)
{
    return currentDisplayMatrix != null && currentDisplayMatrix.Count > 2 &&
        currentDisplayMatrix[0] != null && currentDisplayMatrix[2] != null &&
        row >= 0 && row < currentDisplayMatrix[0].Count && row < currentDisplayMatrix[2].Count &&
        currentDisplayMatrix[0][row] == ShoesBallSymbolId &&
        currentDisplayMatrix[2][row] == KickBallSymbolId;
}

private bool IsWildTriggerCell(int column, int row)
{
    return (column == 0 || column == 2) && IsWildTriggerRow(row);
}

private bool PlayNamedClip(int column, int row, string clipName)
{
    if (currentDisplayMatrix == null || string.IsNullOrWhiteSpace(clipName)) return false;
    if (column >= currentDisplayMatrix.Count || currentDisplayMatrix[column] == null ||
        row >= currentDisplayMatrix[column].Count) return false;

    SkeletonDataAsset asset = GetSymbolSpineAsset(currentDisplayMatrix[column][row]);
    SpineAnimController controller = GetSpineController(column, row);
    if (asset == null || controller == null) return false;

    AlignAnimationCell(column, row);
    controller.gameObject.SetActive(true);
    if (!controller.BeginIdlePlayback(asset, clipName))
    {
        controller.Stop();
        controller.gameObject.SetActive(false);
        return false;
    }

    SetNormalResultVisible(column, row, false);
    return true;
}

private void StartWildTriggerClips()
{
    if (wildTriggerRows.Count == 0 || wildPanelDuration <= 0f) return;
    if (wildTriggerClipCoroutine != null) StopCoroutine(wildTriggerClipCoroutine);
    wildTriggerClipCoroutine = StartCoroutine(PlayWildTriggerClips());
}

private IEnumerator PlayWildTriggerClips()
{
    List<int> rows = new List<int>(wildTriggerRows);
    List<SpineAnimController> controllers = new List<SpineAnimController>();

    foreach (int row in rows)
    {
        if (BeginWinClipOnCell(0, row, out SpineAnimController shoes)) controllers.Add(shoes);
        if (BeginWinClipOnCell(2, row, out SpineAnimController kick)) controllers.Add(kick);
    }

    float loop = Mathf.Max(0.01f, winSymbolLoopDuration);
    float elapsed = 0f;
    while (elapsed < wildPanelDuration)
    {
        if (isSpinning || winAnimationCoroutine != null) { wildTriggerClipCoroutine = null; yield break; }

        foreach (SpineAnimController controller in controllers)
            if (controller != null) controller.SetSynchronizedTime(elapsed, loop);

        elapsed += Time.deltaTime;
        yield return null;
    }

    wildTriggerClipCoroutine = null;
    if (isSpinning || winAnimationCoroutine != null) yield break;

    foreach (int row in rows)
    {
        ResetSymbolScale(0, row);
        ResetSymbolScale(2, row);
    }
}

    [Header("Scatter Flip")]
    [SerializeField] private string scatterFlipClipName = "Flip";
    [SerializeField, Min(0f)] private float scatterFlipDurationOverride = 0f;   // 0 = clip's own length

    internal void PlayScatterFlip()
    {
        int scatterId = gameManager?.gameConfig != null ? gameManager.gameConfig.scatterSymbolId : -1;
        if (isSpinning || scatterId < 0 || currentDisplayMatrix == null) return;

        SkeletonDataAsset asset = GetSymbolSpineAsset(scatterId);
        if (asset == null || string.IsNullOrWhiteSpace(scatterFlipClipName)) return;

        Spine.Animation clip = asset.GetSkeletonData(false)?.FindAnimation(scatterFlipClipName);
        if (clip == null || clip.Duration <= 0f)
        {
            Debug.LogError($"[SlotView] The scatter Spine asset has no '{scatterFlipClipName}' clip.", this);
            return;
        }

        float duration = scatterFlipDurationOverride > 0f ? scatterFlipDurationOverride : clip.Duration;
        Canvas.ForceUpdateCanvases();

        for (int col = 0; col < Mathf.Min(5, currentDisplayMatrix.Count); col++)
        {
            if (currentDisplayMatrix[col] == null) continue;
            int rows = Mathf.Min(VisibleRowCount, currentDisplayMatrix[col].Count);
            for (int row = 0; row < rows; row++)
            {
                if (currentDisplayMatrix[col][row] != scatterId) continue;

                SpineAnimController controller = GetSpineController(col, row);
                if (controller == null) continue;

                AlignAnimationCell(col, row);
                controller.gameObject.SetActive(true);
                if (!controller.BeginSynchronizedPlayback(asset, scatterFlipClipName))
                {
                    controller.Stop();
                    controller.gameObject.SetActive(false);
                    continue;
                }

                SetNormalResultVisible(col, row, false);

                int c = col, r = row;
                float elapsed = 0f;
                float holdTime = duration * 0.999f;   // stop just before the end so a looping clip doesn't wrap to frame 0
                Tween flip = DOTween.To(() => elapsed, v =>
                        {
                            elapsed = v;
                            controller.SetSynchronizedTime(Mathf.Min(v, holdTime), duration);
                        }, duration, duration)
                    .SetEase(Ease.Linear);
                winTweens.Add(flip);
                winTweens.Add(flip);
            } 
        }
    }

    private void BindResultAndAnimationLayer()
    {
        if (slotAnimHolder == null)
        {
            GameObject holderObject = GameObject.Find("SlotAnimHolderTest");
            if (holderObject != null) slotAnimHolder = holderObject.transform;
        }

        if (slotAnimHolder == null || slotAnimHolder.childCount < 5)
        {
            Debug.LogError("[SlotView] Assign SlotAnimHolderTest with five columns and four Spine rows per column.", this);
            return;
        }

        for (int col = 0; col < 5; col++)
        {
            Transform column = slotAnimHolder.GetChild(col);
            bool hasSplitFirstReelLayout = col == 0 && column.childCount == VisibleRowCount - 1;
            if (column.childCount != VisibleRowCount && !hasSplitFirstReelLayout)
            {
                Debug.LogError($"[SlotView] Animation reel {col + 1} must have four row containers.", this);
                continue;
            }

            // Overlay positions follow the stopped result cells, not a separate layout.
            LayoutGroup layout = column.GetComponent<LayoutGroup>();
            if (layout != null) layout.enabled = false;
            ContentSizeFitter fitter = column.GetComponent<ContentSizeFitter>();
            if (fitter != null) fitter.enabled = false;

            for (int row = 0; row < VisibleRowCount; row++)
            {
                Transform cell;
                if (row < column.childCount)
                {
                    cell = column.GetChild(row);
                }
                else
                {
                    // Reel 1's last animation controller is attached beneath its result image.
                    Image resultImage = GetNormalResultImage(col, row);
                    cell = resultImage != null ? resultImage.transform : null;
                }

                if (cell == null)
                {
                    Debug.LogError($"[SlotView] Animation cell for reel {col + 1}, row {row + 1} is missing.", this);
                    continue;
                }

                animationCells[col, row] = cell as RectTransform;
                SpineAnimController controller = cell.GetComponentInChildren<SpineAnimController>(true);
                symbolControllers[col, row] = controller;
                if (controller == null) continue;

                controller.Stop();
                controller.gameObject.SetActive(false);
                cell.gameObject.SetActive(true);
                if (controller.SkeletonGraphic != null)
                    controller.SkeletonGraphic.raycastTarget = false;
            }
        }

        if (!HasCompleteResultLayer())
            Debug.LogError("[SlotView] Every animation row needs a RectTransform and a child SpineAnimController.", this);

        int symbolCount = Mathf.Max(
            Mathf.Max(
                symbolSpineAssets != null ? symbolSpineAssets.Length : 0,
                symbolWinAnimationNames != null ? symbolWinAnimationNames.Length : 0),
            symbolIdleAnimationNames != null ? symbolIdleAnimationNames.Length : 0);
        for (int symbolId = 0; symbolId < symbolCount; symbolId++)
        {
            SkeletonDataAsset asset = GetSymbolSpineAsset(symbolId);
            string winAnimationName = GetSymbolWinAnimationName(symbolId);
            string idleAnimationName = GetSymbolIdleAnimationName(symbolId);
            if (symbolId == FuturePlaceholderSymbolId &&
                asset == null &&
                string.IsNullOrWhiteSpace(winAnimationName) &&
                string.IsNullOrWhiteSpace(idleAnimationName))
                continue;

            if (asset == null)
            {
                if (!string.IsNullOrWhiteSpace(winAnimationName) ||
                    !string.IsNullOrWhiteSpace(idleAnimationName))
                    Debug.LogError($"[SlotView] Symbol ID {symbolId} needs a Spine asset for its configured animation.", this);
                continue;
            }

            if (string.IsNullOrWhiteSpace(winAnimationName))
            {
                Debug.LogError($"[SlotView] Symbol ID {symbolId} needs a configured Spine win clip name. Its normal sprite will remain visible.", this);
            }
            else
            {
                Spine.Animation winAnimation = asset.GetSkeletonData(false)?.FindAnimation(winAnimationName);
                if (winAnimation == null || winAnimation.Duration <= 0f)
                    Debug.LogError($"[SlotView] Symbol ID {symbolId} Spine asset does not contain a non-empty '{winAnimationName}' win clip. Its normal sprite will remain visible.", this);
            }

            if (!string.IsNullOrWhiteSpace(idleAnimationName))
            {
                Spine.Animation idleAnimation = asset.GetSkeletonData(false)?.FindAnimation(idleAnimationName);
                if (idleAnimation == null || idleAnimation.Duration <= 0f)
                    Debug.LogError($"[SlotView] Symbol ID {symbolId} Spine asset does not contain a non-empty '{idleAnimationName}' idle clip. Its normal sprite will remain visible.", this);
            }
        }
    }

    private bool HasCompleteResultLayer()
    {
        for (int col = 0; col < 5; col++)
        {
            for (int row = 0; row < VisibleRowCount; row++)
                if (symbolControllers[col, row] == null || animationCells[col, row] == null) return false;
        }

        return true;
    }

    internal void HideSymbolInfoCard()
    {
        if (symbolInfoCard != null) symbolInfoCard.HideCard();
    }

    internal void OnBetChanged()
    {
        if (symbolInfoCard != null && symbolInfoCard.gameObject.activeSelf)
        {
            symbolInfoCard.RefreshCard(gameManager);
        }
    }

    internal void OnSymbolClicked(int col, int row, RectTransform symbolRect)
    {
        if (isSpinning)
        {
            if (symbolInfoCard != null) symbolInfoCard.HideCard();
            return;
        }

        if (currentDisplayMatrix == null || col >= currentDisplayMatrix.Count || row >= currentDisplayMatrix[col].Count)
        {
            return;
        }

        int symbolId = currentDisplayMatrix[col][row];
        if (symbolInfoCard != null)
        {
            symbolInfoCard.ShowCard(symbolId, col, row, symbolRect, gameManager);
        }
    }

    private SpineAnimController GetSpineController(int column, int row)
    {
        if (column < 0 || column >= 5 || row < 0 || row >= VisibleRowCount) return null;
        return symbolControllers[column, row];
    }

    private SkeletonDataAsset GetSymbolSpineAsset(int symbolId)
    {
        return symbolSpineAssets != null && symbolId >= 0 && symbolId < symbolSpineAssets.Length
            ? symbolSpineAssets[symbolId]
            : null;
    }

    private string GetSymbolWinAnimationName(int symbolId)
    {
        return symbolWinAnimationNames != null &&
               symbolId >= 0 &&
               symbolId < symbolWinAnimationNames.Length
            ? symbolWinAnimationNames[symbolId]
            : null;
    }

    private string GetSymbolIdleAnimationName(int symbolId)
    {
        return symbolIdleAnimationNames != null &&
               symbolId >= 0 &&
               symbolId < symbolIdleAnimationNames.Length
            ? symbolIdleAnimationNames[symbolId]
            : null;
    }
    [Header("Pom Pom Badge (ID 15)")]
    [Tooltip("Clip name by multiplier. Index = multiplier. The server uses 2, 3 and 5.")]
    [SerializeField] private string[] pomPomClipNames = { "", "", "X2", "X3", "", "X5" };
    private readonly Dictionary<int, int> pomPomMultipliers = new Dictionary<int, int>();   // flat index (row * 5 + col) -> multiplier
    [Tooltip("Clip in the scatter Spine asset that animates the WILD badge before its number is revealed.")]
    [SerializeField] private string pomPomWildClipName = "Wild";
    [Tooltip("Seconds for one symbol loop during a pom pom win.")]
    [SerializeField, Min(0.1f)] private float pomPomWinLoopDuration = 1f;
    [Tooltip("Loops shown with the WILD badge, before the number is revealed.")]
    [SerializeField, Min(1)] private int pomPomWildLoopCount = 2;
    [Tooltip("Loops shown with the number, before the celebration starts.")]
    [SerializeField, Min(1)] private int pomPomNumberLoopCount = 2;
    private bool isPomPomWinHeld;   // the win stays on screen behind the celebration

        internal void SetPomPomMultipliers(Dictionary<int, int> values)
        {
            pomPomMultipliers.Clear();
            if (values == null) return;
            foreach (KeyValuePair<int, int> entry in values)
                pomPomMultipliers[entry.Key] = entry.Value;
        }

    private string GetPomPomClip(int column, int row)
    {
            if (!pomPomMultipliers.TryGetValue(row * 5 + column, out int multiplier)) return null;
            return pomPomClipNames != null && multiplier > 0 && multiplier < pomPomClipNames.Length
                ? pomPomClipNames[multiplier]
                : null;
    }

    /// <summary>Win clip for a cell. A pom pom badge uses the clip for its own multiplier.</summary>
    private string GetCellWinClipName(int symbolId, int column, int row)
    {
        if (symbolId == FuturePlaceholderSymbolId)
        {
            string badgeClip = GetPomPomClip(column, row);
            if (!string.IsNullOrWhiteSpace(badgeClip)) return badgeClip;
        }
        return GetSymbolWinAnimationName(symbolId);
    }

    private void PlayIdleAnimations()
    {
        if (isSpinning || currentDisplayMatrix == null) return;

        StopAnimationOverlays();
        for (int column = 0; column < 5; column++)
        {
            if (column >= currentDisplayMatrix.Count || currentDisplayMatrix[column] == null)
                continue;

            int rowCount = Mathf.Min(VisibleRowCount, currentDisplayMatrix[column].Count);
            for (int row = 0; row < rowCount; row++)
                PlayIdleAnimation(column, row);
        }
    }

    private bool PlayIdleAnimation(int column, int row, bool allowDuringWin = false)
    {
        if (isSpinning || (suppressIdlePlayback && !allowDuringWin) || currentDisplayMatrix == null ||
            column < 0 || column >= 5 || column >= currentDisplayMatrix.Count ||
            currentDisplayMatrix[column] == null ||
            row < 0 || row >= VisibleRowCount || row >= currentDisplayMatrix[column].Count)
            return false;

        int symbolId = currentDisplayMatrix[column][row];
        string animationName = GetSymbolIdleAnimationName(symbolId);
        // The pom pom badge keeps its WILD picture here. Its number is only
        // revealed during the win (see PlayPomPomWin).
        SkeletonDataAsset asset = GetSymbolSpineAsset(symbolId);
        if (asset == null || string.IsNullOrWhiteSpace(animationName))
            return false;

        SpineAnimController controller = GetSpineController(column, row);
        if (controller == null || GetNormalResultImage(column, row) == null)
            return false;

        AlignAnimationCell(column, row);
        controller.gameObject.SetActive(true);
        if (!controller.BeginIdlePlayback(asset, animationName))
        {
            controller.Stop();
            controller.gameObject.SetActive(false);
            Debug.LogError($"[SlotView] Could not start '{animationName}' idle clip for symbol ID {symbolId}.", controller);
            return false;
        }

        SetNormalResultVisible(column, row, false);
        return true;
    }

    private void AlignAnimationCell(int column, int row)
    {
        Image resultImage = GetNormalResultImage(column, row);
        RectTransform cell = animationCells[column, row];
        if (resultImage == null || cell == null) return;

        RectTransform resultRect = resultImage.rectTransform;
        Vector3 resultCenter = resultRect.TransformPoint(resultRect.rect.center);
        Vector3 animationCenter = cell.TransformPoint(cell.rect.center);
        cell.position += resultCenter - animationCenter;
    }

    private bool TryPrepareWinSymbol(int column, int row, out SpineAnimController controller)
    {
        controller = GetSpineController(column, row);
        if (controller == null || GetNormalResultImage(column, row) == null ||
            animationCells[column, row] == null || currentDisplayMatrix == null ||
            column >= currentDisplayMatrix.Count || currentDisplayMatrix[column] == null ||
            row >= currentDisplayMatrix[column].Count)
            return false;

        int symbolId = currentDisplayMatrix[column][row];
        SkeletonDataAsset asset = GetSymbolSpineAsset(symbolId);
        string animationName = GetCellWinClipName(symbolId, column, row);
        if (asset == null || string.IsNullOrWhiteSpace(animationName)) return false;

        AlignAnimationCell(column, row);
        controller.gameObject.SetActive(true);
        if (!controller.BeginSynchronizedPlayback(asset, animationName))
        {
            controller.Stop();
            controller.gameObject.SetActive(false);
            SetNormalResultVisible(column, row, true);
            return false;
        }

        SetNormalResultVisible(column, row, false);
        return true;
    }

    private bool BeginWinClipOnCell(int column, int row, out SpineAnimController controller)
{
    controller = GetSpineController(column, row);
    if (controller == null || currentDisplayMatrix == null ||
        column >= currentDisplayMatrix.Count || currentDisplayMatrix[column] == null ||
        row >= currentDisplayMatrix[column].Count)
        return false;

    int symbolId = currentDisplayMatrix[column][row];
    SkeletonDataAsset asset = GetSymbolSpineAsset(symbolId);
    string clipName = GetCellWinClipName(symbolId, column, row);
    if (asset == null || string.IsNullOrWhiteSpace(clipName)) return false;

    AlignAnimationCell(column, row);
    controller.gameObject.SetActive(true);
    if (!controller.BeginSynchronizedPlayback(asset, clipName))
    {
        controller.Stop();
        controller.gameObject.SetActive(false);
        return false;
    }

    SetNormalResultVisible(column, row, false);
    return true;
}

    private readonly List<int> serverTouchdownRows = new List<int>();
    private bool hasServerTouchdown;
    [Header("Touchdown Extra Wild")]
    [Tooltip("Seconds after the touchdown banner starts before it closes and the extra wild is revealed. The win plays after the reveal.")]
    [SerializeField, Min(0f)] private float touchdownWildRevealTime = 4f;
    [Tooltip("Seconds the banner takes to fade out while the extra wild appears behind it.")]
    [SerializeField, Min(0f)] private float touchdownBannerFadeDuration = 0.3f;
    private Tween wildPanelFadeTween;
    private readonly List<int> touchdownExtraWilds = new List<int>();   // flat index (row * 5 + col)

      internal void SetTouchdownData(ServerTouchdownInfo info)
      {
        serverTouchdownRows.Clear();
        touchdownExtraWilds.Clear();
        hasServerTouchdown = info != null;
        if (info == null || !info.triggered) return;

        if (info.quarterbackPosition != null)
            serverTouchdownRows.Add(info.quarterbackPosition.row);
        if (info.extraWildPositions == null) return;
        foreach (ServerPomPomCell cell in info.extraWildPositions)
        {
            if (cell != null && cell.row >= 0 && cell.row < VisibleRowCount && cell.col >= 0 && cell.col < 5)
                touchdownExtraWilds.Add(cell.row * 5 + cell.col);
        }
      }

    /// <summary>
    /// Lands a normal symbol where the touchdown's extra wild belongs, so the wild
    /// can be revealed during the banner. Returns the cells that were covered.
    /// </summary>
    private List<int> CoverTouchdownExtraWilds(List<List<int>> displayMatrix)
    {
        List<int> covered = new List<int>();
        if (displayMatrix == null) return covered;

        foreach (int position in touchdownExtraWilds)
        {
            int column = position % 5;
            int row = position / 5;
            if (column >= displayMatrix.Count || displayMatrix[column] == null ||
                row >= displayMatrix[column].Count || displayMatrix[column][row] != BallWildSymbolId)
                continue;

            displayMatrix[column][row] = GetCoverSymbol(displayMatrix, column);
            covered.Add(position);
        }
        return covered;
    }

    /// <summary>
    /// A low symbol that is not on this reel or on reel 2, so the covered cell
    /// never looks like part of a winning line.
    /// </summary>
    private static int GetCoverSymbol(List<List<int>> displayMatrix, int column)
    {
        const int lowestPaySymbolId = 11;   // IDs 11 down to 1 are the normal symbols
        for (int symbolId = lowestPaySymbolId; symbolId > 1; symbolId--)
        {
            if (!displayMatrix[column].Contains(symbolId) &&
                (displayMatrix[1] == null || !displayMatrix[1].Contains(symbolId)))
                return symbolId;
        }
        return lowestPaySymbolId;
    }

    /// <summary>Waits for the reveal moment in the touchdown banner, then turns the covered cells into wilds.</summary>
    private IEnumerator RevealTouchdownExtraWilds(List<int> covered, List<List<int>> displayMatrix)
    {
        // Reveal early if the banner is shorter than the reveal time, or never played.
        for (float waited = 0f; waited < touchdownWildRevealTime && wildPanelPlaybackCoroutine != null; waited += Time.deltaTime)
            yield return null;

        // The banner covers reel 4, so close it or the wild would appear behind it.
        if (wildPanelPlaybackCoroutine != null)
            FadeOutWildPanel();

        List<SpineAnimController> controllers = new List<SpineAnimController>();
        foreach (int position in covered)
        {
            int column = position % 5;
            int row = position / 5;
            displayMatrix[column][row] = BallWildSymbolId;
            ResetSymbolScale(column, row);
            if (BeginWinClipOnCell(column, row, out SpineAnimController controller))
                controllers.Add(controller);
        }

        if (controllers.Count == 0) yield break;

        Spine.Animation clip = GetSymbolSpineAsset(BallWildSymbolId)?.GetSkeletonData(false)
            ?.FindAnimation(GetSymbolWinAnimationName(BallWildSymbolId));
        float duration = Mathf.Max(0.1f, clip?.Duration ?? 0f);
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
        {
            foreach (SpineAnimController controller in controllers)
                controller.SetSynchronizedTime(elapsed, duration);
            yield return null;
        }

        foreach (int position in covered)
            ResetSymbolScale(position % 5, position / 5);
    }

    private bool HasValidWinBoxes(bool logErrors)
    {
        if (winBoxImages == null || winBoxImages.Count != 5)
        {
            if (logErrors)
                Debug.LogError("[SlotView] Assign the five existing Winbox reels, with four row Images per reel.", this);
            return false;
        }

        HashSet<Image> assignedImages = new HashSet<Image>();
        for (int column = 0; column < 5; column++)
        {
            List<Image> images = winBoxImages[column]?.images;
            if (images == null || images.Count != VisibleRowCount)
            {
                if (logErrors)
                    Debug.LogError($"[SlotView] Winbox reel {column + 1} must contain Images 1 through 4 in row order.", this);
                return false;
            }

            for (int row = 0; row < VisibleRowCount; row++)
            {
                if (images[row] == null || !assignedImages.Add(images[row]))
                {
                    if (logErrors)
                        Debug.LogError($"[SlotView] Winbox on reel {column + 1}, row {row + 1} is missing or duplicated.", this);
                    return false;
                }
            }
        }

        return true;
    }

    private void SetWinBoxVisible(int column, int row, bool visible, Color? color = null)
    {
        if (winBoxImages == null || column < 0 || column >= winBoxImages.Count) return;

        List<Image> images = winBoxImages[column]?.images;
        if (images == null || row < 0 || row >= images.Count) return;

        Image box = images[row];
        if (box == null) return;

        box.raycastTarget = false;
        if (color.HasValue) box.color = color.Value;
        box.gameObject.SetActive(visible && showWinBoxes);
    }

    private void HideAllWinBoxes()
    {
        if (winBoxImages == null) return;

        foreach (ReelImages reel in winBoxImages)
        {
            if (reel?.images == null) continue;

            foreach (Image box in reel.images)
            {
                if (box == null) continue;
                box.raycastTarget = false;
                box.gameObject.SetActive(false);
            }
        }
    }

    private Color GetWinLineColor(int lineIndex)
    {
        if (winLineObjects == null || lineIndex < 0 || lineIndex >= winLineObjects.Count)
            return Color.gold;

        GameObject line = winLineObjects[lineIndex];
        if (line == null) return Color.white;

        UILineConnector connector = line.GetComponent<UILineConnector>();
        if (connector != null) return connector.LineColor;

        Transform segment = line.transform.Find("Segment_0");
        Image image = segment != null ? segment.GetComponent<Image>() : null;
        return image != null ? image.color : Color.white;
    }

    private void BuildSymbolSpriteArray()
    {
        // Build the symbol sprite array from named sprite fields
        symbolSprites = new Sprite[16];
        symbolSprites[0] = symbolWildSprite;
        symbolSprites[1] = symbolWorldCupSprite;
        symbolSprites[2] = symbolBallWingSprite;
        symbolSprites[3] = symbolMedalSprite;
        symbolSprites[4] = symbolShirtSprite;
        symbolSprites[5] = symbolWhistleSprite;
        symbolSprites[6] = symbolShoes1Sprite;
        symbolSprites[7] = symbolASprite;
        symbolSprites[8] = symbolKSprite;
        symbolSprites[9] = symbolQSprite;
        symbolSprites[10] = symbolJSprite;
        symbolSprites[11] = symbolTenSprite;
        symbolSprites[12] = symbolShoesBallSprite;
        symbolSprites[13] = symbolKickBallSprite;
        symbolSprites[14] = symbolScatterSprite;
        symbolSprites[15] = symbolFutureSprite; // Placeholder for any future symbol

        // Validate
        for (int i = 0; i < symbolSprites.Length; i++)
        {
            if (symbolSprites[i] == null)
            {
                Debug.LogError($"[SlotView] Symbol sprite at index {i} is not assigned in inspector!");
            }
        }

    }

    private void InitializeReels()
    {
        int rowCount = VisibleRowCount;
        reelCycleCount.Clear();

        currentDisplayMatrix = new List<List<int>>();
        for (int col = 0; col < 5; col++)
        {
            SetReelY(col, ReelStartY);
            var defaultCol = new List<int>();
            for (int r = 0; r < rowCount; r++)
            {
                Image sceneImage = GetNormalResultImage(col, r);
                defaultCol.Add(GetSymbolId(sceneImage != null ? sceneImage.sprite : null));
            }
            currentDisplayMatrix.Add(defaultCol);
            reelCycleCount.Add(0);
        }
    }

    #endregion

    #region Symbol Display

    private void SetResultSymbols(int columnIndex, List<int> visibleSymbolIds)
    {
        if (reelImagesList == null || columnIndex < 0 || columnIndex >= reelImagesList.Count)
        {
            Debug.LogError($"SetResultSymbols: Invalid column index {columnIndex}");
            return;
        }

        int rowCount = VisibleRowCount;

        if (visibleSymbolIds == null || visibleSymbolIds.Count != rowCount)
        {
            Debug.LogError($"SetResultSymbols: Invalid visibleSymbolIds count {visibleSymbolIds?.Count}, expected {rowCount}");
            return;
        }

        for (int row = 0; row < rowCount; row++)
        {
            Image resultImage = GetNormalResultImage(columnIndex, row);
            if (resultImage != null)
            {
                int symbolId = visibleSymbolIds[row];
                resultImage.gameObject.SetActive(true);
                resultImage.enabled = columnIndex != 2 || !kickBallAnticipationResultHidden[row];
                resultImage.sprite = GetSymbolSprite(symbolId);
                resultImage.preserveAspect = true;
                resultImage.transform.localScale = Vector3.one;
                Color color = resultImage.color;
                resultImage.color = new Color(color.r, color.g, color.b, 1f);
            }
        }
    }

    private Image GetNormalResultImage(int column, int row)
    {
        ResultReelImages reel = column switch
        {
            0 => reel1ResultImages,
            1 => reel2ResultImages,
            2 => reel3ResultImages,
            3 => reel4ResultImages,
            4 => reel5ResultImages,
            _ => null
        };

        if (reel == null) return null;

        return row switch
        {
            0 => reel.top,
            1 => reel.upperMiddle,
            2 => reel.lowerMiddle,
            3 => reel.bottom,
            _ => null
        };
    }

    private void HideAnimationColumn(int column)
    {
        if (column < 0 || column >= 5) return;

        for (int row = 0; row < VisibleRowCount; row++)
        {
            ResetSymbolScale(column, row);
        }
    }

    private void SetNormalResultVisible(int column, int row, bool visible)
    {
        Image image = GetNormalResultImage(column, row);
        if (image == null) return;

        image.DOKill();
        Color color = image.color;
        image.color = new Color(color.r, color.g, color.b, 1f);
        // Keep the cell in the VerticalLayoutGroup when its overlay is shown.
        image.enabled = visible &&
            !(column == 2 && kickBallAnticipationResultHidden[row]);
    }

    private void StopAnimationOverlays()
    {
        bool wasSuppressingIdlePlayback = suppressIdlePlayback;
        suppressIdlePlayback = true;
        HideAllWinBoxes();
        for (int col = 0; col < 5; col++)
            HideAnimationColumn(col);
        suppressIdlePlayback = wasSuppressingIdlePlayback;
    }

    private Sprite GetSymbolSprite(int symbolId)
    {
        if (symbolSprites == null || symbolSprites.Length == 0)
        {
            BuildSymbolSpriteArray();
        }

        if (symbolSprites == null || symbolSprites.Length == 0)
        {
            Debug.LogError("[SlotView] symbolSprites array is null or empty after BuildSymbolSpriteArray!");
            return null;
        }

        // Validate symbolId range (0-15)
        if (symbolId < 0 || symbolId >= symbolSprites.Length)
        {
            Debug.LogWarning($"[SlotView] Invalid symbolId {symbolId}, using default sprite 0. Total sprites: {symbolSprites.Length}");
            return symbolSprites[0];
        }

        if (symbolSprites[symbolId] == null)
        {
            Debug.LogError($"[SlotView] Symbol sprite for ID {symbolId} is null!");
            return symbolSprites[0];
        }

        return symbolSprites[symbolId];
    }

    private int GetSymbolId(Sprite sprite)
    {
        if (sprite != null && symbolSprites != null)
        {
            for (int symbolId = 0; symbolId < symbolSprites.Length; symbolId++)
            {
                if (symbolSprites[symbolId] == sprite) return symbolId;
            }
        }

        return 0;
    }

    #endregion

    #region Spin Animation

    internal void StartSpin()
    {
        if (isSpinning || !HasValidResultCells(true)) return;
        if (symbolInfoCard != null) symbolInfoCard.HideCard();

        EndPomPomWin();
        suppressIdlePlayback = false;
        KillAllTweens();
        pendingResultMatrix = null;
        isSpinning = true;
        manualStopRequested = false;
        AudioManager.Instance?.PlaySpinningReel();
        DisableAllOverlays();

        for (int column = 0; column < 5; column++)
        {
            reelCycleCount[column] = 0;
            reelHasStopped[column] = false;
            reelResultPrepared[column] = false;
            StartReelCycle(column);
        }
    }


    private void StartReelCycle(int columnIndex)
    {
        if (!isSpinning || columnIndex >= reelTransforms.Length) return;

        RectTransform reel = reelTransforms[columnIndex] as RectTransform;
        if (reel == null)
        {
            Debug.LogError($"[SlotView] Reel {columnIndex + 1} needs a RectTransform.");
            return;
        }

        // A one-second base tween lets timeScale express the configured speed.
        const float baseCycleDuration = 1f;
        reelCycleBaseDurations[columnIndex] = baseCycleDuration;
        SetReelY(columnIndex, ReelResetY);
        Tween cycleTween = reel
            .DOAnchorPosY(ReelEndY, baseCycleDuration)
            .SetLoops(-1, LoopType.Restart)
            .SetEase(Ease.Flash)
            .OnUpdate(() => TryApplyPendingReelResult(columnIndex))
            .OnStepComplete(() =>
            {
                if (!isSpinning) return;

                // Handles a frame that skips over the 95% trigger.
                TryApplyPendingReelResult(columnIndex, force: true);
                reelCycleCount[columnIndex]++;
            });

        if (spinTweens.Count <= columnIndex)
            spinTweens.Add(cycleTween);
        else
            spinTweens[columnIndex] = cycleTween;

        ApplyCurrentSpinSpeedToReel(columnIndex);
    }

    private void TryApplyPendingReelResult(int columnIndex, bool force = false)
    {
        if (!isSpinning ||
            columnIndex < 0 ||
            columnIndex >= reelResultPrepared.Length ||
            reelResultPrepared[columnIndex] ||
            pendingResultMatrix == null ||
            columnIndex >= pendingResultMatrix.Count)
            return;

        List<int> symbols = pendingResultMatrix[columnIndex];
        if (symbols == null || symbols.Count != VisibleRowCount)
            return;

        if (!force)
        {
            RectTransform reel = reelTransforms[columnIndex] as RectTransform;
            if (reel == null) return;

            float progress = Mathf.InverseLerp(
                ReelStartY, ReelEndY, reel.anchoredPosition.y);

            if (progress < ResultAssignmentProgress)
                return;
        }

        SetResultSymbols(columnIndex, symbols);
        reelResultPrepared[columnIndex] = true;
    }

    private void SetReelY(int columnIndex, float y)
    {
        if (reelTransforms == null || columnIndex >= reelTransforms.Length) return;
        RectTransform reel = reelTransforms[columnIndex] as RectTransform;
        if (reel == null) return;
        Vector2 position = reel.anchoredPosition;
        position.y = y;
        reel.anchoredPosition = position;
    }

    private bool SkipStopWaits()
    {
        return manualStopRequested ||
            (gameManager != null && gameManager.currentSpinSpeed == SpinSpeed.QuickSpin);
    }

    private float GetStopTimeScale()
    {
        if (gameManager == null || gameManager.currentSpinSpeed != SpinSpeed.Turbo)
            return 1f;

        return Mathf.Max(1f, turbo.movementSpeed / Mathf.Max(1f, normal.movementSpeed));
    }

    private bool CanPlayScatterAnticipation()
    {
        return !manualStopRequested &&
            (gameManager == null || gameManager.currentSpinSpeed == SpinSpeed.Normal);
    }

    private bool CanPlayKickBallAnticipation()
    {
        return !manualStopRequested;
    }

    internal void RequestManualStop()
    {
        if (!isSpinning) return;
        manualStopRequested = true;
        StopAllScatterAnticipationVisuals();
    }

    private void OnValidate()
    {
        normal ??= new SpinModeSettings(2, 1800f);
        turbo ??= new SpinModeSettings(2, 2600f);
        quick ??= new SpinModeSettings(1, 5200f);
        foreach (SpinModeSettings settings in new[] { normal, turbo, quick })
        {
            settings.resetsBeforeStopping = Mathf.Max(1, settings.resetsBeforeStopping);
            settings.movementSpeed = Mathf.Max(1f, settings.movementSpeed);
        }
    }

    private void Update()
    {
        if (!isSpinning) return;
        // Inspector edits also take effect during an active spin.
        for (int column = 0; column < 5; column++)
            ApplyCurrentSpinSpeedToReel(column);
    }

    internal void OnSpinSpeedChanged(SpinSpeed speed)
    {
        if (!isSpinning) return;

        if (speed != SpinSpeed.Normal)
        {
            // Scatter anticipation remains Normal-only; KickBall anticipation is
            // allowed at every speed unless the player manually stops.
            StopReelScatterAnticipationVisuals();
        }

        for (int reelIndex = 0; reelIndex < reelCycleBaseDurations.Length; reelIndex++)
        {
            ApplyCurrentSpinSpeedToReel(reelIndex);
        }
    }

    private void ApplyCurrentSpinSpeedToReel(int reelIndex)
    {
        if (reelIndex < 0 || reelIndex >= reelCycleBaseDurations.Length ||
            reelIndex >= spinTweens.Count)
            return;

        Tween reelTween = spinTweens[reelIndex];
        float baseCycleDuration = reelCycleBaseDurations[reelIndex];
        if (baseCycleDuration <= 0f || reelTween == null || !reelTween.IsActive())
            return;

        SpinSpeed speed = gameManager != null
            ? gameManager.currentSpinSpeed
            : SpinSpeed.Normal;
        float targetCycleDuration = GetCycleDurationForSpeed(speed);
        float targetTimeScale = baseCycleDuration / targetCycleDuration;

        reelTween.timeScale = targetTimeScale;
    }

    private SpinModeSettings GetSpinSettings(SpinSpeed speed)
    {
        return speed switch
        {
            SpinSpeed.Turbo => turbo,
            SpinSpeed.QuickSpin => quick,
            _ => normal
        };
    }

    private float GetCycleDurationForSpeed(SpinSpeed speed)
    {
        return (ReelStartY - ReelEndY) /
            Mathf.Max(1f, GetSpinSettings(speed).movementSpeed);
    }

    #endregion

    #region Stop Spin

    internal void StopSpin(List<List<int>> resultMatrix, System.Action onComplete)
    {
        List<List<int>> displayMatrix = CloneResultMatrix(resultMatrix);
        if (!isSpinning)
        {
            currentDisplayMatrix = displayMatrix;
            for (int col = 0; col < 5; col++)
            {
                SetResultSymbols(col, displayMatrix[col]);
                HideAnimationColumn(col);
                SetReelY(col, ReelStartY);
            }
            PlayIdleAnimations();
            onComplete?.Invoke();
            return;
        }

        if (stopSpinCoroutine == null)
            stopSpinCoroutine = StartCoroutine(StopSpinSequence(resultMatrix, displayMatrix, onComplete, false));
    }

    internal void StopSpinTogether(List<List<int>> resultMatrix, System.Action onComplete)
    {
        List<List<int>> displayMatrix = CloneResultMatrix(resultMatrix);
        if (!isSpinning)
        {
            currentDisplayMatrix = displayMatrix;
            for (int col = 0; col < 5; col++)
            {
                SetResultSymbols(col, displayMatrix[col]);
                HideAnimationColumn(col);
                SetReelY(col, ReelStartY);
            }
            PlayIdleAnimations();
            onComplete?.Invoke();
            return;
        }

        RequestManualStop();
        if (stopSpinCoroutine == null)
            stopSpinCoroutine = StartCoroutine(StopSpinSequence(resultMatrix, displayMatrix, onComplete, true));
    }

    /// <summary>
    /// The spin has no usable result: land every reel on the symbols that were
    /// showing before it, without banners or anticipation effects.
    /// </summary>
    internal void StopFailedSpin(System.Action onComplete)
    {
        if (!isSpinning || stopSpinCoroutine != null)
        {
            onComplete?.Invoke();
            return;
        }

        stopSpinCoroutine = StartCoroutine(StopFailedSpinSequence(onComplete));
    }

    private IEnumerator StopFailedSpinSequence(System.Action onComplete)
    {
        pendingResultMatrix = currentDisplayMatrix;
        RequestManualStop();
        for (int column = 0; column < 5; column++)
            yield return StopSingleReel(column, currentDisplayMatrix[column]);

        yield return new WaitUntil(() => System.Array.TrueForAll(reelHasStopped, stopped => stopped));
        isSpinning = false;
        stopSpinCoroutine = null;
        AudioManager.Instance?.StopSpinningReel();
        PlayIdleAnimations();
        onComplete?.Invoke();
    }

    private IEnumerator StopSpinSequence(
        List<List<int>> resultMatrix,
        List<List<int>> displayMatrix,
        System.Action onComplete,
        bool stopTogether)
    {
        List<int> coveredWilds = CoverTouchdownExtraWilds(displayMatrix);
        currentDisplayMatrix = displayMatrix;
        pendingResultMatrix = displayMatrix;
        if (stopTogether) RequestManualStop();

        int stoppedScatterCount = 0;
        for (int column = 0; column < 5; column++)
        {
            List<int> shoesBallRows = null;
            if (column == 2 && CanPlayKickBallAnticipation())
                shoesBallRows = FindShoesBallRows(resultMatrix);

            bool showKickBallAnticipation = false;
            if (shoesBallRows != null && scatterAnticipationDuration > 0f)
            {
                foreach (int row in shoesBallRows)
                    showKickBallAnticipation |= StartKickBallAnticipationVisual(row);
            }

            bool showScatterAnticipation = CanPlayScatterAnticipation() &&
                stoppedScatterCount == ScatterCountForAnticipation;

            if (showScatterAnticipation)
                yield return PlayScatterAnticipation(column, scatterAnticipationDuration);
            else if (showKickBallAnticipation)
                yield return WaitForKickBallAnticipation(scatterAnticipationDuration);

            // Normal requests each reel's next boundary after a pause.
            // Fast uses timed spacing after the first reel's boundary.
            // Skip and manual Stop advance to the next reel after one frame.
            yield return StopSingleReel(column, displayMatrix[column]);
            if (showKickBallAnticipation)
                StopKickBallAnticipationVisual();
            stoppedScatterCount += CountScatterSymbols(displayMatrix[column]);
        }

        // Landings can overlap because launch spacing can be less than 0.25 seconds.
        // Keep game completion tied to the last actual tween completion.
        yield return new WaitUntil(() => System.Array.TrueForAll(reelHasStopped, stopped => stopped));
        PlayWildPanelEffects(resultMatrix);
        isSpinning = false;
        AudioManager.Instance?.StopSpinningReel();
        PlayIdleAnimations();
        PlayIdleAnimations();
        StartWildTriggerClips();
        if (coveredWilds.Count > 0)
            yield return RevealTouchdownExtraWilds(coveredWilds, displayMatrix);

        stopSpinCoroutine = null;
        onComplete?.Invoke();
    }

    private List<List<int>> CloneResultMatrix(List<List<int>> resultMatrix)
    {
        if (resultMatrix == null)
            return null;

        List<List<int>> displayMatrix = new List<List<int>>(resultMatrix.Count);
        foreach (List<int> column in resultMatrix)
            displayMatrix.Add(column != null ? new List<int>(column) : null);

        return displayMatrix;
    }

    private void PlayWildPanelEffects(List<List<int>> resultMatrix)
    {
        StopWildPanelEffects();

        if (resultMatrix == null || resultMatrix.Count <= 2 ||
            resultMatrix[0] == null || resultMatrix[2] == null)
            return;

        List<int> matchingRows = new List<int>();
        if (hasServerTouchdown)
        {
            foreach (int row in serverTouchdownRows)
                if (row >= 0 && row < VisibleRowCount) matchingRows.Add(row);
        }
        else
        {
            for (int row = 0; row < VisibleRowCount; row++)
            {
                if (row < resultMatrix[0].Count && row < resultMatrix[2].Count &&
                    resultMatrix[0][row] == ShoesBallSymbolId &&
                    resultMatrix[2][row] == KickBallSymbolId)
                {
                    matchingRows.Add(row);
                }
            }
        }

        if (matchingRows.Count == 0) return;
        if (shoesKickballBanner == null)
        {
            Debug.LogError("[SlotView] Assign the Shoes&Kickball_Banner hierarchy object.", this);
            return;
        }

        Transform bannerTransform = shoesKickballBanner.transform;
        if (bannerTransform.childCount < VisibleRowCount)
        {
            Debug.LogError("[SlotView] Shoes&Kickball_Banner needs one Wild_Panel child for each visible row.", this);
            return;
        }

        SpineAnimController templateController = bannerTransform
            .GetChild(matchingRows[0])
            .GetComponentInChildren<SpineAnimController>(true);
        SkeletonGraphic templateGraphic = templateController != null
            ? templateController.SkeletonGraphic
            : null;
        SkeletonDataAsset panelAsset = templateGraphic != null
            ? templateGraphic.skeletonDataAsset
            : null;
        Spine.SkeletonData skeletonData = panelAsset != null
            ? panelAsset.GetSkeletonData(false)
            : null;
        Spine.Animation panelAnimation = skeletonData != null
            ? skeletonData.FindAnimation("animation")
            : null;
        if (panelAnimation == null || panelAnimation.Duration <= 0f)
        {
            Debug.LogError("[SlotView] Shoes&Kickball_Banner needs a valid Spine 'animation' clip on each row.", this);
            return;
        }
        wildTriggerRows.AddRange(matchingRows);
        wildPanelDuration = panelAnimation.Duration;

        for (int row = 0; row < VisibleRowCount; row++)
            bannerTransform.GetChild(row).gameObject.SetActive(false);
        shoesKickballBanner.SetActive(true);

        foreach (int row in matchingRows)
        {
            Transform rowPanel = bannerTransform.GetChild(row);
            SpineAnimController controller = rowPanel.GetComponentInChildren<SpineAnimController>(true);
            if (controller == null || controller.SkeletonGraphic == null ||
                controller.SkeletonGraphic.skeletonDataAsset != panelAsset)
            {
                Debug.LogError($"[SlotView] Wild_Panel row {row + 1} is missing the expected Spine controller.", this);
                continue;
            }

            rowPanel.gameObject.SetActive(true);
            if (!controller.BeginSynchronizedPlayback(panelAsset))
            {
                rowPanel.gameObject.SetActive(false);
                Debug.LogError($"[SlotView] Could not start Wild_Panel animation on row {row + 1}.", this);
                continue;
            }

            wildPanelControllers.Add(controller);
        }

        if (wildPanelControllers.Count > 0)
            wildPanelPlaybackCoroutine = StartCoroutine(PlayWildPanelAnimation(panelAnimation.Duration));
    }

    private IEnumerator PlayWildPanelAnimation(float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            foreach (SpineAnimController controller in wildPanelControllers)
                controller.SetSynchronizedTime(elapsed, duration);

            elapsed += Time.deltaTime;
            yield return null;
        }

        foreach (SpineAnimController controller in wildPanelControllers)
        {
            if (controller != null)
                controller.SetSynchronizedTime(duration, duration);
        }

        wildPanelPlaybackCoroutine = null;
        ClearWildPanelEffects();
    }

    private void StopWildPanelEffects()
    {
        if (wildPanelPlaybackCoroutine != null)
        {
            StopCoroutine(wildPanelPlaybackCoroutine);
            wildPanelPlaybackCoroutine = null;
        }
        if (wildTriggerClipCoroutine != null)
        {
            StopCoroutine(wildTriggerClipCoroutine);
            wildTriggerClipCoroutine = null;
        }
        wildTriggerRows.Clear();
        wildPanelDuration = 0f;

        ClearWildPanelEffects();
    }

    /// <summary>Fades the banner out while it keeps playing, then clears it.</summary>
    private void FadeOutWildPanel()
    {
        wildPanelFadeTween?.Kill();
        wildPanelFadeTween = DOVirtual
            .Float(1f, 0f, touchdownBannerFadeDuration, SetWildPanelAlpha)
            .OnComplete(() =>
            {
                wildPanelFadeTween = null;
                if (wildPanelPlaybackCoroutine != null)
                {
                    StopCoroutine(wildPanelPlaybackCoroutine);
                    wildPanelPlaybackCoroutine = null;
                }
                ClearWildPanelEffects();
            });
    }

    private void SetWildPanelAlpha(float alpha)
    {
        foreach (SpineAnimController controller in wildPanelControllers)
        {
            if (controller != null && controller.SkeletonGraphic != null)
                controller.SkeletonGraphic.color = new Color(1f, 1f, 1f, alpha);
        }
    }

    private void ClearWildPanelEffects()
    {
        wildPanelFadeTween?.Kill();
        wildPanelFadeTween = null;
        SetWildPanelAlpha(1f);   // the next banner must start fully visible

        foreach (SpineAnimController controller in wildPanelControllers)
        {
            if (controller != null)
                controller.Stop();
        }

        wildPanelControllers.Clear();
        if (shoesKickballBanner == null) return;

        Transform bannerTransform = shoesKickballBanner.transform;
        for (int row = 0; row < Mathf.Min(VisibleRowCount, bannerTransform.childCount); row++)
            bannerTransform.GetChild(row).gameObject.SetActive(false);
        shoesKickballBanner.SetActive(false);
    }

    private IEnumerator StopSingleReel(
        int columnIndex,
        List<int> targetSymbols)
    {
        int cycleWhenRequested = reelCycleCount[columnIndex];
        while (true)
        {
            SpinSpeed speed = gameManager != null
                ? gameManager.currentSpinSpeed
                : SpinSpeed.Normal;
            int requiredResets = Mathf.Max(1, GetSpinSettings(speed).resetsBeforeStopping);
            bool minimumMet = manualStopRequested ||
                reelCycleCount[columnIndex] >= requiredResets;
            bool boundaryReady = SkipStopWaits() ||
                (speed == SpinSpeed.Turbo && columnIndex > 0) ||
                reelCycleCount[columnIndex] > cycleWhenRequested;
            if (minimumMet && boundaryReady) break;

            yield return null;
        }

        spinTweens[columnIndex]?.Kill();
        // Prevent live movement-speed changes from scaling the landing tween.
        reelCycleBaseDurations[columnIndex] = 0f;
        SetReelY(columnIndex, ReelStartY + LandingStartOffset);
        TryApplyPendingReelResult(columnIndex, force: true);
        HideAnimationColumn(columnIndex);

        RectTransform reel = (RectTransform)reelTransforms[columnIndex];
        spinTweens[columnIndex] = reel
            .DOAnchorPosY(ReelStartY, LandingDuration / GetStopTimeScale())
            .SetEase(Ease.OutBack)
            .SetSpeedBased(false)
            .OnComplete(() =>
            {
                reelHasStopped[columnIndex] = true;
                AudioManager.Instance?.PlayReelStop();
                if (ShouldPlayScatterHitSound(columnIndex))
                AudioManager.Instance?.PlayScatterInReel();
            });

        float elapsed = 0f;
        while (true)
        {
            yield return null;
            elapsed += Time.deltaTime;

            float stopInterval = gameManager != null &&
                gameManager.currentSpinSpeed == SpinSpeed.Turbo &&
                columnIndex < reelHasStopped.Length - 1
                ? GetCycleDurationForSpeed(SpinSpeed.Normal) * 0.5f
                : NormalStopSpacing / GetStopTimeScale();
            if (elapsed >= stopInterval || SkipStopWaits()) break;
        }
    }

    private int CountScatterSymbols(IReadOnlyList<int> symbols)
    {
        int scatterSymbolId = gameManager?.gameConfig?.scatterSymbolId ?? -1;
        if (scatterSymbolId < 0 || symbols == null) return 0;

        int scatterCount = 0;
        int visibleRowCount = Mathf.Min(VisibleRowCount, symbols.Count);
        for (int row = 0; row < visibleRowCount; row++)
        {
            if (symbols[row] == scatterSymbolId)
            {
                scatterCount++;
            }
        }
        return scatterCount;
    }

    private List<int> FindShoesBallRows(List<List<int>> resultMatrix)
    {
        List<int> shoesBallRows = new List<int>();
        if (resultMatrix == null || resultMatrix.Count == 0 || resultMatrix[0] == null)
            return shoesBallRows;

        int rowCount = Mathf.Min(VisibleRowCount, resultMatrix[0].Count);
        for (int row = 0; row < rowCount; row++)
        {
            if (resultMatrix[0][row] == ShoesBallSymbolId)
                shoesBallRows.Add(row);
        }

        return shoesBallRows;
    }

    private bool StartKickBallAnticipationVisual(int row)
    {
        Image kickBallResultImage = GetNormalResultImage(2, row);
        RectTransform animationCell = animationCells[2, row];
        if (kickBallResultImage == null || animationCell == null)
        {
            Debug.LogError($"[SlotView] Reel 3 row {row + 1} needs result and animation cells for KickBall anticipation.", this);
            return false;
        }

        GameObject glowObject = kickBallAnticipationObjects[row];
        ImageAnimation glowAnimation = kickBallAnticipationAnimations[row];
        if (glowObject == null || glowAnimation == null)
        {
            Debug.LogError($"[SlotView] Slot_2Row{row + 1} needs an ImageAnimation with Square win frames.", this);
            return false;
        }

        if (!PositionKickBallRowGlow(row, glowObject.GetComponent<RectTransform>()))
        {
            Debug.LogError($"[SlotView] Could not position the KickBall anticipation glow over reel 3 row {row + 1}.", this);
            return false;
        }

        Image glowImage = glowAnimation.rendererDelegate;
        glowImage.raycastTarget = false;
        glowImage.preserveAspect = false;
        glowAnimation.doLoopAnimation = true;
        glowAnimation.StopAnimation();
        if (!kickBallAnticipationResultHidden[row])
        {
            kickBallAnticipationResultWasEnabled[row] = kickBallResultImage.enabled;
            kickBallAnticipationResultHidden[row] = true;
        }
        kickBallResultImage.enabled = false;
        glowObject.SetActive(true);
        glowAnimation.StartAnimation();
        kickBallAnticipationActive = true;
        return true;
    }

    private bool PositionKickBallRowGlow(int row, RectTransform glowRect)
    {
        if (glowRect == null || row < 0 || row >= VisibleRowCount)
            return false;

        RectTransform overlayRoot = kickBallAnticipationOverlayRoot as RectTransform;
        RectTransform spinningReel = reelTransforms != null && reelTransforms.Length > 2
            ? reelTransforms[2] as RectTransform
            : null;
        if (overlayRoot == null || spinningReel == null || spinningReel.parent == null)
            return false;

        Vector3 stopOffset = spinningReel.parent.TransformVector(
            Vector3.up * (ReelStartY - spinningReel.anchoredPosition.y));
        Vector3[] corners = new Vector3[4];
        Image targetImage = GetNormalResultImage(2, row);
        if (targetImage == null)
            return false;

        targetImage.rectTransform.GetWorldCorners(corners);
        float minX = float.PositiveInfinity;
        float minY = float.PositiveInfinity;
        float maxX = float.NegativeInfinity;
        float maxY = float.NegativeInfinity;
        for (int corner = 0; corner < corners.Length; corner++)
        {
            Vector3 localCorner = overlayRoot.InverseTransformPoint(corners[corner] + stopOffset);
            minX = Mathf.Min(minX, localCorner.x);
            minY = Mathf.Min(minY, localCorner.y);
            maxX = Mathf.Max(maxX, localCorner.x);
            maxY = Mathf.Max(maxY, localCorner.y);
        }

        glowRect.SetParent(overlayRoot, false);
        glowRect.anchorMin = new Vector2(0.5f, 0.5f);
        glowRect.anchorMax = new Vector2(0.5f, 0.5f);
        glowRect.pivot = new Vector2(0.5f, 0.5f);
        glowRect.sizeDelta = new Vector2(
            (maxX - minX) * KickBallGlowWidthScale,
            (maxY - minY) * KickBallGlowHeightScale);
        glowRect.localPosition = new Vector3((minX + maxX) * 0.5f, (minY + maxY) * 0.5f, 0f);
        glowRect.localRotation = Quaternion.identity;
        glowRect.localScale = Vector3.one;
        glowRect.SetAsLastSibling();
        return true;
    }

    private IEnumerator WaitForKickBallAnticipation(float duration)
    {
        AudioManager.Instance?.PlayReelTension();

        float elapsed = 0f;
        float fadeDuration = Mathf.Min(scatterAnticipationSoundFadeDuration, duration);
        bool fadeStarted = false;
        while (elapsed < duration && kickBallAnticipationActive && CanPlayKickBallAnticipation())
        {
            float remaining = duration - elapsed;
            if (!fadeStarted && fadeDuration > 0f && remaining <= fadeDuration)
            {
                fadeStarted = true;
                AudioManager.Instance?.FadeOutReelTension(fadeDuration);
            }

            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        AudioManager.Instance?.StopReelTension();
    }

    private void StopKickBallAnticipationVisual()
    {
        kickBallAnticipationActive = false;
        for (int row = 0; row < kickBallAnticipationAnimations.Length; row++)
        {
            ImageAnimation animation = kickBallAnticipationAnimations[row];
            if (animation != null)
            {
                animation.doLoopAnimation = false;
                animation.StopAnimation();
            }

            if (kickBallAnticipationObjects[row] != null)
                kickBallAnticipationObjects[row].SetActive(false);

            if (kickBallAnticipationResultHidden[row])
            {
                Image resultImage = GetNormalResultImage(2, row);
                if (resultImage != null)
                    resultImage.enabled = kickBallAnticipationResultWasEnabled[row];

                kickBallAnticipationResultHidden[row] = false;
                kickBallAnticipationResultWasEnabled[row] = false;
            }
        }
    }

    private IEnumerator PlayScatterAnticipation(int reelIndex, float duration)
    {
        if (duration <= 0f || reelIndex <= 0 || reelIndex >= 5 || !CanPlayScatterAnticipation())
            yield break;

        reelIsAnticipating[reelIndex] = true;
        ApplyCurrentSpinSpeedToReel(reelIndex);

        GameObject anticipationVisual = GetScatterAnticipationVisual(reelIndex);
        ImageAnimation anticipationAnimation = anticipationVisual != null
            ? anticipationVisual.GetComponent<ImageAnimation>()
            : null;
        if (anticipationVisual != null)
        {
            anticipationVisual.SetActive(true);
            if (anticipationAnimation != null)
            {
                anticipationAnimation.doLoopAnimation = true;
                anticipationAnimation.StopAnimation();
                anticipationAnimation.StartAnimation();
            }
        }

        AudioManager.Instance?.PlayReelTension();

        float elapsed = 0f;
        float fadeDuration = Mathf.Min(scatterAnticipationSoundFadeDuration, duration);
        bool fadeStarted = false;
        while (elapsed < duration && reelIsAnticipating[reelIndex] && CanPlayScatterAnticipation())
        {
            float remaining = duration - elapsed;
            if (!fadeStarted && fadeDuration > 0f && remaining <= fadeDuration)
            {
                fadeStarted = true;
                AudioManager.Instance?.FadeOutReelTension(fadeDuration);
            }

            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        StopScatterAnticipationVisual(reelIndex);
        AudioManager.Instance?.StopReelTension();
        reelIsAnticipating[reelIndex] = false;
        ApplyCurrentSpinSpeedToReel(reelIndex);
    }

        private bool ShouldPlayScatterHitSound(int columnIndex)
    {
        if (currentDisplayMatrix == null || columnIndex >= currentDisplayMatrix.Count) return false;

        int thisReel = CountScatterSymbols(currentDisplayMatrix[columnIndex]);
        if (thisReel == 0) return false;

        int total = 0;
        for (int col = 0; col <= columnIndex && col < currentDisplayMatrix.Count; col++)
            total += CountScatterSymbols(currentDisplayMatrix[col]);

        return total >= ScatterCountForHitSound;
    }

    private GameObject GetScatterAnticipationVisual(int reelIndex)
    {
        int anticipationIndex = reelIndex - 1;
        return scatterAnticipationObjects != null &&
            anticipationIndex >= 0 && anticipationIndex < scatterAnticipationObjects.Length
                ? scatterAnticipationObjects[anticipationIndex]
                : null;
    }

    private void ValidateScatterAnticipationObjects()
    {
        if (scatterAnticipationObjects == null ||
            scatterAnticipationObjects.Length != 4)
        {
            Debug.LogError("[SlotView] Assign exactly four anticipation visuals for reels 2 through 5.", this);
            return;
        }

        for (int index = 0; index < scatterAnticipationObjects.Length; index++)
        {
            GameObject anticipationVisual = scatterAnticipationObjects[index];
            if (anticipationVisual == null)
            {
                Debug.LogError($"[SlotView] Reel {index + 2} anticipation visual is not assigned.", this);
                continue;
            }

            ImageAnimation animation = anticipationVisual.GetComponent<ImageAnimation>();
            if (animation == null || !animation.HasAnimationFrames())
                Debug.LogError($"[SlotView] Reel {index + 2} anticipation visual needs an ImageAnimation with frames.", anticipationVisual);
        }
    }

    private void InitializeKickBallAnticipationVisuals()
    {
        if (kickBallAnticipationRowObjects == null ||
            kickBallAnticipationRowObjects.Length < VisibleRowCount)
        {
            Debug.LogError($"[SlotView] Assign four KickBall anticipation row objects.", this);
            return;
        }

        Transform anticipationRoot = scatterAnticipationObjects != null &&
            scatterAnticipationObjects.Length > 0 &&
            scatterAnticipationObjects[0] != null
            ? scatterAnticipationObjects[0].transform.parent
            : kickBallAnticipationTwoRows != null
                ? kickBallAnticipationTwoRows.transform.parent
                : null;
        Transform[] anticipationChildren = anticipationRoot != null
            ? anticipationRoot.GetComponentsInChildren<Transform>(true)
            : null;
        kickBallAnticipationOverlayRoot = anticipationRoot;
        if (kickBallAnticipationTwoRows != null)
            kickBallAnticipationTwoRows.SetActive(false);

        List<Sprite> configuredFrames = new List<Sprite>();
        if (kickBallAnticipationGlowFrames != null)
        {
            foreach (Sprite frame in kickBallAnticipationGlowFrames)
            {
                if (frame != null) configuredFrames.Add(frame);
            }
        }

        for (int row = 0; row < VisibleRowCount; row++)
        {
            GameObject rowGlow = kickBallAnticipationRowObjects[row];
            if (rowGlow == null && anticipationRoot != null)
            {
                string expectedName = $"Slot_2Row{row + 1}";
                string alternateName = $"Slot2_Row{row + 1}";
                foreach (Transform child in anticipationChildren)
                {
                    if (child.name == expectedName || child.name == alternateName)
                    {
                        rowGlow = child.gameObject;
                        break;
                    }
                }
            }

            if (rowGlow == null && kickBallAnticipationTwoRows != null)
            {
                rowGlow = Instantiate(
                    kickBallAnticipationTwoRows,
                    kickBallAnticipationTwoRows.transform.parent,
                    false);
                rowGlow.name = $"KickBall Anticipation Glow Row {row + 1}";
            }

            if (rowGlow == null)
            {
                Debug.LogError($"[SlotView] Assign Slot_2Row{row + 1} for KickBall anticipation.", this);
                continue;
            }

            rowGlow.SetActive(false);
            ImageAnimation animation = rowGlow.GetComponent<ImageAnimation>();
            Image glowImage = rowGlow.GetComponent<Image>();
            if (animation == null || glowImage == null)
            {
                Debug.LogError($"[SlotView] Slot_2Row{row + 1} needs an ImageAnimation and Image.", rowGlow);
                continue;
            }

            List<Sprite> componentFrames = new List<Sprite>();
            if (animation.textureArray != null)
            {
                foreach (Sprite frame in animation.textureArray)
                {
                    if (frame != null) componentFrames.Add(frame);
                }
            }

            List<Sprite> usableFrames = configuredFrames.Count >= componentFrames.Count
                ? configuredFrames
                : componentFrames;
            if (usableFrames.Count == 0)
            {
                Debug.LogError($"[SlotView] Slot_2Row{row + 1} has no loadable Square win frames.", rowGlow);
                continue;
            }

            int expectedFrameCount = Mathf.Max(
                kickBallAnticipationGlowFrames != null ? kickBallAnticipationGlowFrames.Length : 0,
                animation.textureArray != null ? animation.textureArray.Count : 0);
            if (usableFrames.Count < expectedFrameCount)
            {
                Debug.LogWarning(
                    $"[SlotView] Slot_2Row{row + 1} loaded {usableFrames.Count} of {expectedFrameCount} Square win frames; " +
                    "playing the available frames.",
                    rowGlow);
            }

            animation.textureArray = usableFrames;
            animation.rendererDelegate = glowImage;
            animation.doLoopAnimation = true;
            animation.AnimationSpeed = usableFrames.Count;
            animation.StopAnimation();
            kickBallAnticipationRowObjects[row] = rowGlow;
            kickBallAnticipationObjects[row] = rowGlow;
            kickBallAnticipationAnimations[row] = animation;
        }
    }

    private void StopScatterAnticipationVisual(int reelIndex)
    {
        GameObject anticipationVisual = GetScatterAnticipationVisual(reelIndex);
        if (anticipationVisual == null) return;

        ImageAnimation animation = anticipationVisual.GetComponent<ImageAnimation>();
        if (animation != null)
        {
            animation.doLoopAnimation = false;
            animation.StopAnimation();
        }
        anticipationVisual.SetActive(false);
    }

    private void StopAllScatterAnticipationVisuals()
    {
        StopKickBallAnticipationVisual();
        StopReelScatterAnticipationVisuals();
    }

    private void StopReelScatterAnticipationVisuals()
    {
        AudioManager.Instance?.StopReelTension();

        for (int reelIndex = 0; reelIndex < reelIsAnticipating.Length; reelIndex++)
        {
            reelIsAnticipating[reelIndex] = false;
        }

        if (scatterAnticipationObjects == null) return;

        for (int index = 0; index < scatterAnticipationObjects.Length; index++)
        {
            StopScatterAnticipationVisual(index + 1);
        }
    }


    #endregion

    #region Quick Spin

    internal void QuickStop(List<List<int>> resultMatrix, System.Action onComplete = null)
    {
        StopSpin(resultMatrix, onComplete);
    }

    #endregion

    #region Stop Symbol Animations

    internal void AnimateAllScatters(int loopCount)
    {
        if (currentDisplayMatrix == null) return;

        // Clear any individual hit animations before starting the collective one
        KillWinTweens();
        PlayIdleAnimations();

        int actualScatterId = gameManager?.gameConfig != null ? gameManager.gameConfig.scatterSymbolId : -1;
        if (actualScatterId < 0) return;
        
        for (int col = 0; col < 5; col++)
        {
            for (int row = 0; row < currentDisplayMatrix[col].Count; row++)
            {
                if (currentDisplayMatrix[col][row] == actualScatterId)
                {
                    AnimateSymbolSingleLoop(col, row, loopCount);
                }
            }
        }
    }

    private void AnimateSymbolSingleLoop(int column, int row, int loopCount = 1)
    {
        Canvas.ForceUpdateCanvases();
        if (!TryPrepareWinSymbol(column, row, out SpineAnimController controller)) return;

        SetWinBoxVisible(column, row, true, GetWinLineColor(0));
        float loopDuration = Mathf.Max(0.01f, winSymbolLoopDuration);
        float duration = loopDuration * Mathf.Max(1, loopCount);
        float elapsedTime = 0f;
        Tween playback = DOTween.To(
                () => elapsedTime,
                value =>
                {
                    elapsedTime = value;
                    controller.SetSynchronizedTime(value, loopDuration);
                },
                duration,
                duration)
            .SetEase(Ease.Linear)
            .OnComplete(() => ResetSymbolScale(column, row));
        winTweens.Add(playback);
    }

    #endregion

    #region Win Line Animation

    internal void ShowWinLineAnimation(List<WinLine> winLines, System.Action onComplete)
    {
        // The first phase is the total-win presentation, so line artwork and
        // individual line amounts must start hidden.
        HideWinLinePresentation();

        if (winLines == null || winLines.Count == 0)
        {
            onComplete?.Invoke();
            return;
        }

        isPomPomWinHeld = false;
        KillWinTweens();
        suppressIdlePlayback = true;
        StopAnimationOverlays();
        winAnimationCoroutine = StartCoroutine(PlayTwoPhaseWinLines(winLines, onComplete));
    }

    private IEnumerator PlayTwoPhaseWinLines(List<WinLine> winLines, System.Action onComplete)
    {
        const int multipleWinLineLoopCount = 2;
        const int winLinePresentationPassCount = 2;

        // ==========================================
        // PHASE 1: Show all winning icons at once
        // ==========================================
        HashSet<int> allWinPositions = new HashSet<int>();
        foreach (var winLine in winLines)
        {
            Debug.Log($"[WinLine] json={JsonUtility.ToJson(winLine)} positionsNull={winLine.positions == null} count={(winLine.positions == null ? -1 : winLine.positions.Count)}");
            if (winLine.positions != null)
            {

                foreach (int flatIndex in winLine.positions)
                {
                    if (flatIndex >= 0 && flatIndex < 5 * VisibleRowCount)
                        allWinPositions.Add(flatIndex);

                }
                HashSet<int> phase1Positions = new HashSet<int>(allWinPositions);
                foreach (int triggerRow in wildTriggerRows)
                {
                    phase1Positions.Add(triggerRow * 5 + 0);   // ShoesBall on reel 1
                    phase1Positions.Add(triggerRow * 5 + 2);   // KickBall on reel 3
                }

            }
        }

        SetWinBackgroundMaskVisible(allWinPositions.Count > 0);
        Debug.Log($"[PlayTwoPhaseWinLines] Phase 1: Showing all {allWinPositions.Count} winning icons at once for {winLines.Count} win lines");

        // A pom pom win has its own sequence: WILD badge, number, then the celebration.
        if (pomPomMultipliers.Count > 0 && gameManager != null && gameManager.ShouldPlayPomPomCelebration())
        {
            yield return PlayPomPomWin(allWinPositions, onComplete);
            yield break;
        }

        // A free-spin trigger has another screen waiting after the win display.
        // Keep this animation finite, clean it up before invoking the callback,
        // and never enter the ordinary repeating win-line presentation.
        bool hasFreeSpinTrigger = gameManager != null &&
            gameManager.lastResult != null &&
            gameManager.lastResult.freeSpinData != null &&
            gameManager.lastResult.freeSpinData.isTriggered;

        if (hasFreeSpinTrigger)
        {
            yield return AnimateWinPositions(
                allWinPositions,
                1,
                false,
                null);

            HideAllWinLineTexts();
            KillWinTweens(false);
            winAnimationCoroutine = null;
            RestoreSymbolsAfterWin();

            Debug.Log("[PlayTwoPhaseWinLines] Free-spin trigger animation complete. Continuing game flow.");
            onComplete?.Invoke();
            yield break;
        }

        List<WinLine> displayWinLines = new List<WinLine>();
        foreach (WinLine winLine in winLines)
        {
            if (winLine.positions != null && winLine.positions.Count > 0)
                displayWinLines.Add(winLine);
        }

        // Preserve the initial all-wins presentation for two complete symbol
        // loops before moving into the individual winning-line sequence.
        yield return AnimateWinPositions(
            allWinPositions,
            multipleWinLineLoopCount,
            false,
            null);

        HideAllWinLineTexts();
        HideWinLinePresentation();

        // Skip Phase 2 while the server-authoritative free-spin trigger is being processed.
        bool hasSpecialFeature = gameManager != null && gameManager.lastResult != null &&
            gameManager.lastResult.freeSpinData != null &&
            gameManager.lastResult.freeSpinData.isTriggered;

        bool skipPhase2 = (gameManager != null && (gameManager.isInFreeSpins || gameManager.isAutoPlaying)) || hasSpecialFeature;
        if (skipPhase2)
        {
            KillWinTweens(false);
            RestoreSymbolsAfterWin();
            onComplete?.Invoke();
            yield break;
        }

        if (displayWinLines.Count == 0)
        {
            KillWinTweens(false);
            RestoreSymbolsAfterWin();
            onComplete?.Invoke();
            yield break;
        }

// ==========================================
// PHASE 2: individual lines. The ShoesBall at a line's start plays idle2
// only while that line is shown.
// ==========================================
for (int pass = 0; pass < winLinePresentationPassCount; pass++)
{
    foreach (WinLine winLine in displayWinLines)
    {
        StopWinLineShoesBallIdle();          // clears the previous line's ShoesBall
        HideAllWinLineTexts();
        HideWinLinePresentation();

        AudioManager.Instance?.PlayWinLineSwitch();
        ShowWinLinePresentation(winLine);

        List<int> animatedPositions = new List<int>(winLine.positions);
        int startPos = FindShoesBallAtWinLineStart(winLine);
        if (startPos >= 0 && PlayNamedClip(startPos % 5, startPos / 5, wildClipName))
        {
            wildStarterCells.Add(startPos);
            SetWinBoxVisible(startPos % 5, startPos / 5, true, GetWinLineColor(winLine.lineId));
            animatedPositions.Remove(startPos);
        }

        yield return AnimateWinPositions(
            animatedPositions,
            multipleWinLineLoopCount,
            winBoxLineIndex: winLine.lineId);
    }
}

// PHASE 3: all winning symbols together
StopWinLineShoesBallIdle();
HideAllWinLineTexts();
HideWinLinePresentation();

yield return AnimateWinPositions(
    allWinPositions,
    multipleWinLineLoopCount,
    continueUntilNextSpin: false);

RestoreSymbolsAfterWin();
onComplete?.Invoke();
    }

    /// <summary>
    /// Pom pom win: the winning symbols loop with the WILD badge, every badge then
    /// shows its number, and onComplete starts the celebration. The symbols keep
    /// looping behind it until EndPomPomWin or the next spin.
    /// </summary>
    private IEnumerator PlayPomPomWin(HashSet<int> winPositions, System.Action onComplete)
    {
        isPomPomWinHeld = true;
        float loopDuration = Mathf.Max(0.1f, pomPomWinLoopDuration);
        float revealTime = loopDuration * Mathf.Max(1, pomPomWildLoopCount);
        float celebrationTime = revealTime + loopDuration * Mathf.Max(1, pomPomNumberLoopCount);
        Dictionary<int, SpineAnimController> active = new Dictionary<int, SpineAnimController>();

        Canvas.ForceUpdateCanvases();
        foreach (int position in winPositions)
        {
            int column = position % 5;
            int row = position / 5;
            bool isBadge = pomPomMultipliers.ContainsKey(position);
            SpineAnimController controller;
            bool started = isBadge
                ? TryPreparePomPomWild(column, row, out controller)
                : TryPrepareWinSymbol(column, row, out controller);
            if (!started) continue;

            active[position] = controller;
            SetWinBoxVisible(column, row, true, GetWinLineColor(0));
        }

        bool isRevealed = false;
        bool hasStartedCelebration = false;
        float elapsedTime = 0f;
        while (isPomPomWinHeld)
        {
            if (!isRevealed && elapsedTime >= revealTime)
            {
                isRevealed = true;
                // Badges outside the winning lines show their number too.
                foreach (int position in pomPomMultipliers.Keys)
                {
                    if (TryPrepareWinSymbol(position % 5, position / 5, out SpineAnimController badge))
                        active[position] = badge;
                }
            }

            foreach (SpineAnimController controller in active.Values)
                controller.SetSynchronizedTime(elapsedTime, loopDuration);

            if (!hasStartedCelebration && elapsedTime >= celebrationTime)
            {
                hasStartedCelebration = true;
                onComplete?.Invoke();
            }

            yield return null;
            elapsedTime += Time.deltaTime;
        }
    }

    /// <summary>Shows the animated WILD badge, which lives in the scatter Spine asset.</summary>
    private bool TryPreparePomPomWild(int column, int row, out SpineAnimController controller)
    {
        controller = GetSpineController(column, row);
        int scatterId = gameManager?.gameConfig != null ? gameManager.gameConfig.scatterSymbolId : -1;
        SkeletonDataAsset asset = GetSymbolSpineAsset(scatterId);
        if (controller == null || asset == null || animationCells[column, row] == null ||
            string.IsNullOrWhiteSpace(pomPomWildClipName))
            return false;

        AlignAnimationCell(column, row);
        controller.gameObject.SetActive(true);
        if (!controller.BeginSynchronizedPlayback(asset, pomPomWildClipName))
        {
            controller.Stop();
            controller.gameObject.SetActive(false);
            SetNormalResultVisible(column, row, true);
            Debug.LogError($"[SlotView] The scatter Spine asset has no '{pomPomWildClipName}' clip for the pom pom badge.", this);
            return false;
        }

        SetNormalResultVisible(column, row, false);
        return true;
    }

    /// <summary>
    /// The pom pom badge only exists in free spins. When the normal game returns,
    /// every badge left on the board becomes a scatter symbol.
    /// </summary>
    internal void ReplacePomPomBadgesWithScatter()
    {
        EndPomPomWin();
        pomPomMultipliers.Clear();

        int scatterId = gameManager?.gameConfig != null ? gameManager.gameConfig.scatterSymbolId : -1;
        if (isSpinning || scatterId < 0 || currentDisplayMatrix == null) return;

        for (int col = 0; col < Mathf.Min(5, currentDisplayMatrix.Count); col++)
        {
            List<int> symbols = currentDisplayMatrix[col];
            if (symbols == null) continue;

            for (int row = 0; row < Mathf.Min(VisibleRowCount, symbols.Count); row++)
            {
                if (symbols[row] != FuturePlaceholderSymbolId) continue;
                symbols[row] = scatterId;
                ResetSymbolScale(col, row);   // stops the badge and shows the scatter
            }
        }
    }

    /// <summary>Puts the board back to normal after a held pom pom win.</summary>
    internal void EndPomPomWin()
    {
        if (!isPomPomWinHeld) return;

        isPomPomWinHeld = false;
        KillWinTweens();
        RestoreSymbolsAfterWin();
    }

    private void RestoreSymbolsAfterWin()
    {
        StopWinLineShoesBallIdle();
        SetWinBackgroundMaskVisible(false);
        StopAnimationOverlays();

        if (currentDisplayMatrix == null)
        {
            suppressIdlePlayback = false;
            return;
        }

        for (int col = 0; col < Mathf.Min(5, currentDisplayMatrix.Count); col++)
        {
            if (currentDisplayMatrix[col] == null) continue;

            int rowCount = Mathf.Min(VisibleRowCount, currentDisplayMatrix[col].Count);
            for (int row = 0; row < rowCount; row++)
            {
                SpineAnimController controller = GetSpineController(col, row);
                if (controller != null)
                {
                    controller.Stop();
                    controller.gameObject.SetActive(false);
                }

                Image resultImage = GetNormalResultImage(col, row);
                if (resultImage != null)
                {
                    resultImage.sprite = GetSymbolSprite(currentDisplayMatrix[col][row]);
                    SetNormalResultVisible(col, row, true);
                }
            }
        }

        HideAllWinBoxes();
        HideAllWinLineTexts();
        HideWinLinePresentation();
        suppressIdlePlayback = false;
        PlayIdleAnimations();
        winAnimationCoroutine = null;
    }

    private int FindShoesBallAtWinLineStart(WinLine winLine)
    {
        if (winLine?.positions == null || currentDisplayMatrix == null)
            return -1;

        int startPosition = -1;
        int startColumn = 5;
        foreach (int flatIndex in winLine.positions)
        {
            if (flatIndex < 0 || flatIndex >= 5 * VisibleRowCount)
                continue;

            int column = flatIndex % 5;
            int row = flatIndex / 5;
            if (column >= currentDisplayMatrix.Count ||
                currentDisplayMatrix[column] == null ||
                row >= currentDisplayMatrix[column].Count)
                continue;

            if (column < startColumn)
            {
                startColumn = column;
                startPosition = flatIndex;
            }
        }

        if (startPosition < 0)
            return -1;

        int startRow = startPosition / 5;
        return currentDisplayMatrix[startColumn][startRow] == ShoesBallSymbolId
            ? startPosition
            : -1;
    }

    private void StopWinLineShoesBallIdle()
{
    foreach (int pos in wildStarterCells)
    {
        int column = pos % 5;
        int row = pos / 5;

        SpineAnimController controller = GetSpineController(column, row);
        if (controller != null)
        {
            controller.Stop();
            controller.gameObject.SetActive(false);
        }

        Image resultImage = GetNormalResultImage(column, row);
        if (resultImage != null && currentDisplayMatrix != null &&
            column < currentDisplayMatrix.Count && currentDisplayMatrix[column] != null &&
            row < currentDisplayMatrix[column].Count)
        {
            resultImage.sprite = GetSymbolSprite(currentDisplayMatrix[column][row]);
            SetNormalResultVisible(column, row, true);
        }

        SetWinBoxVisible(column, row, false);
    }

    wildStarterCells.Clear();
}

    private IEnumerator AnimateWinPositions(
        IEnumerable<int> flatPositions,
        int loopCountTarget,
        bool continueUntilNextSpin = false,
        System.Action onInitialLoopsComplete = null,
        ISet<int> positionsToKeepActive = null,
        int winBoxLineIndex = 0)
    {
        if (flatPositions == null) yield break;

        int rowLimit = VisibleRowCount;
        loopCountTarget = Mathf.Max(1, loopCountTarget);
        float loopDuration = Mathf.Max(0.01f, winSymbolLoopDuration);

        List<SpineAnimController> activeAnims = new List<SpineAnimController>();
        List<Vector2Int> activePositions = new List<Vector2Int>();
        List<int> activeFlatIndices = new List<int>();
        HashSet<int> preparedPositions = new HashSet<int>();
        Color winBoxColor = GetWinLineColor(winBoxLineIndex);
        Canvas.ForceUpdateCanvases();

        foreach (int flatIndex in flatPositions)
        {
            int row = flatIndex / 5;
            int col = flatIndex % 5;

            if (flatIndex < 0 || col >= 5 || row >= rowLimit || !preparedPositions.Add(flatIndex)) continue;
            if (!TryPrepareWinSymbol(col, row, out SpineAnimController controller)) continue;

            activeAnims.Add(controller);
            activePositions.Add(new Vector2Int(col, row));
            activeFlatIndices.Add(flatIndex);
        }

        // Activate every position before advancing the shared clock so all
        // symbols and WinBoxes begin on the same rendered frame.
        for (int index = 0; index < activeAnims.Count; index++)
        {
            Vector2Int position = activePositions[index];
            SetWinBoxVisible(position.x, position.y, true, winBoxColor);
        }

        if (activeAnims.Count > 0)
        {
            float phaseDuration = loopDuration * loopCountTarget;
            float elapsedTime = 0f;

            while (elapsedTime < phaseDuration)
            {
                for (int index = 0; index < activeAnims.Count; index++)
                {
                    activeAnims[index].SetSynchronizedTime(elapsedTime, loopDuration);
                }

                yield return null;
                elapsedTime += Time.deltaTime;
            }

            // Put every animation on the exact shared boundary in the same frame.
            for (int index = 0; index < activeAnims.Count; index++)
            {
                activeAnims[index].SetSynchronizedTime(phaseDuration, loopDuration);
            }
            elapsedTime = phaseDuration;

            onInitialLoopsComplete?.Invoke();

            for (int i = 0; i < activeAnims.Count; i++)
            {
                if (positionsToKeepActive != null && positionsToKeepActive.Contains(activeFlatIndices[i]))
                    continue;

                Vector2Int position = activePositions[i];
                ResetSymbolScale(position.x, position.y);
            }
        }
        else
        {
            yield return new WaitForSeconds(loopDuration * loopCountTarget);
            onInitialLoopsComplete?.Invoke();
        }
    }

    private void ShowWinLineTextOnIcon(int col, int row, double winAmount)
    {
        Image symbolImage = GetNormalResultImage(col, row);
        if (symbolImage == null) return;

        Transform textTransform = symbolImage.transform.Find("WinLineText");
        if (textTransform != null)
        {
            var tmpText = textTransform.GetComponent<TMPro.TMP_Text>();
            if (tmpText != null)
            {
                tmpText.text = winAmount.ToString("0.###");
            }
            AnimateTextScaleAppear(textTransform);
        }
    }

    private void HideAllWinLineTexts()
    {
        for (int col = 0; col < 5; col++)
        {
            for (int row = 0; row < VisibleRowCount; row++)
            {
                Image image = GetNormalResultImage(col, row);
                if (image != null)
                {
                    Transform textTransform = image.transform.Find("WinLineText");
                    if (textTransform != null)
                    {
                        textTransform.DOKill();
                        textTransform.localScale = Vector3.one;
                        textTransform.gameObject.SetActive(false);
                    }
                }
            }
        }
    }

    private void ShowWinLinePresentation(WinLine winLine)
    {
        HideWinLinePresentation();
        if (winLine == null || winLine.positions == null || winLine.positions.Count == 0) return;

        // Server lineIndex is zero-based, matching Line1 through Line40 in this list.
        int lineIndex = winLine.lineId;
        if (lineIndex >= 0 && lineIndex < winLineObjects.Count && winLineObjects[lineIndex] != null)
        {
            winLineObjects[lineIndex].SetActive(showWinLines);
        }

        int amountRow = GetWinAmountRow(winLine);
        TMPro.TMP_Text amountText = amountRow switch
        {
            0 => winAmountTopText,
            1 => winAmountMidText,
            2 => winAmountLowerMidText,
            _ => winAmountBottomText
        };

        if (amountText != null)
        {
            string amount = winLine.winAmount.ToString(
                "0.###",
                System.Globalization.CultureInfo.InvariantCulture);

            var builder = new System.Text.StringBuilder(amount.Length * 11);

            foreach (char character in amount)
            {
                if (character >= '0' && character <= '9')
                    builder.Append("<sprite=").Append(character - '0').Append('>');
                else if (character == '.')
                    builder.Append("<sprite=10>");
            }

            if (amountText.spriteAsset == null && winAmountTopText != null)
                amountText.spriteAsset = winAmountTopText.spriteAsset;

            amountText.richText = true;
            amountText.text = builder.ToString();
            amountText.gameObject.SetActive(true);
        }
    }

    private int GetWinAmountRow(WinLine winLine)
    {
        int centerReelIndex = gameManager != null && gameManager.gameConfig != null
            ? gameManager.gameConfig.reelCount / 2
            : 2;

        // Use the complete configured payline rather than only the winning
        // symbols. A partial win can stop before the centre reel, while its
        // line still crosses Top, Mid, or Bottom there.
        List<List<int>> paylines = gameManager?.gameConfig?.paylines;
        if (paylines != null &&
            winLine.lineId >= 0 && winLine.lineId < paylines.Count &&
            paylines[winLine.lineId] != null &&
            centerReelIndex >= 0 && centerReelIndex < paylines[winLine.lineId].Count)
        {
            return Mathf.Clamp(paylines[winLine.lineId][centerReelIndex], 0, VisibleRowCount - 1);
        }

        // Safe fallback for incomplete configuration data.
        foreach (int flatIndex in winLine.positions)
        {
            if (flatIndex % 5 == centerReelIndex)
            {
                return Mathf.Clamp(flatIndex / 5, 0, VisibleRowCount - 1);
            }
        }

        return Mathf.Clamp(winLine.positions[0] / 5, 0, VisibleRowCount - 1);
    }

    private void HideWinLinePresentation()
    {
        if (winLineObjects != null)
        {
            foreach (GameObject lineObject in winLineObjects)
            {
                if (lineObject != null) lineObject.SetActive(false);
            }
        }

        if (winAmountTopText) winAmountTopText.gameObject.SetActive(false);
        if (winAmountMidText) winAmountMidText.gameObject.SetActive(false);
        if (winAmountLowerMidText) winAmountLowerMidText.gameObject.SetActive(false);
        if (winAmountBottomText) winAmountBottomText.gameObject.SetActive(false);
    }

    private void SetWinBackgroundMaskVisible(bool visible)
    {
        if (winBackgroundMask != null)
        {
            winBackgroundMask.SetActive(visible);
        }
        else if (visible)
        {
            Debug.LogError("[SlotView] Assign the BlackFlim object used to dim non-winning slots.", this);
        }
    }

    private void AnimateTextScaleAppear(Transform textTransform, float popScale = 1.2f, float durationUp = 0.15f, float durationDown = 0.10f)
    {
        if (textTransform == null) return;
        textTransform.DOKill();
        textTransform.localScale = Vector3.zero;
        textTransform.gameObject.SetActive(true);

        Sequence seq = DOTween.Sequence();
        seq.Append(textTransform.DOScale(popScale, durationUp).SetEase(Ease.OutQuad));
        seq.Append(textTransform.DOScale(1.0f, durationDown).SetEase(Ease.InQuad));
        winTweens.Add(seq);
    }
    private void ResetSymbolScale(int col, int row)
    {
        SetWinBoxVisible(col, row, false);
        Image resultImage = GetNormalResultImage(col, row);
        if (resultImage != null)
        {
            resultImage.DOKill();
            resultImage.gameObject.SetActive(true);
            resultImage.transform.localScale = Vector3.one;
            // Restore alpha to full opacity
            Color c = resultImage.color;
            resultImage.color = new Color(c.r, c.g, c.b, 1f);
        }

        SpineAnimController controller = GetSpineController(col, row);
        if (controller != null)
        {
            controller.Stop();
            controller.gameObject.SetActive(false);
        }
        if (resultImage != null && currentDisplayMatrix != null && col < currentDisplayMatrix.Count &&
            currentDisplayMatrix[col] != null && row < currentDisplayMatrix[col].Count)
            resultImage.sprite = GetSymbolSprite(currentDisplayMatrix[col][row]);
        SetNormalResultVisible(col, row, true);
        PlayIdleAnimation(col, row);
    }


    private void AnimateWinSymbol(int column, int row)
    {
        int loopCount = (gameManager != null && (gameManager.isInFreeSpins || gameManager.isAutoPlaying)) ? 1 : winSymbolLoopCount;
        Sequence sequence = DOTween.Sequence();
        if (winLineBoxToAnimationDelay > 0f)
            sequence.AppendInterval(winLineBoxToAnimationDelay);
        sequence.AppendCallback(() => AnimateSymbolSingleLoop(column, row, loopCount));
        winTweens.Add(sequence);
    }

    private void KillWinTweens(bool stopCoroutine = true)
    {
        SetWinBackgroundMaskVisible(false);
        HideAllWinBoxes();
        foreach (var tween in winTweens)
        {
            tween?.Kill();
        }
        winTweens.Clear();

        if (stopCoroutine && winAnimationCoroutine != null)
        {
            StopCoroutine(winAnimationCoroutine);
            winAnimationCoroutine = null;
        }

        if (stopCoroutine && loopingWinSymbolsCoroutine != null)
        {
            StopCoroutine(loopingWinSymbolsCoroutine);
            loopingWinSymbolsCoroutine = null;
        }

        StopAnimationOverlays();

        HideAllWinLineTexts();
        HideWinLinePresentation();
    }

    #endregion


    internal List<List<int>> GetCurrentDisplayMatrix()
    {
        return currentDisplayMatrix;
    }

    internal bool IsSpinning()
    {
        return isSpinning;
    }


    private void KillAllTweens()
    {
        StopWildPanelEffects();
        if (stopSpinCoroutine != null)
        {
            StopCoroutine(stopSpinCoroutine);
            stopSpinCoroutine = null;
        }
        StopAllScatterAnticipationVisuals();

        foreach (var tween in spinTweens)
        {
            tween?.Kill();
        }
        spinTweens.Clear();

        for (int reelIndex = 0; reelIndex < reelCycleBaseDurations.Length; reelIndex++)
        {
            reelCycleBaseDurations[reelIndex] = 0f;
        }

        KillWinTweens();
    }

    #region Cleanup

    private void OnDestroy()
    {
        KillAllTweens();
    }

    #endregion
}

[System.Serializable]
public class ReelImages
{
    public List<Image> images = new List<Image>(16);
}
