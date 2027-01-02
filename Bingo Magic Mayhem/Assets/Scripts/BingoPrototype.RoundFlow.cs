using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using BingoMagicMayhem.Cosmetics;
using BingoMagicMayhem.Infrastructure;
using BingoMagicMayhem.Jackpot;
using BingoMagicMayhem.Multiplayer;
using BingoMagicMayhem.Rounds;
using BingoMagicMayhem.UI.Common;
using BingoMagicMayhem.UI.Bazaar;
using BingoMagicMayhem.UI.Collections;
using BingoMagicMayhem.UI.Coven;
using BingoMagicMayhem.UI.Den;
using BingoMagicMayhem.UI.Friends;
using BingoMagicMayhem.UI.Inbox;
using BingoMagicMayhem.UI.Leaderboard;
using BingoMagicMayhem.UI.Market;
using BingoMagicMayhem.UI.Rewards;
using BingoMagicMayhem.UI.RoomEntry;
using BingoMagicMayhem.UI.Trail;
using BingoMagicMayhem.UI.Navigation;
using BingoMagicMayhem.UI.Profile;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Round flow: auto-caller, calling numbers, round completion and end countdowns, room bingo pool and restore.
// Split out of BingoPrototype.cs to keep that file manageable.
public partial class BingoPrototype
{
    private void TickAutoCaller()
    {
        if (roundEndCoordinator.CountdownActive)
        {
            return;
        }

        if (roundFlow.IsActive && AreCallsPausedForTip())
        {
            if (timerText != null)
            {
                timerText.text = "Paused";
            }

            return;
        }

        if (timerText != null)
        {
            timerText.text = roundFlow.IsActive ? $"{Mathf.Max(0f, roundFlow.NextCallTimer):0.0}s" : "Stopped";
        }

        if (!roundFlow.TickAutoCallTimer(Time.deltaTime))
        {
            return;
        }

        CallNumber();
    }

    private void CallNumber()
    {
        float calledAtTime = Time.time;
        int calledNumber;
        if (prototypeMultiplayerRuntime?.PresentationFacade != null)
        {
            PrototypeMultiplayerCallResult callResult =
                prototypeMultiplayerRuntime.PresentationFacade.TryEmitAuthoritativeCallAndBuildResult(roundFlow.IsActive);
            MatchCallEvent authoritativeCall = callResult?.CallEvent;
            if (authoritativeCall == null
                || !roundFlow.RegisterAuthoritativeCall(authoritativeCall.CalledNumber, calledAtTime))
            {
                StartFinalBallCountdown("No more numbers to call.");
                return;
            }

            calledNumber = authoritativeCall.CalledNumber;
            ApplyPrototypeMultiplayerPresentationState(callResult.PresentationState);
        }
        else if (!roundFlow.TryCallNext(calledAtTime, out calledNumber))
        {
            StartFinalBallCountdown("No more numbers to call.");
            return;
        }

        if (powerUps.ClairvoyanceActive)
        {
            StartCoroutine(TriggerClairvoyanceAlert(calledNumber));
        }

        if (calledNumberText != null)
        {
            calledNumberText.fontSize = 46;
            calledNumberText.text = $"{GetBingoLetter(calledNumber)}-{calledNumber}";
        }

        if (ballsLeftText != null)
        {
            ballsLeftText.text = Mathf.Max(0, GetActiveMaxBallCalls() - roundFlow.History.Count).ToString();
        }

        RefreshCalledBallDisplays();
        if (wildPickActive)
        {
            RefreshWildPickHighlights(); // a called number is daubed normally, not with the wild
        }

        BingoMagicMayhem.Audio.GameAudio.Play(BingoMagicMayhem.Audio.GameSound.BallCalled);
        if (calledNumberText != null)
        {
            StartCoroutine(PopScale(calledNumberText.transform));
        }

        if (!IsBlackoutRoom())
        {
            MaybeSimulatedPlayersClaimBingo();
        }

        if (statusText != null)
        {
            statusText.text = HasNumberOnAnyCard(calledNumber)
                ? "Called number is on one of your cards. Daub quickly for bonus XP."
                : "No match across your visible cards. Stay ready.";
        }

        BingoRoundEndDecision callDecision = BingoRoundEndRules.ResolvePostProgressDecision(
            IsBlackoutRoom(),
            false,
            IsPrototypeBingoPoolExhausted(),
            $"Room bingo pool exhausted. You claimed {GetTotalBingos()}, simulated players claimed {rewards.SimulatedBingosClaimed}.",
            IsStandardCoverageLimitReached(),
            "Standard room coverage limit reached.");
        if (TryStartResolvedRoundEndCountdown(callDecision))
        {
            return;
        }

        if (roundFlow.IsMaxCallLimitReached(GetActiveMaxBallCalls()))
        {
            StartFinalBallCountdown("Max balls reached.");
        }
    }

