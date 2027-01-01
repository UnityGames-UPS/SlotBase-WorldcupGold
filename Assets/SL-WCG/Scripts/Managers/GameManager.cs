using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] internal SocketIOManager socketManager;
    [SerializeField] internal UIManager uiManager;
    [SerializeField] private PopupManager popupManager;
    [SerializeField] private SlotView slotView;

    internal GameConfig gameConfig;
    internal PlayerData playerData;
    internal SpinResult lastResult;

    internal GameState currentState;
    internal SpinSpeed currentSpinSpeed;

    internal int currentBetIndex;
    internal double currentBetAmount;

    internal bool isAutoPlaying;
    internal int autoPlayTotalRounds;
    internal int autoPlayRemainingRounds;
    internal bool wasAutoPlayingBeforeFreeSpins;
    internal int savedAutoPlayRemainingRounds;
    internal int savedAutoPlayTotalRounds;

    internal bool isInFreeSpins;
    internal int freeSpinsRemaining;
    internal int freeSpinsUsed;
    internal bool waitingForFreeSpinStart;
    internal double CurrentFreeSpinWin => totalFreeSpinWin;
    internal ServerFreeGamesState CurrentFreeGamesState { get; private set; }
    private bool isFreeSpinPresentationPending;
    internal bool AreFreeSpinControlsLocked =>
        isInFreeSpins ||
        waitingForFreeSpinStart ||
        isFreeSpinPresentationPending ||
        lastResult?.freeSpinData?.isTriggered == true ||
        (lastResult?.freeGames?.active == true && lastResult.serverSpinsRemaining > 0);

    private int totalFreeSpinsAwarded;
    private double totalFreeSpinWin;

    internal bool isInitialized;
    internal bool initializationFailed;

    private Coroutine spinCoroutine;
    private bool stopRequested;
    private double balanceBeforeSpin;
    private double balanceAfterBet;

    // Longer than the ping check (about 12 seconds), so a lost connection is reported as one.
    private const float SpinAnswerTimeout = 15f;

    #region Initialization

    private void Start()
    {
        currentState = GameState.Initializing;
        currentSpinSpeed = SpinSpeed.Normal;
        waitingForFreeSpinStart = false;
        isInitialized = false;
        initializationFailed = false;
    }
    #if UNITY_EDITOR
   
    #endif

    internal void OnInitDataReceived(GameConfig config, PlayerData player)
    {
        gameConfig = config;
        //Debug.Log($"[Config] scatterSymbolId = {gameConfig.scatterSymbolId}");
        playerData = player;
        currentBetIndex = playerData.currentBetIndex;
        UpdateBetAmount();

        isInitialized = true;
        currentState = GameState.Idle;

        uiManager.OnGameInitialized();
    }

    #endregion

    #region Bet Management

    internal void IncreaseBet()
    {
        if (currentState != GameState.Idle || isAutoPlaying || AreFreeSpinControlsLocked) return;
        if (gameConfig == null || gameConfig.availableBets == null || gameConfig.availableBets.Count == 0) return;

        int maxIndex = gameConfig.availableBets.Count - 1;
        int nextIndex = currentBetIndex + 1;
        if (nextIndex > maxIndex)
        {
            nextIndex = 0;
        }

        if (nextIndex == maxIndex)
        {
            AudioManager.Instance?.PlayMaxBetReached();
        }
        else
        {
            AudioManager.Instance?.PlayBetPlusMinus();
        }

        SetBetIndex(nextIndex);
    }

    internal void DecreaseBet()
    {
        if (currentState != GameState.Idle || isAutoPlaying || AreFreeSpinControlsLocked) return;
        if (gameConfig == null || gameConfig.availableBets == null || gameConfig.availableBets.Count == 0) return;

        int maxIndex = gameConfig.availableBets.Count - 1;
        int nextIndex = currentBetIndex - 1;
        if (nextIndex < 0)
        {
            nextIndex = maxIndex;
        }

        if (nextIndex == maxIndex)
        {
            AudioManager.Instance?.PlayMaxBetReached();
        }
        else
        {
            AudioManager.Instance?.PlayBetPlusMinus();
        }

        SetBetIndex(nextIndex);
    }

    internal void SetBetIndex(int index)
    {
        if (AreFreeSpinControlsLocked) return;

        currentBetIndex = index;
        UpdateBetAmount();
        uiManager.UpdateBetDisplay();
        if (slotView != null) slotView.OnBetChanged();
    }

    private void UpdateBetAmount()
    {
        currentBetAmount = gameConfig.availableBets[currentBetIndex];
    }

    #endregion

    #region Spin Control
    
    internal void RequestSpin()
    {
        if (waitingForFreeSpinStart) return;
        if (AreFreeSpinControlsLocked && !isInFreeSpins) return;

        if (currentState != GameState.Idle && currentState != GameState.ShowingWin) return;
        if (!socketManager.isConnected) return;

        double totalPay = GetTotalPay();
        if (!isInFreeSpins && playerData.balance < totalPay)
        {
            if (popupManager != null)
            {
                popupManager.ShowInsufficientFundsError();
            }
            return;
        }

        StartSpin();
    }

    internal void RequestStop()
    {
        if (currentState == GameState.Spinning || currentState == GameState.Stopping)
        {
            if (isAutoPlaying)
            {
                StopAutoPlay();
            }
            else if (!isInFreeSpins)
            {
                stopRequested = true;
                slotView?.RequestManualStop();
                uiManager.DisableSpinButtonDuringStop();
            }
        }
    }

    private void StartSpin()
    {
        if (lastResult != null)
        {
            ProcessSpinResult();
        }

        lastResult = null;
        currentState = GameState.Spinning;
        stopRequested = false;

        balanceBeforeSpin = playerData.balance;
        // Deduct total pay from balance on spin start (except in free spins)
        if (!isInFreeSpins)
        {
            playerData.balance -= GetTotalPay();
            if (playerData.balance < 0) playerData.balance = 0;
        }
        balanceAfterBet = playerData.balance;

        uiManager.OnSpinStarted();

        if (slotView != null)
        {
            slotView.StartSpin();
        }
        Debug.Log($"[Spin request] betIndex={currentBetIndex} isInFreeSpins={isInFreeSpins} remaining={freeSpinsRemaining}");
        socketManager.SendSpinRequest(currentBetIndex, isInFreeSpins);

        if (spinCoroutine != null)
            StopCoroutine(spinCoroutine);
        spinCoroutine = StartCoroutine(SpinRoutine());
    }

    private IEnumerator SpinRoutine()
    {
        float waited = 0f;
        while (lastResult == null)
        {
            if (waited >= SpinAnswerTimeout)
            {
                spinCoroutine = null;
                OnSpinAnswerMissing();
                yield break;
            }

            yield return null;
            waited += Time.deltaTime;
        }

        currentState = GameState.Stopping;
        slotView?.SetPomPomMultipliers(BuildPomPomMap(lastResult));
        slotView?.SetTouchdownData(lastResult.touchdown);

        if (slotView != null && lastResult.resultMatrix != null)
        {
            if (stopRequested)
            {
                slotView.StopSpinTogether(lastResult.resultMatrix, OnReelsStoppedComplete);
            }
            else if (currentSpinSpeed == SpinSpeed.QuickSpin)
            {
                slotView.QuickStop(lastResult.resultMatrix, OnReelsStoppedComplete);
            }
            else
            {
                slotView.StopSpin(lastResult.resultMatrix, OnReelsStoppedComplete);
            }
        }
        else
        {
            OnReelsStoppedComplete();
        }
    }

    private void OnReelsStoppedComplete()
    {
        if (lastResult != null)
        {
            playerData = new PlayerData
            {
                balance = lastResult.playerData != null ? lastResult.playerData.balance : playerData.balance,
                currentBetIndex = lastResult.playerData != null ? lastResult.playerData.currentBetIndex : currentBetIndex
            };
        }

        if (lastResult != null && lastResult.winAmount > 0 && lastResult.winLines != null && lastResult.winLines.Count > 0)
        {
            bool isFreeSpinTrigger = lastResult.freeSpinData != null && lastResult.freeSpinData.isTriggered;

            currentState = GameState.ShowingWin;
            uiManager.OnSpinStopping(lastResult);
            uiManager.OnSpinCompleted(lastResult);

            if (!isFreeSpinTrigger)
            {
                AudioManager.Instance?.PlayNormalWin();
            }

            if (slotView != null)
            {
                slotView.ShowWinLineAnimation(lastResult.winLines, OnWinAnimationComplete);
            }
            else
            {
                OnWinAnimationComplete();
            }
        }
        else
        {
            uiManager.OnSpinStopping(lastResult);
            currentState = GameState.Idle;
            OnWinAnimationComplete();
        }
    }

    private void OnWinAnimationComplete()
    {
        if (currentState == GameState.ShowingWin)
            currentState = GameState.Idle;

        uiManager.EnableControlsAfterWinAnimation();

        StartCoroutine(ProcessSpecialFeaturesAfterWin());
    }

    internal void PlayScatterFlip()
{
    if (slotView != null) slotView.PlayScatterFlip();
}

    private const float PomPomEndPause = 0.4f;      // after the celebration, before the next step
    private const float NextFreeSpinDelay = 0.3f;

    private IEnumerator ProcessSpecialFeaturesAfterWin()
    {
        // Wait for an active feature presentation before continuing.
        while (uiManager.IsSpecialWinActive)
        {
            yield return null;
        }
        if (ShouldPlayPomPomCelebration())
        {
            yield return uiManager.PlayPomPomCelebration((int)lastResult.pomPom.totalMultiplier);

            // The win stays on screen for this short pause. When another free spin
            // follows, its own start delay is part of the pause and the spin clears the board.
            bool isNextFreeSpinReady = freeSpinsRemaining > 0 && lastResult.freeSpinData?.isTriggered != true;
            yield return new WaitForSeconds(isNextFreeSpinReady
                ? Mathf.Max(0f, PomPomEndPause - NextFreeSpinDelay)
                : PomPomEndPause);

            if (isNextFreeSpinReady)
            {
                ProcessSpinResult();
                yield break;
            }

            slotView?.EndPomPomWin();
            if (lastResult.freeSpinData?.isTriggered != true)
            {
                ProcessSpinResult();
                yield break;
            }
        }

        if (lastResult != null && lastResult.freeSpinData != null && lastResult.freeSpinData.isTriggered)
        {
            yield return StartCoroutine(DelayScatterTriggerResult());
            yield break;
        }

        ResumeAfterSpecialFeature();
    }

    private void ResumeAfterSpecialFeature()
    {
        if (isAutoPlaying || isInFreeSpins)
        {
            StartCoroutine(DelayBeforeNextRound());
        }
        else
        {
            ProcessSpinResult();
        }
    }

    private IEnumerator DelayScatterTriggerResult()
    {
        if (slotView != null)
        {
            slotView.AnimateAllScatters(2);
        }

        yield return new WaitForSeconds(2f);
        ProcessSpinResult();
    }

    private IEnumerator DelayBeforeNextRound()
    {
        float delayTime = currentSpinSpeed == SpinSpeed.QuickSpin ? 0.3f : 0.5f;
        yield return new WaitForSeconds(delayTime);

        // Keep feature presentations in control of when the next round can start.
        while (uiManager.IsSpecialWinActive)
        {
            yield return null;
        }

        ProcessSpinResult();
    }

    /// <summary>
    /// The server rejected the spin or its result could not be read. Stops the
    /// reels, corrects the balance and tells the player.
    /// </summary>
    /// <param name="serverBalance">The balance sent with the failed result, if there was one.</param>
    internal void OnSpinFailed(double? serverBalance)
    {
        // Only the spin that is still waiting for its result can fail.
        if (currentState != GameState.Spinning || lastResult != null) return;

        if (spinCoroutine != null)
        {
            StopCoroutine(spinCoroutine);
            spinCoroutine = null;
        }

        currentState = GameState.Stopping;
        if (slotView != null)
            slotView.StopFailedSpin(() => FinishFailedSpin(serverBalance));
        else
            FinishFailedSpin(serverBalance);
    }

    private void FinishFailedSpin(double? serverBalance)
    {
        if (currentState != GameState.Stopping) return;   // disconnected while the reels were stopping

        // Without a server balance, undo the bet taken at spin start, unless a
        // balance sync has already corrected it.
        if (serverBalance.HasValue)
            playerData.balance = serverBalance.Value;
        else if (playerData.balance == balanceAfterBet)
            playerData.balance = balanceBeforeSpin;

        currentState = GameState.Idle;
        if (isAutoPlaying) StopAutoPlay();
        uiManager.OnSpinCompleted();

        if (popupManager != null)
            popupManager.ShowErrorPopup("Spin Failed", "Something went wrong with that spin. Please try again.", false);

        // Free spins play by themselves, so try the same spin again after OKAY.
        if (isInFreeSpins) StartCoroutine(RetryFreeSpinAfterError());
    }

    /// <summary>
    /// The server is connected but never answered the spin. It may still have taken
    /// the bet, so the balance is not guessed: the player has to restart the game.
    /// </summary>
    private void OnSpinAnswerMissing()
    {
        Debug.LogError($"[Spin] No answer from the server after {SpinAnswerTimeout} seconds.");

        // Stays in Stopping, so no other spin can start before the restart.
        currentState = GameState.Stopping;
        if (isAutoPlaying) StopAutoPlay();
        socketManager.StopPingRoutine();   // its popup would replace the one below

        if (slotView != null)
            slotView.StopFailedSpin(ShowSpinAnswerMissingPopup);
        else
            ShowSpinAnswerMissingPopup();
    }

    private void ShowSpinAnswerMissingPopup()
    {
        if (currentState != GameState.Stopping) return;   // disconnected while the reels were stopping

        if (popupManager != null)
            popupManager.ShowErrorPopup("Connection Problem", "The server did not answer. Please restart the game.", true);
    }

    private IEnumerator RetryFreeSpinAfterError()
    {
        yield return new WaitForSeconds(1f);
        while (popupManager != null && popupManager.IsAnyPopupActive())
        {
            yield return null;
        }

        if (isInFreeSpins) RequestSpin();
    }

    internal void OnSpinResultReceived(SpinResult result)
    {
        if (currentState != GameState.Spinning)
        {
            Debug.LogWarning($"[Spin] Ignoring a result that arrived while the game was {currentState}.");
            return;
        }

        Debug.Log($"[FreeSpin sync] clientInFree={isInFreeSpins} clientRemaining={freeSpinsRemaining} serverRemaining={(result.hasServerSpinsRemaining ? result.serverSpinsRemaining.ToString() : "none")} pomPom={result?.pomPom?.active} win={result?.winAmount}");
        lastResult = result;
        CurrentFreeGamesState = result?.freeGames;

        if (result?.freeSpinData != null && result.freeSpinData.isTriggered)
        {
            uiManager?.DisableSpinButtonInteraction();
        }

        if (isInFreeSpins)
        {
            ApplyFreeGamesState(result);
        }
    }
      
    private static Dictionary<int, int> BuildPomPomMap(SpinResult result)
    {
    var map = new Dictionary<int, int>();
      ServerPomPomInfo info = result?.pomPom;
       if (info == null || !info.active || info.individualMultipliers == null) return map;

        foreach (ServerPomPomMultiplier entry in info.individualMultipliers)
        if (entry?.position != null)
        map[entry.position.row * 5 + entry.position.col] = entry.multiplier;
        return map;
    }

    /// <summary>
    /// True when the client is in free spins but the server handled this spin as a
    /// normal paid one: not a free spin, no remaining count, and no new trigger.
    /// </summary>
    private bool HasServerEndedFreeSpins(SpinResult result)
    {
        return isInFreeSpins &&
            !result.isServerFreeSpin &&
            !result.isFreeSpinActive &&
            !result.hasServerSpinsRemaining &&
            result.freeSpinData?.isTriggered != true;
    }

    private void ApplyFreeGamesState(SpinResult result)
    {
        if (HasServerEndedFreeSpins(result))
        {
            Debug.LogWarning($"[FreeSpin desync] The server ended the free spins with {freeSpinsRemaining} left on the client. Ending them after this spin.");

            // ProcessSpinResult sees 0 remaining and opens the normal end screen.
            // This spin was paid, so its win stays out of the free spins total.
            freeSpinsRemaining = 0;
            uiManager.UpdateFreeSpinCount(freeSpinsUsed, totalFreeSpinsAwarded);
            return;
        }

        ServerFreeGamesState state = result.freeGames;

        if (state != null)
        {
            int previousTotal = totalFreeSpinsAwarded;
            totalFreeSpinsAwarded = Mathf.Max(0, state.totalSpins);

            if (state.retriggered && result.freeSpinData != null)
            {
                result.freeSpinData.spinsAwarded =
                    Mathf.Max(0, totalFreeSpinsAwarded - previousTotal);
            }

            totalFreeSpinWin = System.Math.Max(0, state.featureWin ?? state.totalWinCash
                ?? (totalFreeSpinWin + result.winAmount));
        }
        else
        {
            if (result.freeSpinData?.isTriggered == true)
            {
                totalFreeSpinsAwarded += Mathf.Max(0, result.freeSpinData.spinsAwarded);
            }

            totalFreeSpinWin += result.winAmount;
        }

        if (result.hasServerSpinsRemaining)
        {
            freeSpinsRemaining = result.serverSpinsRemaining;
        }
        else
        {
            int spinsAwardedThisRound = result.freeSpinData?.isTriggered == true
                ? Mathf.Max(0, result.freeSpinData.spinsAwarded)
                : 0;
            freeSpinsRemaining = Mathf.Max(0, freeSpinsRemaining - 1 + spinsAwardedThisRound);
        }
        freeSpinsUsed = Mathf.Max(0, totalFreeSpinsAwarded - freeSpinsRemaining);

        bool isRetrigger = result.freeSpinData?.isTriggered == true
            && result.freeSpinData.spinsAwarded > 0;

        // Keep the old counter visible during an extra-games announcement.
        if (!isRetrigger)
        {
            uiManager.UpdateFreeSpinCount(freeSpinsUsed, totalFreeSpinsAwarded);
        }
    }

    internal bool ShouldPlayPomPomCelebration()
    {
        return isInFreeSpins && lastResult?.pomPom != null && lastResult.pomPom.active &&
        lastResult.pomPom.totalMultiplier > 0 && lastResult.winAmount > 0;
    }

    private void ProcessSpinResult()
    {
        playerData = lastResult.playerData;

        uiManager.OnSpinCompleted(lastResult);

        bool isFreeSpinRetrigger =
            isInFreeSpins &&
            lastResult.freeSpinData != null &&
            lastResult.freeSpinData.isTriggered &&
            lastResult.freeSpinData.spinsAwarded > 0;
        int retriggeredSpins = isFreeSpinRetrigger
            ? lastResult.freeSpinData.spinsAwarded
            : 0;

        int serverSpinsRemaining = lastResult.serverSpinsRemaining;
        if (isInFreeSpins && lastResult.hasServerSpinsRemaining &&
            freeSpinsRemaining != serverSpinsRemaining)
        {
            freeSpinsRemaining = serverSpinsRemaining;
        }

        bool hasActiveServerSession =
            lastResult.freeGames?.active == true &&
            !lastResult.freeGames.isCompleted &&
            lastResult.serverSpinsRemaining > 0;
        bool hasFreeSpinTrigger = lastResult.freeSpinData?.isTriggered == true;

        if (!isInFreeSpins && (hasActiveServerSession || hasFreeSpinTrigger))
        {
            StartFreeSpins(lastResult.freeSpinData?.spinsAwarded ?? lastResult.serverSpinsRemaining);
            lastResult = null;
            return;
        }

        if (isFreeSpinRetrigger)
        {
            // The server has already included the newly awarded games in the
            // remaining count. Pause here so Start can be shown again without
            // resetting the accumulated feature win or session state.
            waitingForFreeSpinStart = true;
            currentState = GameState.Idle;
            lastResult = null;
            uiManager.OnFreeSpinsRetriggered(retriggeredSpins);
            return;
        }

        lastResult = null;

        if (isAutoPlaying && !isInFreeSpins)
        {
            if (autoPlayTotalRounds != -1)
            {
                autoPlayRemainingRounds--;
            }

            uiManager.UpdateAutoPlayCount();

            if (autoPlayTotalRounds != -1 && autoPlayRemainingRounds <= 0)
            {
                currentState = GameState.Idle;
                StopAutoPlay();
            }
            else
            {
                // Before requesting the next spin, verify the player can still afford it.
                // If not, stop autoplay (restores all UI) then show the popup.
                double totalPay = GetTotalPay();
                if (playerData.balance < totalPay)
                {
                    currentState = GameState.Idle;
                    StopAutoPlay();
                    if (popupManager != null) popupManager.ShowInsufficientFundsError();
                }
                else
                {
                    currentState = GameState.Idle;
                    RequestSpin();
                }
            }
        }
        else if (isInFreeSpins)
        {
            if (freeSpinsRemaining <= 0)
            {
                EndFreeSpins(totalFreeSpinWin, freeSpinsUsed);
            }
            else
            {
                currentState = GameState.Idle;
                StartCoroutine(DelayBeforeNextFreeSpin());
            }
        }
        else
        {
            currentState = GameState.Idle;
        }
    }

    #endregion

    #region Spin Speed Control

    internal void SetSpinSpeed(SpinSpeed speed)
    {
        currentSpinSpeed = speed;
        slotView?.OnSpinSpeedChanged(speed);
    }

    #endregion



    #region Auto Play

    internal void StartAutoPlay(int rounds)
    {
        if (currentState != GameState.Idle || AreFreeSpinControlsLocked) return;

        // Check balance BEFORE locking any UI — if insufficient, show popup and bail.
        double totalPay = GetTotalPay();
        if (playerData.balance < totalPay)
        {
            if (popupManager != null) popupManager.ShowInsufficientFundsError();
            return;
        }

        isAutoPlaying = true;
        autoPlayTotalRounds = rounds;
        autoPlayRemainingRounds = rounds;
        wasAutoPlayingBeforeFreeSpins = false;

        uiManager.OnAutoPlayStarted();
        RequestSpin();
    }

    internal void StopAutoPlay()
    {
        isAutoPlaying = false;
        autoPlayRemainingRounds = 0;
        wasAutoPlayingBeforeFreeSpins = false;

        uiManager.OnAutoPlayStopped();
    }

    internal bool ShouldResumeAutoPlay()
    {
        return wasAutoPlayingBeforeFreeSpins && (savedAutoPlayTotalRounds == -1 || savedAutoPlayRemainingRounds > 0);
    }

    internal void ResumeAutoPlay()
    {
        if (AreFreeSpinControlsLocked || !ShouldResumeAutoPlay()) return;

        int remaining = savedAutoPlayRemainingRounds;
        int total = savedAutoPlayTotalRounds;
        wasAutoPlayingBeforeFreeSpins = false;

        if (currentState != GameState.Idle) return;

        double totalPay = GetTotalPay();
        if (playerData.balance < totalPay)
        {
            if (popupManager != null) popupManager.ShowInsufficientFundsError();
            return;
        }

        isAutoPlaying = true;
        autoPlayTotalRounds = total;
        autoPlayRemainingRounds = remaining;

        uiManager.OnAutoPlayStarted();
        RequestSpin();
    }

    #endregion

    #region Free Spins

    private void StartFreeSpins(int spins)
    {
        isFreeSpinPresentationPending = true;
        ServerFreeGamesState state = CurrentFreeGamesState;
        bool resumeExisting = state?.active == true && !state.isCompleted;

        isInFreeSpins = true;
        freeSpinsRemaining = Mathf.Max(0, state?.spinsRemaining ?? spins);
        totalFreeSpinsAwarded = Mathf.Max(0, state?.totalSpins ?? spins);
        freeSpinsUsed = Mathf.Max(0, totalFreeSpinsAwarded - freeSpinsRemaining);
        totalFreeSpinWin = System.Math.Max(0, state?.featureWin ?? state?.totalWinCash ?? 0);
        waitingForFreeSpinStart = true;
        AudioManager.Instance?.PlayFreeSpinBg();

        int prevTotal = autoPlayTotalRounds;
        int prevRemaining = autoPlayRemainingRounds;

        if (isAutoPlaying)
        {
            StopAutoPlay();
            wasAutoPlayingBeforeFreeSpins = true;
            savedAutoPlayTotalRounds = prevTotal;
            savedAutoPlayRemainingRounds = (prevTotal != -1) ? (prevRemaining - 1) : -1;
        }

        double triggeringGameWin = System.Math.Max(0,
            CurrentFreeGamesState?.gameWin ?? lastResult?.winAmount ?? 0);
        uiManager.OnFreeSpinsStarted(freeSpinsRemaining, triggeringGameWin, resumeExisting);

        currentState = GameState.Idle;
    }

    internal void StartFirstFreeSpin()
    {
        waitingForFreeSpinStart = false;

        StartCoroutine(DelayBeforeFirstFreeSpin());
    }

    internal void ContinueFreeSpinsAfterRetrigger()
    {
        if (!isInFreeSpins || !waitingForFreeSpinStart) return;

        waitingForFreeSpinStart = false;
        currentState = GameState.Idle;
        StartCoroutine(DelayBeforeFirstFreeSpin());
    }


    private IEnumerator DelayBeforeFirstFreeSpin()
    {
        yield return new WaitForSeconds(0.5f);
        RequestSpin();
    }

    private IEnumerator DelayBeforeNextFreeSpin()
    {
        yield return new WaitForSeconds(NextFreeSpinDelay);

        // Preserve the free-game presentation lock between rounds.
        while (uiManager.IsSpecialWinActive)
        {
            yield return null;
        }

        RequestSpin();
    }

    private void EndFreeSpins(double totalRoundWin, int totalSpinsUsed)
    {
        isFreeSpinPresentationPending = true;
        isInFreeSpins = false;
        freeSpinsRemaining = 0;
        totalFreeSpinsAwarded = 0;

        uiManager.OnFreeSpinsEnded(totalRoundWin, totalSpinsUsed);

        currentState = GameState.Idle;
    }

    internal void ShowNormalReels()
    {
        slotView?.ReplacePomPomBadgesWithScatter();
    }

    internal void CompleteFreeSpinPresentation()
    {
        isFreeSpinPresentationPending = false;
    }

    #endregion

    #region Connection Events

    internal void OnDisconnected()
    {
        if (spinCoroutine != null)
        {
            StopCoroutine(spinCoroutine);
            spinCoroutine = null;
        }

        wasAutoPlayingBeforeFreeSpins = false;
        if (isAutoPlaying)
        {
            StopAutoPlay();
        }

        currentState = GameState.Idle;
        // Note: The disconnection popup is shown by SocketIOManager.OnSocketDisconnected()
        // to avoid duplicates. GameManager only cleans up state here.
    }

    internal void ExitGame()
    {
        socketManager.CloseSocket();

    }

    #endregion

    #region Helper Methods

    internal double GetTotalPay()
    {
        int activeLines = gameConfig != null && gameConfig.paylineCount > 0
            ? gameConfig.paylineCount
            : 40;
        return currentBetAmount * activeLines;
    }

    internal bool CanAffordBet()
    {
        double totalPay = GetTotalPay();
        return playerData.balance >= totalPay;
    }

    internal bool IsSpinning()
    {
        return currentState == GameState.Spinning || currentState == GameState.Stopping;
    }

    /// <summary>
    /// Returns true if at least one scatter symbol appears anywhere in the result matrix.
    /// Uses the server-configured scatterSymbolId (default 12) as the reference ID.
    /// </summary>
    private bool ResultMatrixHasScatter(List<List<int>> matrix)
    {
        if (matrix == null) return false;

        int scatterId = gameConfig != null ? gameConfig.scatterSymbolId : 1;

        foreach (var col in matrix)
        {
            if (col == null) continue;
            foreach (int sym in col)
            {
                if (sym == scatterId) return true;
            }
        }

        return false;
    }

    #endregion
}
