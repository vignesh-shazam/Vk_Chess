using NUnit.Framework;
using UnityEngine;
using ChessRealms.Chess;
using ChessRealms.Characters;

namespace ChessRealms.Tests
{
    /// <summary>
    /// Phase 02 — Character Asset Pipeline acceptance tests.
    /// All tests run in Edit Mode (no scene required).
    /// Tests validate the data model and registry logic, not the 3D assets
    /// themselves (those require manual visual QA).
    /// </summary>
    public class Phase02_CharacterPipelineTests
    {
        // ------------------------------------------------------------------ //
        //  ChessPieceData
        // ------------------------------------------------------------------ //

        [Test]
        public void ChessPieceData_GetActivePrefab_FallsBackToProxy()
        {
            var data = ScriptableObject.CreateInstance<ChessPieceData>();
            data.PieceType  = ChessPieceType.King;
            data.Color      = ChessColor.White;
            data.PiecePrefab = null;

            var proxy = new GameObject("ProxyKing");
            data.ProxyPrefab = proxy;

            Assert.AreEqual(proxy, data.GetActivePrefab());
            Assert.IsFalse(data.HasRealAsset);

            Object.DestroyImmediate(proxy);
            Object.DestroyImmediate(data);
        }

        [Test]
        public void ChessPieceData_GetActivePrefab_PrefersRealAsset()
        {
            var data = ScriptableObject.CreateInstance<ChessPieceData>();
            var real  = new GameObject("RealKing");
            var proxy = new GameObject("ProxyKing");
            data.PiecePrefab = real;
            data.ProxyPrefab = proxy;

            Assert.AreEqual(real, data.GetActivePrefab());
            Assert.IsTrue(data.HasRealAsset);

            Object.DestroyImmediate(real);
            Object.DestroyImmediate(proxy);
            Object.DestroyImmediate(data);
        }

        [Test]
        public void ChessPieceData_DisplayName_FormatsCorrectly()
        {
            var data = ScriptableObject.CreateInstance<ChessPieceData>();
            data.PieceType = ChessPieceType.Queen;
            data.Color     = ChessColor.Black;

            Assert.AreEqual("Black Queen", data.DisplayName);
            Object.DestroyImmediate(data);
        }

        // ------------------------------------------------------------------ //
        //  PieceRegistry
        // ------------------------------------------------------------------ //

        [Test]
        public void PieceRegistry_Get_ReturnsCorrectData()
        {
            var registry = ScriptableObject.CreateInstance<PieceRegistry>();
            var queenData = ScriptableObject.CreateInstance<ChessPieceData>();
            queenData.PieceType = ChessPieceType.Queen;
            queenData.Color     = ChessColor.White;

            registry.WhiteQueen = queenData;

            var result = registry.Get(ChessPieceType.Queen, ChessColor.White);
            Assert.AreEqual(queenData, result);

            Object.DestroyImmediate(queenData);
            Object.DestroyImmediate(registry);
        }

        [Test]
        public void PieceRegistry_Get_ReturnsNullForUnassignedEntry()
        {
            var registry = ScriptableObject.CreateInstance<PieceRegistry>();
            // Nothing assigned — all entries should be null.
            var result = registry.Get(ChessPieceType.Rook, ChessColor.Black);
            Assert.IsNull(result);
            Object.DestroyImmediate(registry);
        }

        [Test]
        public void PieceRegistry_GetByPiece_MatchesGetByTypeAndColor()
        {
            var registry  = ScriptableObject.CreateInstance<PieceRegistry>();
            var bishopData = ScriptableObject.CreateInstance<ChessPieceData>();
            bishopData.PieceType = ChessPieceType.Bishop;
            bishopData.Color     = ChessColor.Black;
            registry.BlackBishop = bishopData;

            var piece  = new ChessPiece(ChessPieceType.Bishop, ChessColor.Black);
            var byPiece = registry.Get(piece);
            var byKey   = registry.Get(ChessPieceType.Bishop, ChessColor.Black);

            Assert.AreEqual(byKey, byPiece);

            Object.DestroyImmediate(bishopData);
            Object.DestroyImmediate(registry);
        }