    private void CompleteRound(string reason)
    {
        finalBallCountdownRoutine = null;
        roundEndCoordinator.CompleteCountdown();
        if (gameplayPowerUpBurstText != null)
        {
            gameplayPowerUpBurstText.gameObject.SetActive(false);
        }

        roundFlow.StopRound();
        PublishPrototypeRoundEnd(reason);

        if (rewardPreviewShown)
        {
            return;
        }

        rewardPreviewShown = true;
        if (!powerUps.ClairvoyanceActive && HasMissedDaubs())
        {
            allCalledVisible = true;
        }

        RefreshCalledBallDisplays(); // always, or an open list keeps numbers that were daubed in the last seconds

        RewardPreview preview = BuildRoundRewardPreview(reason);
        pendingRewardPreview = preview;
        HoldRoundPrizes(preview); // exactly what the summary shows, until Collect
        TrackPrototypeAnalytics(
            PrototypeAnalyticsEvents.RoundCompleted,
            PrototypeAnalyticsPayloadFactory.CreateRoundCompletedJson(
                selectedCardCount,
                manaBetPerCard,
                inventory.IsRoomRestored(RealmContentCatalog.ActivePrototypeRoom),
                reason,
                preview));
        if (statusText != null)
        {
            statusText.text = preview.GetStatusLine();
        }

        ShowBingoReview(() =>
        {
            BingoMagicMayhem.Audio.GameAudio.Play(BingoMagicMayhem.Audio.GameSound.RoundComplete);
            ShowRewardPreview(preview);
        });
    }

    private RewardPreview BuildRoundRewardPreview(string reason)
    {
        RollNewBingosForJackpot();
        return RewardPreview.Build(playerCards, rewards, cellRewards, selectedCardCount, manaBetPerCard, reason, fortuneDoublePrizeActive, placedSigilBonusBingos, inventory.GetBlackoutReservePercent(), jackpotBingoWon, inventory.GetJackpotDryStreak());
    }

    // Each bingo is rolled once, as it lands. One round wins at most one spin this way; a 5/5 card still earns its own.
    private void RollNewBingosForJackpot()
    {
        if (IsBlackoutRoom())
        {
            return;
        }

        for (int card = 0; card < playerCards.Count; card++)
        {
            for (; jackpotBingosRolledByCard[card] < playerCards.GetBingoCount(card); jackpotBingosRolledByCard[card]++)
            {
                RollBingoForJackpot(card);
            }
        }

        while (jackpotBingosRolled < GetTotalBingos())
        {
            RollBingoForJackpot(-1); // what is left are Presto's bonus bingos
        }
    }

    private void RollBingoForJackpot(int cardIndex)
    {
        jackpotBingosRolled++;
        if (jackpotBingoWon || !JackpotBingo.Wins(inventory.GetJackpotDryStreak(), Random.value))
        {
            return;
        }

        jackpotBingoWon = true;
        jackpotBingoCardIndex = cardIndex;
        if (visibleCardBingoTexts.TryGetValue(cardIndex, out Text cardText) && cardText != null)
        {
            cardText.text = GetCardBingoText(cardIndex);
        }

        if (bingoBannerText != null)
        {
            bingoBannerText.text = GetBingoBannerText();
        }
    }

