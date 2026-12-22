using System;
using System.Threading.Tasks;
using NUnit.Framework;
using ChessRealms.Auth;
using ChessRealms.Competitive;
using ChessRealms.Data.Competitive;

namespace ChessRealms.Tests
{
    /// <summary>
    /// Phase 14 — Competitive and Tournament Features acceptance tests.
    /// All run in Edit Mode (no server or scene required).
    /// ELO logic is tested via the C# client helpers (mirrors the JS server logic).
    /// </summary>
    public class Phase14_CompetitiveTests
    {
        // ================================================================== //
        //  Data model enums
        // ================================================================== //

        [Test]
        public void LeaderboardScope_AllValuesExist()
        {
            foreach (var v in new[] { "Global", "Friends", "Weekly", "Monthly" })
                Assert.IsTrue(Enum.IsDefined(typeof(LeaderboardScope), v));
        }

        [Test]
        public void AchievementRarity_AllValuesExist()
        {
            foreach (var v in new[] { "Common", "Rare", "Epic", "Legendary" })
                Assert.IsTrue(Enum.IsDefined(typeof(AchievementRarity), v));
        }

        [Test]
        public void TournamentStatus_AllValuesExist()
        {
            foreach (var v in new[] { "Upcoming", "Registering", "Active", "Completed", "Cancelled" })
                Assert.IsTrue(Enum.IsDefined(typeof(TournamentStatus), v));
        }

        [Test]
        public void TournamentFormat_AllValuesExist()
        {
            foreach (var v in new[] { "Swiss", "RoundRobin", "SingleElimination", "DoubleElimination" })
                Assert.IsTrue(Enum.IsDefined(typeof(TournamentFormat), v));
        }

        // ================================================================== //
        //  RatingService — ELO helpers
        // ================================================================== //

        [Test]
        public void ELO_ExpectedScore_EqualRatings_IsHalf()
        {
            var score = RatingService.ExpectedScore(1200, 1200);
            Assert.That(score, Is.EqualTo(0.5).Within(0.001));
        }

        [Test]
        public void ELO_ExpectedScore_HigherRating_IsAboveHalf()
        {
            Assert.Greater(RatingService.ExpectedScore(1400, 1200), 0.5);
        }

        [Test]
        public void ELO_ExpectedScore_LowerRating_IsBelowHalf()
        {
            Assert.Less(RatingService.ExpectedScore(1000, 1200), 0.5);
        }

        [Test]
        public void ELO_KFactor_UnderTenGames_Is32()
        {
            Assert.AreEqual(32, RatingService.GetKFactor(0));
            Assert.AreEqual(32, RatingService.GetKFactor(9));
        }

        [Test]
        public void ELO_KFactor_TenToThirtyGames_Is24()
        {
            Assert.AreEqual(24, RatingService.GetKFactor(10));
            Assert.AreEqual(24, RatingService.GetKFactor(29));
        }

        [Test]
        public void ELO_KFactor_ThirtyPlusGames_Is16()
        {
            Assert.AreEqual(16, RatingService.GetKFactor(30));
            Assert.AreEqual(16, RatingService.GetKFactor(500));
        }

        [Test]
        public void ELO_EstimateChange_EqualPlayers_WhiteWins_PositiveDelta()
        {
            int delta = RatingService.EstimateRatingChange(1200, 1200, 0, "Win");
            Assert.Greater(delta, 0);
            Assert.AreEqual(16, delta, "Equal K=32 players: win = +16");
        }

        [Test]
        public void ELO_EstimateChange_EqualPlayers_Draw_ZeroDelta()
        {
            int delta = RatingService.EstimateRatingChange(1200, 1200, 0, "Draw");
            Assert.AreEqual(0, delta);
        }

        [Test]
        public void ELO_EstimateChange_EqualPlayers_Loss_NegativeDelta()
        {
            int delta = RatingService.EstimateRatingChange(1200, 1200, 0, "Loss");
            Assert.Less(delta, 0);
            Assert.AreEqual(-16, delta);
        }

        [Test]
        public void ELO_FloorAtHundred_WhenRatingVeryLow()
        {
            // A player at 102 losing to a 2800 should not go below 100
            int delta = RatingService.EstimateRatingChange(102, 2800, 0, "Loss");
            int result = 102 + delta;
            Assert.GreaterOrEqual(result, 100, "Rating should not go below floor of 100");
        }

        [Test]
        public void ELO_ExpectedScore_SumsToOne()
        {
            double eA = RatingService.ExpectedScore(1500, 1200);
            double eB = RatingService.ExpectedScore(1200, 1500);
            Assert.That(eA + eB, Is.EqualTo(1.0).Within(0.001));
        }

        // ================================================================== //
        //  RatingService — load and apply
        // ================================================================== //

        [Test]
        public async Task RatingService_Load_GuestReturnsDefault()
        {
            var mock = new MockAuthService();
            await mock.SignInAsGuestAsync();
            var svc      = new RatingService(mock);
            var snapshot = await svc.LoadAsync();
            Assert.IsNotNull(snapshot);
            Assert.AreEqual(1200, snapshot.Rating);
        }

        [Test]
        public async Task RatingService_ApplyChange_UpdatesRating()
        {
            var mock = new MockAuthService();
            await mock.SignInWithGoogleAsync();
            var svc = new RatingService(mock);
            await svc.LoadAsync();

            svc.ApplyRatingChange(new RatingChange
            {
                Before = 1200, After = 1216, Delta = 16,
                Result = "Win", MatchId = "m-1"
            });

            Assert.AreEqual(1216, svc.CurrentRating.Rating);
            Assert.AreEqual(1, svc.RecentChanges.Count);
        }

