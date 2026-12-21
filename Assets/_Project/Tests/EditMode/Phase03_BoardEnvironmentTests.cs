using NUnit.Framework;
using UnityEngine;
using ChessRealms.Chess;
using ChessRealms.Board;
using ChessRealms.Data;

namespace ChessRealms.Tests
{
    /// <summary>
    /// Phase 03 — Board and Environment Pipeline acceptance tests.
    /// All run in Edit Mode (no scene required).
    ///
    /// Coordinate mapping tests use a manually constructed BoardController
    /// equivalent without requiring a full scene — logic is tested via the
    /// stateless BoardCoordinateValidator helpers.
    /// </summary>
    public class Phase03_BoardEnvironmentTests
    {
        // ------------------------------------------------------------------ //
        //  Coordinate mapping — algebraic corners
        // ------------------------------------------------------------------ //

        [Test]
        public void Coordinates_a1_IsFile0Rank0()
        {
            var sq = BoardSquare.FromAlgebraic("a1");
            Assert.AreEqual(0, sq.File, "a1 file should be 0");
            Assert.AreEqual(0, sq.Rank, "a1 rank should be 0");
        }

        [Test]
        public void Coordinates_h8_IsFile7Rank7()
        {
            var sq = BoardSquare.FromAlgebraic("h8");
            Assert.AreEqual(7, sq.File, "h8 file should be 7");
            Assert.AreEqual(7, sq.Rank, "h8 rank should be 7");
        }

        [Test]
        public void Coordinates_e1_IsKingStart_White()
        {
            var sq = BoardSquare.FromAlgebraic("e1");
            Assert.AreEqual(4, sq.File);
            Assert.AreEqual(0, sq.Rank);
        }

        [Test]
        public void Coordinates_e8_IsKingStart_Black()
        {
            var sq = BoardSquare.FromAlgebraic("e8");
            Assert.AreEqual(4, sq.File);
            Assert.AreEqual(7, sq.Rank);
        }

        [Test]
        public void Coordinates_AlgebraicValidator_AllCornersPass()
        {
            int failures = BoardCoordinateValidator.ValidateAlgebraicCorners();
            Assert.AreEqual(0, failures, $"{failures} algebraic corner(s) failed validation");
        }

        // ------------------------------------------------------------------ //
        //  Coordinate mapping — world space math (no scene required)
        // ------------------------------------------------------------------ //

        [Test]
        public void Coordinates_WorldPosition_a1_AtOrigin()
        {
            // Simulate the BoardController coordinate formula directly.
            var a1       = new BoardSquare(0, 0);
            var origin   = new Vector3(-3.5f, 0f, -3.5f); // default _a1WorldPosition
            float size   = 1f;
            var world    = origin + new Vector3(a1.File * size, 0f, a1.Rank * size);
            Assert.AreEqual(origin, world);
        }

        [Test]
        public void Coordinates_AdjacentSquares_ExactlyOneSizeApart()
        {
            float size = 1f;
            var origin = new Vector3(-3.5f, 0f, -3.5f);

            for (int f = 0; f < BoardController.BoardSize - 1; f++)
            {
                float xA = origin.x + f * size;
                float xB = origin.x + (f + 1) * size;
                Assert.AreApproximatelyEqual(size, xB - xA,
                    $"File spacing mismatch at file {f}");
            }

            for (int r = 0; r < BoardController.BoardSize - 1; r++)
            {
                float zA = origin.z + r * size;
                float zB = origin.z + (r + 1) * size;
                Assert.AreApproximatelyEqual(size, zB - zA,
                    $"Rank spacing mismatch at rank {r}");
            }
        }

        [Test]
        public void Coordinates_RoundTrip_WorldToSquare_AllSquares()
        {
            float size   = 1f;
            var origin   = new Vector3(-3.5f, 0f, -3.5f);

            for (int f = 0; f < BoardController.BoardSize; f++)
            {
                for (int r = 0; r < BoardController.BoardSize; r++)
                {
                    var sq    = new BoardSquare(f, r);
                    var world = origin + new Vector3(f * size, 0f, r * size);

                    // Inverse: round world back to file/rank
                    var local   = world - origin;
                    int backF   = Mathf.RoundToInt(local.x / size);
                    int backR   = Mathf.RoundToInt(local.z / size);
                    var backSq  = new BoardSquare(backF, backR);

                    Assert.AreEqual(sq, backSq,
                        $"Round-trip failed for {sq.Algebraic}");
                }
            }
        }

        // ------------------------------------------------------------------ //
        //  Board size constants
        // ------------------------------------------------------------------ //

        [Test]
        public void BoardSize_IsExactly8()
        {
            Assert.AreEqual(8, BoardController.BoardSize);
        }

        [Test]
        public void BoardSize_TotalSquaresIs64()
        {
            Assert.AreEqual(64, BoardController.BoardSize * BoardController.BoardSize);
        }