    private void AnnounceJackpotBingo()
    {
        if (!jackpotBingoWon || jackpotBingoAnnounced || roundEndCoordinator.CountdownActive)
        {
            return; // won during the countdown: the cards screen and the summary still show it
        }

        jackpotBingoAnnounced = true;
        jackpotBurstUntil = 0f;
        ShowPowerUpBurst("JACKPOT BINGO! SPIN WON");
        jackpotBurstUntil = Time.time + 1.3f; // nothing else covers it
        BingoMagicMayhem.Audio.GameAudio.Play(BingoMagicMayhem.Audio.GameSound.Jackpot);
    }

    // Called after every daub: whatever the round has won so far goes into the save, in case the app closes.
    private void HoldRoundPrizesSoFar()
    {
        string progress = $"{cellRewards.CollectedRewards.Count}|{GetTotalBingos()}|{fortuneDoublePrizeActive}";
        if (rewardPreviewShown || progress == heldRoundProgress)
        {
            return;
        }

        heldRoundProgress = progress;
        HoldRoundPrizes(BuildRoundRewardPreview("The game closed early."));
        AnnounceJackpotBingo();
    }

    private void HoldRoundPrizes(RewardPreview preview)
    {
        inventory.HoldRound(preview);
        WebBridge.FlushIfDirty(force: true); // a browser tab can close at any moment
    }

    private void StartFinalBallCountdown(string reason)
    {
        StartRoundEndCountdown(BingoRoundEndRules.CreateFinalBallDecision(reason));
    }

    private void StartBlackoutCompletionCountdown()
    {
        RefreshRoomPoolTexts();
        if (bingoBannerText != null)
        {
            bingoBannerText.text = GetBingoBannerText();
        }

        ShowPowerUpBurst("BLACKOUT COMPLETE");
        StartRoundEndCountdown(BingoRoundEndRules.CreateBlackoutCompleteDecision());
    }

    private void StartRoomPoolCountdown(string reason)
    {
        RefreshRoomPoolTexts();
        if (bingoBannerText != null)
        {
            bingoBannerText.text = GetBingoBannerText();
        }

        StartRoundEndCountdown(BingoRoundEndRules.CreateRoomPoolExhaustedDecision(reason));
    }

    private bool TryStartResolvedRoundEndCountdown(BingoRoundEndDecision decision)
    {
        if (decision == null || !decision.ShouldStartCountdown)
        {
            return false;
        }

        if (decision.Kind == BingoRoundEndReasonKind.BlackoutComplete)
        {
            RefreshRoomPoolTexts();
            if (bingoBannerText != null)
            {
                bingoBannerText.text = GetBingoBannerText();
            }

            ShowPowerUpBurst("BLACKOUT COMPLETE");
        }
        else if (decision.Kind == BingoRoundEndReasonKind.RoomPoolExhausted)
        {
            RefreshRoomPoolTexts();
            if (bingoBannerText != null)
            {
                bingoBannerText.text = GetBingoBannerText();
            }
        }

        StartRoundEndCountdown(decision);
        return true;
    }

    private void StartRoundEndCountdown(BingoRoundEndDecision decision)
    {
        if (!roundEndCoordinator.TryBeginCountdown(decision, rewardPreviewShown))
        {
            return;
        }

        activePrototypeRoundEndDecision = decision;
        StopPowerUpBurst();
        finalBallCountdownRoutine = StartCoroutine(RoundEndCountdownRoutine(decision));
    }

