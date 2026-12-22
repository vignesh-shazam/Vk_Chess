using System.Collections.Generic;
using UnityEngine;
using ChessRealms.Chess;
using ChessRealms.Core;
using ChessRealms.Board;
using ChessRealms.Animation;

namespace ChessRealms.Characters
{
    /// <summary>
    /// Instantiates and tracks all piece GameObjects on the board.
    ///
    /// Phase 02: instant-teleport moves.
    /// Phase 04: delegates all transform movement to AnimationSystem;
    ///           this class only tracks logical square ownership.
    /// </summary>
    public class PieceSpawner : MonoBehaviour
    {
        // ------------------------------------------------------------------ //
        //  Dependencies (assign in Inspector)
        // ------------------------------------------------------------------ //
        [SerializeField] private PieceRegistry   _registry;
        [SerializeField] private BoardController _board;
        [SerializeField] private AnimationSystem _animationSystem;

        // ------------------------------------------------------------------ //
        //  State
        // ------------------------------------------------------------------ //
        private readonly Dictionary<BoardSquare, GameObject> _pieceObjects = new();

        // ------------------------------------------------------------------ //
        //  Unity lifecycle
        // ------------------------------------------------------------------ //

        private void OnEnable()
        {
            EventBus.Subscribe<GameStartedEvent>(OnGameStarted);
            EventBus.Subscribe<PieceMoveEvent>(OnPieceMove);
            EventBus.Subscribe<PieceCapturedEvent>(OnPieceCaptured);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<GameStartedEvent>(OnGameStarted);
            EventBus.Unsubscribe<PieceMoveEvent>(OnPieceMove);
            EventBus.Unsubscribe<PieceCapturedEvent>(OnPieceCaptured);
        }

        // ------------------------------------------------------------------ //
        //  Public API
        // ------------------------------------------------------------------ //

        /// <summary>Spawn all 32 pieces for the given engine position.</summary>
        public void SpawnFromEngine(IChessEngine engine)
        {
            ClearAll();

            for (int file = 0; file < BoardController.BoardSize; file++)
            {
                for (int rank = 0; rank < BoardController.BoardSize; rank++)
                {
                    var sq    = new BoardSquare(file, rank);
                    var piece = engine.GetPiece(sq);
                    if (!piece.IsEmpty)
                        SpawnPiece(piece, sq);
                }
            }
        }

        public GameObject GetPieceObject(BoardSquare sq)
        {
            _pieceObjects.TryGetValue(sq, out var go);
            return go;
        }

        // ------------------------------------------------------------------ //
        //  Spawn / despawn
        // ------------------------------------------------------------------ //

        private void SpawnPiece(ChessPiece piece, BoardSquare sq)
        {
            var data = _registry?.Get(piece);
            if (data == null) { Debug.LogWarning($"[PieceSpawner] No data for {piece}"); return; }

            var prefab = data.GetActivePrefab();
            if (prefab == null) { Debug.LogWarning($"[PieceSpawner] No prefab for {piece}"); return; }

            var worldPos = _board != null
                ? _board.SquareToWorld(sq)
                : new Vector3(sq.File, 0f, sq.Rank);

            var go = Instantiate(prefab, worldPos, Quaternion.identity, transform);
            go.name = $"{piece.Color}_{piece.Type}_{sq.Algebraic}";
            go.transform.localScale = Vector3.one * data.UniformScale;

            var pvc = go.GetComponent<PieceViewController>();
            pvc?.Initialize(data, sq);

            _pieceObjects[sq] = go;
            _animationSystem?.RegisterPiece(sq, go);
        }

        private void DespawnPiece(BoardSquare sq)
        {
            if (_pieceObjects.TryGetValue(sq, out var go))
            {
                _animationSystem?.UnregisterPiece(sq);
                Destroy(go);
                _pieceObjects.Remove(sq);
            }
        }

        private void ClearAll()
        {
            _animationSystem?.ClearAll();
            foreach (var go in _pieceObjects.Values)
                if (go != null) Destroy(go);
            _pieceObjects.Clear();
        }

        // ------------------------------------------------------------------ //
        //  Event handlers
        // ------------------------------------------------------------------ //

        private void OnGameStarted(GameStartedEvent _) { }

        private void OnPieceMove(PieceMoveEvent evt)
        {
            var move = evt.Move;

            // Despawn captured piece before the attacker's arc arrives.
            var captureSquare = move.IsEnPassant
                ? new BoardSquare(move.To.File, move.From.Rank)
                : move.To;

            if (_pieceObjects.ContainsKey(captureSquare))
                DespawnPiece(captureSquare);

            // Update logical tracking: From → To.
            if (_pieceObjects.TryGetValue(move.From, out var go))
            {
                _pieceObjects.Remove(move.From);
                _pieceObjects[move.To] = go;
                go.name = go.name.Replace(move.From.Algebraic, move.To.Algebraic);
                go.GetComponent<PieceViewController>()?.SetSquare(move.To);
            }

            // Castling: re-track rook logically (AnimationSystem moves it).
            if (move.IsCastle)
            {
                bool kingside = move.Special == SpecialMoveType.CastleKingside;
                int  rank     = move.From.Rank;
                var  rookFrom = new BoardSquare(kingside ? 7 : 0, rank);
                var  rookTo   = new BoardSquare(kingside ? 5 : 3, rank);

                if (_pieceObjects.TryGetValue(rookFrom, out var rook))
                {
                    _pieceObjects.Remove(rookFrom);
                    _pieceObjects[rookTo] = rook;
                    rook.GetComponent<PieceViewController>()?.SetSquare(rookTo);
                }
            }
            // AnimationSystem handles all transform movement.
        }

        private void OnPieceCaptured(PieceCapturedEvent _) { }
    }
}
