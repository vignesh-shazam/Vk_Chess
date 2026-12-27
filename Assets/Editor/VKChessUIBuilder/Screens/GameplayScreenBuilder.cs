#if UNITY_EDITOR
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VKing.UI;
using VKing.UI.Components;
using VKing.UI.Screens;

namespace VKing.Editor.UIBuilder
{
    public static partial class ScreenFactory
    {
        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        // 06 â€” PLAY MODES
        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        public static void BuildPlayModes(Transform parent)
        {
            var s = BuildScreen<PlayModesScreen>("PlayModesScreen", parent, ScreenIds.PlayModes);
            var t = s.transform;
            UIComponents.Header("Play Chess", t);

            (string title, string sub, Sprite icon)[] modes = {
                ("Quick Match",    "Play with a random opponent", SpriteGen.IconPlay),
                ("Create Room",    "Create a private match",      SpriteGen.IconCrown),
                ("Join Room",      "Enter a room code",           SpriteGen.IconUsers),
                ("Scheduled Play", "Set a time and play later",   SpriteGen.IconCalendar)
            };

            for (int i = 0; i < modes.Length; i++)
            {
                var pos = new Vector2(0, 260 - i * 200);
                MakeListCard(t, $"Mode_{modes[i].title}", 940, 168, pos,
                    modes[i].icon, Theme.Gold, modes[i].title, modes[i].sub);
            }
        }

        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        // 07 â€” DIFFICULTY / AI
        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        public static void BuildDifficulty(Transform parent)
        {
            var s = BuildScreen<DifficultyScreen>("DifficultyScreen", parent, ScreenIds.Difficulty);
            var t = s.transform;
            UIComponents.Header("Choose Opponent", t);

            (string title, string sub, Color badge)[] bots = {
                ("Bot - Easy",   "For beginners",          Theme.Success),
                ("Bot - Medium", "Balanced challenge",     Theme.Gold),
                ("Bot - Hard",   "For experienced players",Theme.Warning),
                ("Bot - Expert", "A real test of your skill", Theme.Error)
            };

            for (int i = 0; i < bots.Length; i++)
            {
                var pos = new Vector2(0, 260 - i * 200);
                MakeListCard(t, $"Diff_{i}", 940, 168, pos,
                    SpriteGen.IconShield, bots[i].badge, bots[i].title, bots[i].sub);
            }
        }

        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        // 08 â€” MATCHMAKING
        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        public static void BuildMatchmaking(Transform parent)
        {
            var s = BuildScreen<MatchmakingScreen>("MatchmakingScreen", parent, ScreenIds.Matchmaking);
            var t = s.transform;
            UIComponents.Header("Finding Opponent", t);

            MakeGlow("RingGlow", t, 460, new Vector2(0, 60), 0.75f);
            MakeCircleBadge("KnightRing", t, 220, SpriteGen.IconKnight, 114, Theme.Gold, new Vector2(0, 60));

            var msg = UIComponents.Text("MatchingMsg", t, "Matching you with a suitable player...",
                Theme.FontH2, Theme.TextPrimary, TextAlignmentOptions.Center, 720, 60);
            msg.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -130);