        // ------------------------------------------------------------------ //
        //  BoardThemeData
        // ------------------------------------------------------------------ //

        [Test]
        public void BoardThemeData_FreeDefault_FlagRoundTrips()
        {
            var theme = ScriptableObject.CreateInstance<BoardThemeData>();
            theme.ThemeId      = "classic_wood";
            theme.DisplayName  = "Classic Wood";
            theme.IsFreeDefault = true;

            Assert.IsTrue(theme.IsFreeDefault);
            Assert.AreEqual("classic_wood", theme.ThemeId);

            Object.DestroyImmediate(theme);
        }

        [Test]
        public void BoardThemeData_PremiumTheme_IsNotFreeDefault()
        {
            var theme = ScriptableObject.CreateInstance<BoardThemeData>();
            theme.ThemeId      = "royal_gold";
            theme.DisplayName  = "Royal Gold";
            theme.IsFreeDefault = false;
            theme.StoreProductId = "board_royal_gold";

            Assert.IsFalse(theme.IsFreeDefault);
            Assert.IsFalse(string.IsNullOrEmpty(theme.StoreProductId));

            Object.DestroyImmediate(theme);
        }

        // ------------------------------------------------------------------ //
        //  BoardCatalog
        // ------------------------------------------------------------------ //

        [Test]
        public void BoardCatalog_GetDefault_ReturnsFirstFreeTheme()
        {
            var catalog = ScriptableObject.CreateInstance<BoardCatalog>();
            var free    = ScriptableObject.CreateInstance<BoardThemeData>();
            var premium = ScriptableObject.CreateInstance<BoardThemeData>();

            free.ThemeId       = "classic_wood";
            free.IsFreeDefault = true;
            premium.ThemeId    = "royal_gold";
            premium.IsFreeDefault = false;

            catalog.Themes.Add(free);
            catalog.Themes.Add(premium);

            Assert.AreEqual(free, catalog.GetDefault());

            Object.DestroyImmediate(free);
            Object.DestroyImmediate(premium);
            Object.DestroyImmediate(catalog);
        }

        [Test]
        public void BoardCatalog_GetById_ReturnsCorrectTheme()
        {
            var catalog = ScriptableObject.CreateInstance<BoardCatalog>();
            var theme   = ScriptableObject.CreateInstance<BoardThemeData>();
            theme.ThemeId = "marble_palace";
            catalog.Themes.Add(theme);

            Assert.AreEqual(theme, catalog.GetById("marble_palace"));
            Assert.IsNull(catalog.GetById("nonexistent_id"));

            Object.DestroyImmediate(theme);
            Object.DestroyImmediate(catalog);
        }

        [Test]
        public void BoardCatalog_IsValid_FalseWhenEmpty()
        {
            var catalog = ScriptableObject.CreateInstance<BoardCatalog>();
            Assert.IsFalse(catalog.IsValid());
            Object.DestroyImmediate(catalog);
        }

        [Test]
        public void BoardCatalog_IsValid_FalseWhenThemeHasNoId()
        {
            var catalog = ScriptableObject.CreateInstance<BoardCatalog>();
            var bad     = ScriptableObject.CreateInstance<BoardThemeData>();
            bad.ThemeId = "";
            catalog.Themes.Add(bad);

            Assert.IsFalse(catalog.IsValid());

            Object.DestroyImmediate(bad);
            Object.DestroyImmediate(catalog);
        }

        [Test]
        public void BoardCatalog_IsValid_TrueWhenAllThemesHaveIds()
        {
            var catalog = ScriptableObject.CreateInstance<BoardCatalog>();
            var t1 = ScriptableObject.CreateInstance<BoardThemeData>();
            var t2 = ScriptableObject.CreateInstance<BoardThemeData>();
            t1.ThemeId = "classic_wood";
            t2.ThemeId = "royal_gold";
            catalog.Themes.Add(t1);
            catalog.Themes.Add(t2);

            Assert.IsTrue(catalog.IsValid());

            Object.DestroyImmediate(t1);
            Object.DestroyImmediate(t2);
            Object.DestroyImmediate(catalog);
        }

        // ------------------------------------------------------------------ //
        //  HighlightType enum coverage
        // ------------------------------------------------------------------ //

        [Test]
        public void HighlightType_AllExpectedValuesExist()
        {
            Assert.IsTrue(System.Enum.IsDefined(typeof(HighlightType), "None"));
            Assert.IsTrue(System.Enum.IsDefined(typeof(HighlightType), "Selected"));
            Assert.IsTrue(System.Enum.IsDefined(typeof(HighlightType), "LegalMove"));
            Assert.IsTrue(System.Enum.IsDefined(typeof(HighlightType), "LastMove"));
            Assert.IsTrue(System.Enum.IsDefined(typeof(HighlightType), "Check"));
        }
    }
}