    private IEnumerator RoundEndCountdownRoutine(BingoRoundEndDecision decision)
    {
        for (int seconds = 5; seconds >= 1; seconds--)
        {
            if (rewardPreviewShown)
            {
                finalBallCountdownRoutine = null;
                roundEndCoordinator.CancelCountdown();
                yield break;
            }

            BingoMagicMayhem.Audio.GameAudio.Play(BingoMagicMayhem.Audio.GameSound.CountdownTick);
            string latestCallLabel = roundFlow.History.Count > 0
                ? $"{GetBingoLetter(roundFlow.History[0])}-{roundFlow.History[0]}"
                : "";
            BingoRoundCountdownDisplayState countdownDisplay = BingoRoundCountdownPresenter.Build(seconds, latestCallLabel, decision.CountdownMessage);

            if (timerText != null)
            {
                timerText.text = countdownDisplay.TimerLabel;
            }

            if (calledNumberText != null)
            {
                calledNumberText.fontSize = 30;
                calledNumberText.text = countdownDisplay.CalledNumberLabel;
            }

            if (ballsLeftText != null)
            {
                ballsLeftText.text = countdownDisplay.BallsLeftLabel;
            }

            if (gameplayPowerUpBurstText != null)
            {
                gameplayPowerUpBurstText.text = countdownDisplay.BurstLabel;
                gameplayPowerUpBurstText.color = new Color(0.72f, 0.95f, 1f, 1f);
                gameplayPowerUpBurstText.gameObject.SetActive(true);
            }

            if (statusText != null)
            {
                statusText.text = countdownDisplay.StatusLabel;
            }

            yield return new WaitForSeconds(1f);
        }

        ResolveUnusedWildPick(); // while the countdown is still active, so it cannot start another one
        finalBallCountdownRoutine = null;
        roundEndCoordinator.CompleteCountdown();
        if (gameplayPowerUpBurstText != null)
        {
            gameplayPowerUpBurstText.gameObject.SetActive(false);
        }

        if (!rewardPreviewShown)
        {
            CompleteRound(decision.Reason);
        }
    }

    private void StopFinalBallCountdown()
    {
        if (finalBallCountdownRoutine != null)
        {
            StopCoroutine(finalBallCountdownRoutine);
        }

        finalBallCountdownRoutine = null;
        roundEndCoordinator.CancelCountdown();
    }

    private void StopRoundAndClearCalledHistory()
    {
        roundFlow.ResetSession();
    }

    private int GetActiveMaxBallCalls()
    {
        if (IsBlackoutRoom())
        {
            return roomRules.GetBlackoutMaxBallCalls();
        }

        int baseMaxCalls = roomRules.GetMaxBallCalls(selectedCardCount, GetActiveProgression().GetPrizeBet(manaBetPerCard)); // rank never adds balls
        return Mathf.Max(EconomyTuning.Current.StandardRounds.MinCalls, baseMaxCalls - GetPowerUpAssistedCallPenalty());
    }

    private int GetPowerUpAssistedCallPenalty()
    {
        if (selectedCardCount <= 0 || powerUpAssistedMarks <= 0)
        {
            return 0;
        }

        int averageAssistedMarks = Mathf.CeilToInt((float)powerUpAssistedMarks / selectedCardCount);
        return averageAssistedMarks * EconomyTuning.Current.StandardRounds.FewerCallsPerFreeDaub;
    }

    private bool IsStandardCoverageLimitReached()
    {
        int totalMarked = 0;
        for (int index = 0; index < playerCards.Count; index++)
        {
            totalMarked += playerCards.CountMarkedPlayable(index);
        }

        return BingoRoundEndRules.IsStandardCoverageLimitReached(
            IsBlackoutRoom(),
            playerCards.Count,
            totalMarked,
            selectedCardCount);
    }

    private bool TryStartStandardCoverageCountdown(string reason)
    {
        if (!IsBlackoutRoom() && IsStandardCoverageLimitReached())
        {
            StartRoundEndCountdown(BingoRoundEndRules.CreateStandardCoverageDecision(reason));
            return true;
        }

        return false;
    }

