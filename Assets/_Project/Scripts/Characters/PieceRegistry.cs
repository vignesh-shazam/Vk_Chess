using System.Collections.Generic;
using UnityEngine;
using ChessRealms.Chess;

namespace ChessRealms.Characters
{
    /// <summary>
    /// ScriptableObject that holds references to all 12 ChessPieceData assets
    /// (6 piece types × 2 colors). Acts as the single lookup table for the
    /// piece instantiation and material systems.
    ///
    /// Create one instance at Assets/_Project/Config/Characters/PieceRegistry.asset
    /// and assign it to PieceSpawner via Inspector.
    /// </summary>
    [CreateAssetMenu(menuName = "ChessRealms/Piece Registry", fileName = "PieceRegistry")]
    public class PieceRegistry : ScriptableObject
    {
        [Header("White Pieces")]
        public ChessPieceData WhiteKing;
        public ChessPieceData WhiteQueen;
        public ChessPieceData WhiteRook;
        public ChessPieceData WhiteBishop;
        public ChessPieceData WhiteKnight;
        public ChessPieceData WhitePawn;

        [Header("Black Pieces")]
        public ChessPieceData BlackKing;
        public ChessPieceData BlackQueen;
        public ChessPieceData BlackRook;
        public ChessPieceData BlackBishop;
        public ChessPieceData BlackKnight;
        public ChessPieceData BlackPawn;

        // ------------------------------------------------------------------ //
        //  Lookup
        // ------------------------------------------------------------------ //

        private Dictionary<(ChessPieceType, ChessColor), ChessPieceData> _lookup;

        /// <summary>
        /// Returns the ChessPieceData for the given piece type and color.
        /// Returns null if the entry is missing from the registry.
        /// </summary>
        public ChessPieceData Get(ChessPieceType type, ChessColor color)
        {
            if (_lookup == null) BuildLookup();
            _lookup.TryGetValue((type, color), out var data);
            return data;
        }

        public ChessPieceData Get(ChessPiece piece) => Get(piece.Type, piece.Color);

        /// <summary>All 12 registered piece data assets (some may be null during development).</summary>
        public IEnumerable<ChessPieceData> All()
        {
            if (_lookup == null) BuildLookup();
            return _lookup.Values;
        }

        /// <summary>True when all 12 piece data entries are assigned and have an active prefab.</summary>
        public bool IsComplete()
        {
            if (_lookup == null) BuildLookup();
            foreach (var data in _lookup.Values)
            {
                if (data == null || data.GetActivePrefab() == null)
                    return false;
            }
            return true;
        }

        // ------------------------------------------------------------------ //
        //  Internals
        // ------------------------------------------------------------------ //

        private void BuildLookup()
        {
            _lookup = new Dictionary<(ChessPieceType, ChessColor), ChessPieceData>
            {
                { (ChessPieceType.King,   ChessColor.White), WhiteKing   },
                { (ChessPieceType.Queen,  ChessColor.White), WhiteQueen  },
                { (ChessPieceType.Rook,   ChessColor.White), WhiteRook   },
                { (ChessPieceType.Bishop, ChessColor.White), WhiteBishop },
                { (ChessPieceType.Knight, ChessColor.White), WhiteKnight },
                { (ChessPieceType.Pawn,   ChessColor.White), WhitePawn   },
                { (ChessPieceType.King,   ChessColor.Black), BlackKing   },
                { (ChessPieceType.Queen,  ChessColor.Black), BlackQueen  },
                { (ChessPieceType.Rook,   ChessColor.Black), BlackRook   },
                { (ChessPieceType.Bishop, ChessColor.Black), BlackBishop },
                { (ChessPieceType.Knight, ChessColor.Black), BlackKnight },
                { (ChessPieceType.Pawn,   ChessColor.Black), BlackPawn   },
            };
        }

        private void OnEnable() => _lookup = null; // Rebuild on each enable (editor reload safe)
    }
}
