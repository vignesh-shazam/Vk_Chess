using System.Collections.Generic;
using UnityEngine;
using ChessRealms.Chess;
using ChessRealms.Core;
using ChessRealms.Board;

namespace ChessRealms.Characters
{
    /// <summary>
    /// Instantiates and tracks all piece GameObjects on the board.
    /// Listens to chess events to spawn, move (position only — animation is
    /// handled by the Animation system in Phase 04), and despawn pieces.
    ///
    /// Phase 02: positions pieces at square centres; no move animation yet.
    /// Phase 04: AnimationSystem hooks in and drives the actual movement arcs.
    /// </summary>
    public class PieceSpawner : MonoBehaviour
    {
        // ------------------------------------------------------------------ //
        //  Dependencies (assign in Inspector)
        // ------------------------------------------------------------------ //
        [SerializeField] private PieceRegistry _registry;
        [SerializeField] private BoardController _board;

        // ------------------------------------------------------------------ //
        //  State
        // ------------------------------------------------------------------ //

        // Maps each board square to the piece GameObject sitting on it.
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

        /// <summary>
        /// Spawn all 32 pieces for the given engine state.
        /// Call after GameStartedEvent or when loading a saved position.
        /// </summary>
        public void SpawnFromEngine(IChessEngine engine)
        {
            ClearAll();

            for (int file = 0; file < BoardController.BoardSize; file++)
            {
                for (int rank = 0; rank < BoardController.BoardSize; rank++)
                {
                    var sq = new BoardSquare(file, rank);
                    var piece = engine.GetPiece(sq);
                    if (!piece.IsEmpty)
                        SpawnPiece(piece, sq);
                }
            }
        }

        /// <summary>Returns the piece GameObject on the given square, or null.</summary>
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
            if (data == null)
            {
                Debug.LogWarning($"[PieceSpawner] No data registered for {piece}");
                return;
            }

            var prefab = data.GetActivePrefab();
            if (prefab == null)
            {
                Debug.LogWarning($"[PieceSpawner] No prefab (real or proxy) for {piece}");
                return;
            }

            var worldPos = _board != null
                ? _board.SquareToWorld(sq)
                : new Vector3(sq.File, 0f, sq.Rank);

            var go = Instantiate(prefab, worldPos, Quaternion.identity, transform);
            go.name = $"{piece.Color}_{piece.Type}_{sq.Algebraic}";
            go.transform.localScale = Vector3.one * data.UniformScale;

            _pieceObjects[sq] = go;
        }

        private void DespawnPiece(BoardSquare sq)
        {
            if (_pieceObjects.TryGetValue(sq, out var go))
            {
                Destroy(go);
                _pieceObjects.Remove(sq);
            }
        }

        private void ClearAll()
        {
            foreach (var go in _pieceObjects.Values)
                if (go != null) Destroy(go);
            _pieceObjects.Clear();
        }

        // ------------------------------------------------------------------ //
        //  Event handlers
        // ------------------------------------------------------------------ //

        private void OnGameStarted(GameStartedEvent _)
        {
            // SpawnFromEngine is called explicitly by the game mode controller
            // after GameStartedEvent, so the engine is populated at that point.
        }

        private void OnPieceMove(PieceMoveEvent evt)
        {
            var move = evt.Move;

            // Handle capture (en passant target square differs from destination)
            var captureSquare = move.IsEnPassant
                ? new BoardSquare(move.To.File, move.From.Rank)
                : move.To;

            DespawnPiece(captureSquare);

            // Move the piece object
            if (_pieceObjects.TryGetValue(move.From, out var go))
            {
                _pieceObjects.Remove(move.From);

                // Phase 02: instant teleport. Phase 04 replaces this with animation.
                if (_board != null)
                    go.transform.position = _board.SquareToWorld(move.To);

                _pieceObjects[move.To] = go;
                go.name = go.name.Replace(move.From.Algebraic, move.To.Algebraic);
            }

            // Castling: also move the rook
            if (move.IsCastle)
            {
                bool kingside = move.Special == SpecialMoveType.CastleKingside;
                int rank = move.From.Rank;
                var rookFrom = new BoardSquare(kingside ? 7 : 0, rank);
                var rookTo   = new BoardSquare(kingside ? 5 : 3, rank);

                if (_pieceObjects.TryGetValue(rookFrom, out var rook))
                {
                    _pieceObjects.Remove(rookFrom);
                    if (_board != null)
                        rook.transform.position = _board.SquareToWorld(rookTo);
                    _pieceObjects[rookTo] = rook;
                }
            }
        }

        private void OnPieceCaptured(PieceCapturedEvent evt)
        {
            // Capture is already handled in OnPieceMove via DespawnPiece.
            // This event is for HUD / captured-pieces tray in Phase 03+.
        }
    }
}