            var cancel = UIComponents.SecondaryButton("CancelBtn", t, "Cancel", 300, 58);
            Place(cancel.gameObject, new Vector2(0, -250));
        }

        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        // 09 â€” GAME RESULT
        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        public static void BuildGameResult(Transform parent)
        {
            var s = BuildScreen<GameResultScreen>("GameResultScreen", parent, ScreenIds.GameResult);
            var t = s.transform;

            MakeGlow("WinGlow", t, 520, new Vector2(0, 260), 0.65f);
            MakeIcon("Crown", t, SpriteGen.IconCrown, 86, Theme.Gold, new Vector2(0, 360));
            var heading = UIComponents.Text("Heading", t, "You Won!", 56, Theme.Gold,
                TextAlignmentOptions.Center, 600, 72, bold: true);
            heading.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 265);
            var sub = UIComponents.Text("Subtitle", t, "Checkmate", Theme.FontH2,
                Theme.TextPrimary, TextAlignmentOptions.Center, 400, 40, bold: true);
            sub.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 205);

            var vsCard = UIComponents.Card("VSCard", t, 820, 210);
            Place(vsCard, new Vector2(0, 45));
            MakeCircleBadge("P1Avatar", vsCard.transform, 96, SpriteGen.IconKing, 48, Theme.Gold, new Vector2(-240, 20));
            UIComponents.Text("P1Name", vsCard.transform, "Vignesh  1450", Theme.FontBody,
                Theme.TextPrimary, TextAlignmentOptions.Center, 240, 36, bold: true)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(-240, -56);

            UIComponents.Text("VS", vsCard.transform, "VS", 38, Theme.Gold,
                TextAlignmentOptions.Center, 100, 50, bold: true);

            MakeCircleBadge("P2Avatar", vsCard.transform, 96, SpriteGen.IconKnight, 48, Theme.TextSecondary, new Vector2(240, 20));
            UIComponents.Text("P2Name", vsCard.transform, "Arjun K.  1420", Theme.FontBody,
                Theme.TextPrimary, TextAlignmentOptions.Center, 240, 36, bold: true)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(240, -56);

            var rematch = UIComponents.PrimaryButton("RematchBtn", t, "Rematch", 380, 62);
            Place(rematch.gameObject, new Vector2(0, -140));
            var replay = UIComponents.SecondaryButton("ViewReplayBtn", t, "View Replay", 380, 56);
            Place(replay.gameObject, new Vector2(0, -218));
            var home = UIComponents.SecondaryButton("HomeBtn", t, "Back to Home", 380, 56);
            Place(home.gameObject, new Vector2(0, -292));
        }

        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        // 10 â€” PAUSE MENU
        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        public static void BuildPauseMenu(Transform parent)
        {
            var s = BuildScreen<PauseMenuScreen>("PauseMenuScreen", parent, ScreenIds.PauseMenu);
            var t = s.transform;
            UIComponents.StretchRect("Overlay", t, Theme.Alpha(Color.black, 0.72f));

            var card = UIComponents.Card("PauseCard", t, 560, 620);
            Place(card, Vector2.zero);

            var title = UIComponents.Text("Title", card.transform, "Game Paused", Theme.FontTitle,
                Theme.TextPrimary, TextAlignmentOptions.Center, 440, 56, bold: true);
            title.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 245);

            var resume = UIComponents.PrimaryButton("ResumeBtn", card.transform, "Resume", 420, 58);
            Place(resume.gameObject, new Vector2(0, 155));

            (string label, Color txtColor)[] items = {
                ("Restart",       Theme.TextPrimary),
                ("Game Settings", Theme.TextPrimary),
                ("Replay",        Theme.TextPrimary),
                ("Surrender",     Theme.Error),
                ("Exit to Home",  Theme.TextPrimary)
            };
            for (int i = 0; i < items.Length; i++)
            {
                var btn = UIComponents.SecondaryButton($"Btn_{i}", card.transform, items[i].label, 420, 54);
                Place(btn.gameObject, new Vector2(0, 72 - i * 68));
                btn.GetComponentInChildren<TextMeshProUGUI>().color = items[i].txtColor;
            }
        }

        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        // 11 â€” REPLAY
        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        public static void BuildReplay(Transform parent)
        {
            var s = BuildScreen<ReplayScreen>("ReplayScreen", parent, ScreenIds.Replay);
            var t = s.transform;
            UIComponents.Header("Game Replay", t);

            var board = UIComponents.Rect("BoardPreview", t, 540, 540, Color.white);
            UIComponents.ApplySprite(board, SpriteGen.BoardClassic, Color.white, Image.Type.Simple);
            Place(board, new Vector2(0, 30));

            var counter = UIComponents.Text("MoveCounter", t, "24 / 42", Theme.FontH2,
                Theme.Gold, TextAlignmentOptions.Center, 220, 40, bold: true);
            counter.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -280);

            string[] ctrls = { "<<", "<", ">", ">|", ">>" };
            for (int i = 0; i < ctrls.Length; i++)
            {
                bool isPlay = i == 2;
                float x = (i - 2) * 110;
                var btn = isPlay
                    ? UIComponents.PrimaryButton($"Ctrl_{i}", t, ctrls[i], 86, 62)
                    : UIComponents.SecondaryButton($"Ctrl_{i}", t, ctrls[i], 86, 56);
                Place(btn.gameObject, new Vector2(x, -360));
            }
        }

        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        // 12 â€” GAME HISTORY
        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        public static void BuildGameHistory(Transform parent)
        {
            var s = BuildScreen<GameHistoryScreen>("GameHistoryScreen", parent, ScreenIds.GameHistory);
            var t = s.transform;
            UIComponents.Header("Game History", t);

            (string res, Color col, string opp, Sprite ic)[] rows = {
                ("Won",  Theme.Success,       "vs Arjun K.  -  2 min ago",  SpriteGen.IconCheck),
                ("Lost", Theme.Error,         "vs Rakesh  -  28 min ago",   SpriteGen.IconShield),
                ("Won",  Theme.Success,       "vs Priya S.  -  1 hr ago",   SpriteGen.IconCheck),
                ("Draw", Theme.TextSecondary, "vs Karthik  -  2 hr ago",    SpriteGen.IconKing)
            };
            for (int i = 0; i < rows.Length; i++)
            {
                MakeListCard(t, $"Hist_{i}", 940, 136, new Vector2(0, 280 - i * 165),
                    rows[i].ic, rows[i].col, rows[i].res, rows[i].opp);
            }
        }


        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        // 29 â€” GAMEPLAY HUD
        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        public static void BuildGameplayHUD(Transform parent)
        {
            var s = BuildScreen<GameplayHUDScreen>("GameplayHUDScreen", parent, ScreenIds.GameplayHUD);
            var t = s.transform;
            s.GetComponent<Image>().color = Theme.Transparent;

            // Opponent card (top-left)
            var oppBar = UIComponents.Card("OpponentBar", t, 480, 86);
            Place(oppBar, new Vector2(-240, 820));
            MakeCircleBadge("OppAvatar", oppBar.transform, 58, SpriteGen.IconKnight, 30, Theme.Gold, new Vector2(-195, 0));
            UIComponents.Text("OppName", oppBar.transform, "Arjun K.  1420", Theme.FontBody,
                Theme.TextPrimary, TextAlignmentOptions.Left, 220, 34, bold: true)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(-30, 0);
            UIComponents.Text("OppClock", oppBar.transform, "09:58", Theme.FontH2,
                Theme.Gold, TextAlignmentOptions.Right, 110, 34, bold: true)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(165, 0);

            // Player card (bottom-left)
            var plyBar = UIComponents.Card("PlayerBar", t, 480, 86);
            Place(plyBar, new Vector2(-240, -820));
            MakeCircleBadge("PlyAvatar", plyBar.transform, 58, SpriteGen.IconKing, 30, Theme.Gold, new Vector2(-195, 0));
            UIComponents.Text("PlyName", plyBar.transform, "Vignesh  1450", Theme.FontBody,
                Theme.TextPrimary, TextAlignmentOptions.Left, 220, 34, bold: true)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(-30, 0);
            UIComponents.Text("PlyClock", plyBar.transform, "09:36", Theme.FontH2,
                Theme.Gold, TextAlignmentOptions.Right, 110, 34, bold: true)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(165, 0);

            // Pause button (top-right)
            var pause = MakeCircleLabel("PauseBtn", t, 64, "||", 26, Theme.Gold, new Vector2(440, 820));
            pause.AddComponent<Button>().targetGraphic = pause.GetComponent<Image>();
        }

    }
}
#endif