    private void RestoreActiveRoom()
    {
        if (!IsRoomUnlocked(RealmContentCatalog.ActivePrototypeRoomIndex))
        {
            return;
        }

        int restoreMana = RealmContentCatalog.ActivePrototypeRoom.Progression.RestoreManaReward;
        int restoredRealmIndex = RealmContentCatalog.ActivePrototypeRealmIndex;
        int nextRoomIndex = RealmContentCatalog.ActivePrototypeRoomIndex + 1;
        bool nextRoomWasOpen = IsRoomUnlocked(nextRoomIndex);
        bool nextRealmWasOpen = IsRealmUnlocked(restoredRealmIndex + 1);
        if (!inventory.TryRestoreActiveRoom())
        {
            return;
        }

        BingoMagicMayhem.Audio.GameAudio.Play(BingoMagicMayhem.Audio.GameSound.RoomRestored);
        TrackPrototypeAnalytics(
            PrototypeAnalyticsEvents.RoomRestored,
            PrototypeAnalyticsPayloadFactory.CreateRoomRestoredJson(
                selectedCardCount,
                manaBetPerCard,
                restoreMana));

        if (IsRealmComplete(restoredRealmIndex))
        {
            // A newly completed realm always begins at the restored-open state.
            DurablePrefs.DeleteKey(WorldMapRestoredClosedSavePrefix + restoredRealmIndex);
            DurablePrefs.Save();
            bool opensRealm = !nextRealmWasOpen && IsRealmUnlocked(restoredRealmIndex + 1);
            ShowPotionCelebration(
                opensRealm ? $"{RealmContentCatalog.AllRealms[restoredRealmIndex + 1].Name} is now open!" : string.Empty,
                "REALM RESTORED!",
                restoreMana,
                true,
                () =>
                {
                    worldMapRestoringRealmIndex = restoredRealmIndex;
                    BuildWorldMapUi();
                });
            return;
        }

        bool opensRoom = !nextRoomWasOpen && IsRoomUnlocked(nextRoomIndex);
        ShowPotionCelebration(
            opensRoom ? $"{RealmContentCatalog.ActivePrototypeRealm.Rooms[nextRoomIndex].Name} is now open!" : string.Empty,
            "POTION RESTORED!",
            restoreMana,
            false,
            BuildRealmMapUi);
    }

    // A restored room's potion, made again from a new full set of ingredients. Nothing unlocks and the realm's
    // restored state is untouched, so the player goes back to the room they were in.
    private void BrewActiveRoomAgain()
    {
        int manaReward = inventory.GetBrewAgainManaReward();
        if (!inventory.TryBrewActiveRoomAgain())
        {
            return;
        }

        BingoMagicMayhem.Audio.GameAudio.Play(BingoMagicMayhem.Audio.GameSound.RoomRestored);
        TrackPrototypeAnalytics(
            PrototypeAnalyticsEvents.PotionBrewedAgain,
            PrototypeAnalyticsPayloadFactory.CreateRoomRestoredJson(selectedCardCount, manaBetPerCard, manaReward));
        ShowPotionCelebration(string.Empty, "POTION BREWED!", manaReward, false, BuildLobbyUi);
    }

    private void MaybeSimulatedPlayersClaimBingo()
    {
        if (!rewards.ShouldSimulatedPlayerClaim(roundFlow.History.Count))
        {
            return;
        }

        int simulatedClaimCount = roundFlow.History.Count >= 32 ? 2 : 1;
        ConsumeRoomBingos(simulatedClaimCount, true);
        rewards.ScheduleNextSimulatedClaim();
    }

    private void ConsumeRoomBingos(int count, bool simulated)
    {
        rewards.ConsumeRoomBingos(count, simulated);
        RefreshRoomPoolTexts();
    }

    private void RefreshRoomPoolTexts()
    {
        RefreshGameplayReserveMeter();
        if (roomBingoCountText != null)
        {
            roomBingoCountText.text = IsBlackoutRoom()
                ? $"{GetTotalBingos()}/{selectedCardCount}"
                : $"{rewards.RoomBingosClaimed}/{roomRules.RoomBingoPool}";
        }

        if (roundSummaryText != null)
        {
            roundSummaryText.text = GetRoomPoolSummaryText();
        }
    }
}