        [Test]
        public void PieceRegistry_IsComplete_FalseWhenEntriesMissing()
        {
            var registry = ScriptableObject.CreateInstance<PieceRegistry>();
            Assert.IsFalse(registry.IsComplete());
            Object.DestroyImmediate(registry);
        }

        [Test]
        public void PieceRegistry_IsComplete_FalseWhenPrefabMissing()
        {
            var registry = BuildFullRegistryWithProxies(assignPrefabs: false);
            Assert.IsFalse(registry.IsComplete());
            CleanupRegistry(registry);
        }

        [Test]
        public void PieceRegistry_IsComplete_TrueWhenAllProxiesAssigned()
        {
            var registry = BuildFullRegistryWithProxies(assignPrefabs: true);
            Assert.IsTrue(registry.IsComplete());
            CleanupRegistry(registry);
        }

        // ------------------------------------------------------------------ //
        //  Coverage: all 12 piece type/color combinations exist in enum space
        // ------------------------------------------------------------------ //

        [Test]
        public void PieceTypes_AllTwelveVariants_CanBeConstructed()
        {
            int count = 0;
            foreach (ChessColor color in System.Enum.GetValues(typeof(ChessColor)))
            {
                foreach (ChessPieceType type in System.Enum.GetValues(typeof(ChessPieceType)))
                {
                    if (type == ChessPieceType.None) continue;
                    var piece = new ChessPiece(type, color);
                    Assert.AreEqual(type,  piece.Type);
                    Assert.AreEqual(color, piece.Color);
                    count++;
                }
            }
            Assert.AreEqual(12, count, "Expected exactly 12 non-None piece type/color combinations");
        }

        // ------------------------------------------------------------------ //
        //  Helpers
        // ------------------------------------------------------------------ //

        private PieceRegistry BuildFullRegistryWithProxies(bool assignPrefabs)
        {
            var registry = ScriptableObject.CreateInstance<PieceRegistry>();

            void Assign(ref ChessPieceData field, ChessPieceType t, ChessColor c)
            {
                var d = ScriptableObject.CreateInstance<ChessPieceData>();
                d.PieceType = t;
                d.Color     = c;
                if (assignPrefabs)
                {
                    var go = new GameObject($"Proxy_{c}_{t}");
                    d.ProxyPrefab = go;
                }
                field = d;
            }

            Assign(ref registry.WhiteKing,   ChessPieceType.King,   ChessColor.White);
            Assign(ref registry.WhiteQueen,  ChessPieceType.Queen,  ChessColor.White);
            Assign(ref registry.WhiteRook,   ChessPieceType.Rook,   ChessColor.White);
            Assign(ref registry.WhiteBishop, ChessPieceType.Bishop, ChessColor.White);
            Assign(ref registry.WhiteKnight, ChessPieceType.Knight, ChessColor.White);
            Assign(ref registry.WhitePawn,   ChessPieceType.Pawn,   ChessColor.White);
            Assign(ref registry.BlackKing,   ChessPieceType.King,   ChessColor.Black);
            Assign(ref registry.BlackQueen,  ChessPieceType.Queen,  ChessColor.Black);
            Assign(ref registry.BlackRook,   ChessPieceType.Rook,   ChessColor.Black);
            Assign(ref registry.BlackBishop, ChessPieceType.Bishop, ChessColor.Black);
            Assign(ref registry.BlackKnight, ChessPieceType.Knight, ChessColor.Black);
            Assign(ref registry.BlackPawn,   ChessPieceType.Pawn,   ChessColor.Black);

            return registry;
        }

        private void CleanupRegistry(PieceRegistry registry)
        {
            foreach (var data in registry.All())
            {
                if (data == null) continue;
                if (data.ProxyPrefab != null) Object.DestroyImmediate(data.ProxyPrefab);
                if (data.PiecePrefab != null) Object.DestroyImmediate(data.PiecePrefab);
                Object.DestroyImmediate(data);
            }
            Object.DestroyImmediate(registry);
        }
    }
}
