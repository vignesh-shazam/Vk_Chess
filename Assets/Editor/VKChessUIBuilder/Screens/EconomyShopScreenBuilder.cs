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
        // 16 â€” DAILY REWARDS
        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        public static void BuildDailyRewards(Transform parent)
        {
            var s = BuildScreen<DailyRewardsScreen>("DailyRewardsScreen", parent, ScreenIds.DailyRewards);
            var t = s.transform;
            UIComponents.Header("Daily Rewards", t);

            int[] coins = { 100, 150, 200, 250, 300, 350 };
            for (int i = 0; i < 6; i++)
            {
                int col = i % 3, row = i / 3;
                bool claimed = i < 3;
                var card = UIComponents.Card($"Day_{i + 1}", t, 290, 200, goldBorder: !claimed);
                Place(card, new Vector2((col - 1) * 320, row == 0 ? 220 : -20));

                UIComponents.Text("DayLbl", card.transform, $"Day {i + 1}", Theme.FontH2,
                    Theme.TextPrimary, TextAlignmentOptions.Center, 260, 36, bold: true)
                    .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 50);
                MakeIcon("StatusIcon", card.transform, claimed ? SpriteGen.IconCheck : SpriteGen.IconCoin,
                    44, claimed ? Theme.Success : Theme.Gold, Vector2.zero);
                UIComponents.Text("Amt", card.transform, $"+{coins[i]}", Theme.FontH2,
                    Theme.Gold, TextAlignmentOptions.Center, 220, 36, bold: true)
                    .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -50);
            }

            var day7 = UIComponents.Card("Day_7", t, 930, 140);
            Place(day7, new Vector2(0, -225));
            MakeIcon("D7Gift", day7.transform, SpriteGen.IconGift, 64, Theme.Gold, new Vector2(-320, 0));
            UIComponents.Text("D7Title", day7.transform, "Day 7 â€” Special Reward", Theme.FontTitle,
                Theme.Gold, TextAlignmentOptions.Center, 600, 50, bold: true);

            var claim = UIComponents.PrimaryButton("ClaimBtn", t, "Claim Reward", 420, 62);
            Place(claim.gameObject, new Vector2(0, -350));
        }

        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        // 17 â€” COINS & REWARDS
        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        public static void BuildCoinsRewards(Transform parent)
        {
            var s = BuildScreen<CoinsRewardsScreen>("CoinsRewardsScreen", parent, ScreenIds.CoinsRewards);
            var t = s.transform;
            UIComponents.Header("Coins & Rewards", t);

            UIComponents.Text("BalanceLbl", t, "Your Coins", Theme.FontH2,
                Theme.TextSecondary, TextAlignmentOptions.Center, 400, 36)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 290);
            MakeIcon("CoinHero", t, SpriteGen.IconCoin, 64, Theme.Gold, new Vector2(-180, 225));
            UIComponents.Text("BalanceVal", t, "12,540", 56,
                Theme.Gold, TextAlignmentOptions.Left, 340, 72, bold: true)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(60, 225);

            MakeListCard(t, "WatchAdCard", 940, 145, new Vector2(0, 60),
                SpriteGen.IconPlay, Theme.Gold, "Watch Ad & Get", "+500 Coins");
            MakeListCard(t, "DailyBonusCard", 940, 145, new Vector2(0, -110),
                SpriteGen.IconTrophy, Theme.Gold, "Daily Bonus", "Claim Now!");
            MakeListCard(t, "InviteCard", 940, 145, new Vector2(0, -280),
                SpriteGen.IconUsers, Theme.Gold, "Invite Friends", "+1,000 Coins");
        }

        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        // 18 â€” BOARD SHOP
        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        public static void BuildBoardShop(Transform parent)
        {
            var s = BuildScreen<BoardShopScreen>("BoardShopScreen", parent, ScreenIds.BoardShop);
            var t = s.transform;
            UIComponents.Header("Board Themes", t);

            var tabs = UIComponents.TabBar("ShopTabs", t, new[] { "Boards", "Pieces", "Themes" }, 680, 52);
            Place(tabs, new Vector2(0, 340));

            (string name, string price, Sprite sprite, Color pCol)[] items = {
                ("Classic", "Owned",    SpriteGen.BoardClassic, Theme.Success),
                ("Marble",  "500",      SpriteGen.BoardMarble,  Theme.TextPrimary),
                ("Royal",   "1,000",    SpriteGen.BoardRoyal,   Theme.Gold),
                ("Galaxy",  "Watch Ad", SpriteGen.BoardGalaxy,  Theme.GoldLight)
            };
            for (int i = 0; i < 4; i++)
            {
                int col = i % 2, row = i / 2;
                var card = UIComponents.Card($"Board_{items[i].name}", t, 460, 340);
                Place(card, new Vector2(col == 0 ? -245 : 245, row == 0 ? 120 : -250));

                var thumb = UIComponents.Rect("Preview", card.transform, 210, 210, Color.white);
                UIComponents.ApplySprite(thumb, items[i].sprite, Color.white, Image.Type.Simple);
                Place(thumb, new Vector2(0, 42));

                UIComponents.Text("Title", card.transform, items[i].name, Theme.FontTitle,
                    Theme.TextPrimary, TextAlignmentOptions.Center, 360, 44, bold: true)
                    .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -88);
                UIComponents.Text("Price", card.transform, items[i].price, Theme.FontH2,
                    items[i].pCol, TextAlignmentOptions.Center, 360, 38, bold: true)
                    .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -132);
                card.AddComponent<Button>().targetGraphic = card.GetComponent<Image>();
            }
        }

        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        // 19 â€” PIECE THEME
        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        public static void BuildPieceTheme(Transform parent)
        {
            var s = BuildScreen<PieceThemeScreen>("PieceThemeScreen", parent, ScreenIds.PieceTheme);
            var t = s.transform;
            UIComponents.Header("Piece Theme", t);

            var tabs = UIComponents.TabBar("PieceTabs", t, new[] { "Boards", "Pieces" }, 520, 52);
            Place(tabs, new Vector2(0, 340));

            (string name, string price, Color tint, Color pCol)[] items = {
                ("Classic", "Owned",    Theme.GoldLight,     Theme.Success),
                ("Royal",   "800",      Theme.Gold,          Theme.TextPrimary),
                ("Crystal", "1,200",    Theme.Info,          Theme.Gold),
                ("Steel",   "Watch Ad", Theme.TextSecondary, Theme.GoldLight)
            };
            for (int i = 0; i < 4; i++)
            {
                int col = i % 2, row = i / 2;
                var card = UIComponents.Card($"Piece_{items[i].name}", t, 460, 340);
                Place(card, new Vector2(col == 0 ? -245 : 245, row == 0 ? 120 : -250));

                MakeIcon("PieceKing", card.transform, SpriteGen.IconKing, 120, items[i].tint, new Vector2(-45, 42));
                MakeIcon("PieceKnight", card.transform, SpriteGen.IconKnight, 96, items[i].tint, new Vector2(45, 34));
                UIComponents.Text("Title", card.transform, items[i].name, Theme.FontTitle,
                    Theme.TextPrimary, TextAlignmentOptions.Center, 360, 44, bold: true)
                    .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -88);
                UIComponents.Text("Price", card.transform, items[i].price, Theme.FontH2,
                    items[i].pCol, TextAlignmentOptions.Center, 360, 38, bold: true)
                    .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -132);
                card.AddComponent<Button>().targetGraphic = card.GetComponent<Image>();
            }
        }

    }
}
#endif