        [Test]
        public async Task RatingService_ApplyChange_UpdatesPeak()
        {
            var mock = new MockAuthService();
            await mock.SignInWithGoogleAsync();
            var svc = new RatingService(mock);
            await svc.LoadAsync();

            svc.ApplyRatingChange(new RatingChange { Before = 1200, After = 1350, Delta = 150, Result = "Win" });
            Assert.AreEqual(1350, svc.CurrentRating.RatingPeak);

            svc.ApplyRatingChange(new RatingChange { Before = 1350, After = 1300, Delta = -50, Result = "Loss" });
            Assert.AreEqual(1350, svc.CurrentRating.RatingPeak, "Peak should not decrease");
        }

        [Test]
        public async Task RatingService_ApplyChange_TracksWinLossDraw()
        {
            var mock = new MockAuthService();
            await mock.SignInWithGoogleAsync();
            var svc = new RatingService(mock);
            await svc.LoadAsync();

            svc.ApplyRatingChange(new RatingChange { Before = 1200, After = 1216, Delta = 16, Result = "Win" });
            svc.ApplyRatingChange(new RatingChange { Before = 1216, After = 1200, Delta = -16, Result = "Loss" });
            svc.ApplyRatingChange(new RatingChange { Before = 1200, After = 1200, Delta = 0, Result = "Draw" });

            Assert.AreEqual(1, svc.CurrentRating.GamesWon);
            Assert.AreEqual(1, svc.CurrentRating.GamesLost);
            Assert.AreEqual(1, svc.CurrentRating.GamesDrawn);
            Assert.AreEqual(3, svc.CurrentRating.GamesPlayed);
        }

        // ================================================================== //
        //  AchievementService
        // ================================================================== //

        [Test]
        public void AchievementCatalog_HasExpectedAchievements()
        {
            Assert.GreaterOrEqual(AchievementService.Catalog.Count, 10,
                "Should have at least 10 achievement definitions");
        }

        [Test]
        public void AchievementCatalog_AllHaveNonEmptyIds()
        {
            foreach (var def in AchievementService.Catalog)
                Assert.IsFalse(string.IsNullOrEmpty(def.AchievementId),
                    $"Achievement '{def.DisplayName}' has empty ID");
        }

        [Test]
        public void AchievementCatalog_NoDuplicateIds()
        {
            var ids = new System.Collections.Generic.HashSet<string>();
            foreach (var def in AchievementService.Catalog)
                Assert.IsTrue(ids.Add(def.AchievementId),
                    $"Duplicate achievement ID: {def.AchievementId}");
        }

        [Test]
        public async Task AchievementService_Load_CreatesProgressForAllCatalogItems()
        {
            var mock = new MockAuthService();
            await mock.SignInWithGoogleAsync();
            var svc = new AchievementService(mock);
            await svc.LoadAsync();

            Assert.AreEqual(AchievementService.Catalog.Count, svc.TotalCount);
        }

        [Test]
        public async Task AchievementService_ApplyUnlock_MarksUnlocked()
        {
            var mock = new MockAuthService();
            await mock.SignInWithGoogleAsync();
            var svc = new AchievementService(mock);
            await svc.LoadAsync();

            svc.ApplyUnlock("first_win", 25);

            var progress = svc.GetProgress("first_win");
            Assert.IsNotNull(progress);
            Assert.IsTrue(progress.IsUnlocked);
            Assert.AreEqual(1, svc.UnlockedCount);
        }

        [Test]
        public async Task AchievementService_UnlockedCount_StartsAtZero()
        {
            var mock = new MockAuthService();
            await mock.SignInWithGoogleAsync();
            var svc = new AchievementService(mock);
            await svc.LoadAsync();
            Assert.AreEqual(0, svc.UnlockedCount);
        }

        // ================================================================== //
        //  LeaderboardEntry / RatingSnapshot serialisation
        // ================================================================== //

        [Test]
        public void RatingSnapshot_JsonRoundTrip()
        {
            var snap = new RatingSnapshot
            {
                PlayerId    = "uid-1",
                Rating      = 1450,
                RatingPeak  = 1500,
                GamesPlayed = 42,
                GamesWon    = 20
            };
            var json     = UnityEngine.JsonUtility.ToJson(snap);
            var restored = UnityEngine.JsonUtility.FromJson<RatingSnapshot>(json);
            Assert.AreEqual(snap.Rating,      restored.Rating);
            Assert.AreEqual(snap.RatingPeak,  restored.RatingPeak);
            Assert.AreEqual(snap.GamesPlayed, restored.GamesPlayed);
        }

        [Test]
        public void LeaderboardEntry_JsonRoundTrip()
        {
            var entry = new LeaderboardEntry
            {
                Rank        = 7,
                PlayerId    = "uid-7",
                Username    = "BoldKnight",
                Rating      = 1600,
                GamesPlayed = 100,
                IsLocalPlayer = true
            };
            var json     = UnityEngine.JsonUtility.ToJson(entry);
            var restored = UnityEngine.JsonUtility.FromJson<LeaderboardEntry>(json);
            Assert.AreEqual(7,             restored.Rank);
            Assert.AreEqual(1600,          restored.Rating);
            Assert.IsTrue(restored.IsLocalPlayer);
        }
    }
}
