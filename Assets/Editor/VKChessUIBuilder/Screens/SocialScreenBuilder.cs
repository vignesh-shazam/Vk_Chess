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
        // 13 â€” PLAYER PROFILE
        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        public static void BuildProfile(Transform parent)
        {
            var s = BuildScreen<PlayerProfileScreen>("PlayerProfileScreen", parent, ScreenIds.Profile);
            var t = s.transform;
            UIComponents.Header("My Profile", t);

            var leftCard = UIComponents.Card("ProfileCard", t, 900, 440);
            Place(leftCard, new Vector2(0, 340));
            MakeCircleBadge("Avatar", leftCard.transform, 150, SpriteGen.IconKing, 76, Theme.Gold, new Vector2(0, 115));
            UIComponents.Text("Name", leftCard.transform, "Vignesh", 40, Theme.TextPrimary,
                TextAlignmentOptions.Center, 400, 52, bold: true)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 0);
            UIComponents.Text("Level", leftCard.transform, "Level 12", Theme.FontH2, Theme.Gold,
                TextAlignmentOptions.Center, 300, 38, bold: true)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -48);
            MakeProgressBar("XPBar", leftCard.transform, 520, 22, 0.735f, new Vector2(0, -108));
            UIComponents.Text("XPText", leftCard.transform, "7,350 / 10,000 XP", Theme.FontSm,
                Theme.TextSecondary, TextAlignmentOptions.Center, 300, 30)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -148);

            var statsCard = UIComponents.Card("StatsCard", t, 900, 240);
            Place(statsCard, new Vector2(0, -50));
            (string val, string lbl, Color col)[] stats = {
                ("152", "Wins",   Theme.Success),
                ("48",  "Losses", Theme.Error),
                ("12",  "Draws",  Theme.TextSecondary)
            };
            for (int i = 0; i < 3; i++)
            {
                float sx = (i - 1) * 260;
                UIComponents.Text($"StatV_{i}", statsCard.transform, stats[i].val, 52, stats[i].col,
                    TextAlignmentOptions.Center, 180, 66, bold: true)
                    .GetComponent<RectTransform>().anchoredPosition = new Vector2(sx, 26);
                UIComponents.Text($"StatL_{i}", statsCard.transform, stats[i].lbl, Theme.FontH2,
                    Theme.TextSecondary, TextAlignmentOptions.Center, 180, 36)
                    .GetComponent<RectTransform>().anchoredPosition = new Vector2(sx, -40);
            }

            var editBtn = UIComponents.PrimaryButton("EditProfileBtn", t, "Edit Profile", 410, 64);
            Place(editBtn.gameObject, new Vector2(-225, -260));
            var achBtn = UIComponents.SecondaryButton("AchievementsBtn", t, "Achievements", 410, 64);
            Place(achBtn.gameObject, new Vector2(225, -260));
        }

        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        // 14 â€” FRIENDS
        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        public static void BuildFriends(Transform parent)
        {
            var s = BuildScreen<FriendsScreen>("FriendsScreen", parent, ScreenIds.Friends);
            var t = s.transform;
            UIComponents.Header("Friends", t);

            var tabs = UIComponents.TabBar("FriendTabs", t, new[] { "My Friends (12)", "Requests (3)" }, 640, 52);
            Place(tabs, new Vector2(0, 330));

            (string name, string rating, string status, Color col)[] friends = {
                ("Arjun K.",  "1410 ELO", "Online",  Theme.Success),
                ("Priya S.",  "1390 ELO", "Online",  Theme.Success),
                ("Karthik R.","1330 ELO", "Offline", Theme.TextDisabled)
            };
            for (int i = 0; i < friends.Length; i++)
            {
                MakeListCard(t, $"Friend_{i}", 940, 136, new Vector2(0, 200 - i * 165),
                    SpriteGen.IconUsers, Theme.Gold, friends[i].name, friends[i].rating, friends[i].status, friends[i].col);
            }

            var add = UIComponents.PrimaryButton("AddFriendBtn", t, "Add Friend", 380, 62);
            Place(add.gameObject, new Vector2(0, -340));
        }

        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        // 15 â€” LEADERBOARD
        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        public static void BuildLeaderboard(Transform parent)
        {
            var s = BuildScreen<LeaderboardScreen>("LeaderboardScreen", parent, ScreenIds.Leaderboard);
            var t = s.transform;
            UIComponents.Header("Leaderboard", t);

            var tabs = UIComponents.TabBar("LBTabs", t, new[] { "Global", "Regional", "Friends" }, 680, 52);
            Place(tabs, new Vector2(0, 335));

            (string rank, string name, string elo, bool highlight)[] rows = {
                ("1", "Rahul M.",  "1930", false),
                ("2", "Ananya S.", "1925", false),
                ("3", "Karthik R.","1890", false),
                ("4", "Vignesh",   "1450", true),
                ("5", "Deepak V.", "1428", false)
            };
            for (int i = 0; i < rows.Length; i++)
            {
                var card = UIComponents.Card($"LB_{i}", t, 940, 118, rows[i].highlight || i < 3);
                Place(card, new Vector2(0, 240 - i * 138));
                MakeCircleLabel("Rank", card.transform, 78, rows[i].rank, 32,
                    rows[i].highlight ? Theme.Gold : Theme.TextPrimary, new Vector2(-410, 0));
                UIComponents.Text("Title", card.transform, rows[i].name, Theme.FontH2,
                    Theme.TextPrimary, TextAlignmentOptions.Left, 460, 36, bold: true)
                    .GetComponent<RectTransform>().anchoredPosition = new Vector2(-100, 14);
                UIComponents.Text("Sub", card.transform, rows[i].highlight ? "You" : "Ranked Player", Theme.FontSm,
                    Theme.TextSecondary, TextAlignmentOptions.Left, 360, 28)
                    .GetComponent<RectTransform>().anchoredPosition = new Vector2(-150, -18);
                UIComponents.Text("Elo", card.transform, rows[i].elo, Theme.FontH2,
                    Theme.Gold, TextAlignmentOptions.Right, 140, 40, bold: true)
                    .GetComponent<RectTransform>().anchoredPosition = new Vector2(380, 0);
            }
        }


        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        // 21 â€” ACHIEVEMENTS
        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        public static void BuildAchievements(Transform parent)
        {
            var s = BuildScreen<AchievementsScreen>("AchievementsScreen", parent, ScreenIds.Achievements);
            var t = s.transform;
            UIComponents.Header("Achievements", t);

            UIComponents.Text("Unlocked", t, "12 / 36 Unlocked", Theme.FontH2,
                Theme.TextPrimary, TextAlignmentOptions.Center, 400, 40, bold: true)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 340);
            MakeProgressBar("AchProgress", t, 880, 18, 12f / 36f, new Vector2(0, 290));

            (string title, string sub, string status, Color col, Sprite ic)[] items = {
                ("First Win",       "Win your first match",    "Done", Theme.Success,      SpriteGen.IconCheck),
                ("Win Streak",      "Win 5 matches in a row",  "3/5",  Theme.Gold,         SpriteGen.IconTrophy),
                ("Online Champion", "Win 10 online matches",   "Locked", Theme.TextDisabled, SpriteGen.IconLock),
                ("Rank Up",         "Reach Level 20",          "Locked", Theme.TextDisabled, SpriteGen.IconLock)
            };
            for (int i = 0; i < items.Length; i++)
            {
                MakeListCard(t, $"Ach_{i}", 940, 132, new Vector2(0, 160 - i * 155),
                    items[i].ic, items[i].col, items[i].title, items[i].sub, items[i].status, items[i].col);
            }
        }

        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        // 22 â€” SCHEDULED PLAY
        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        public static void BuildScheduledPlay(Transform parent)
        {
            var s = BuildScreen<ScheduledPlayScreen>("ScheduledPlayScreen", parent, ScreenIds.ScheduledPlay);
            var t = s.transform;
            UIComponents.Header("Scheduled Play", t);

            MakeCircleBadge("CalIcon", t, 110, SpriteGen.IconCalendar, 56, Theme.Gold, new Vector2(0, 290));
            UIComponents.Text("SubTitle", t, "Set Match Date & Time", Theme.FontH2,
                Theme.TextPrimary, TextAlignmentOptions.Center, 500, 40, bold: true)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 200);

            (string day, string num, bool active)[] dates = {
                ("Thu", "24", false),
                ("Fri", "25", true),
                ("Sat", "26", false)
            };
            for (int i = 0; i < 3; i++)
            {
                var card = UIComponents.Card($"Date_{dates[i].num}", t, 220, 140, goldBorder: dates[i].active);
                if (dates[i].active)
                    UIComponents.ApplySprite(card, SpriteGen.PillGold, Color.white, Image.Type.Sliced);
                Place(card, new Vector2((i - 1) * 260, 80));

                Color tc = dates[i].active ? Theme.BgPrimary : Theme.TextPrimary;
                UIComponents.Text("Day", card.transform, dates[i].day, Theme.FontBody, tc,
                    TextAlignmentOptions.Center, 160, 32, bold: true)
                    .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 26);
                UIComponents.Text("Num", card.transform, dates[i].num, 40, tc,
                    TextAlignmentOptions.Center, 160, 48, bold: true)
                    .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -20);
            }

            MakeListCard(t, "TimeRow", 740, 96, new Vector2(0, -70), SpriteGen.IconCalendar, Theme.Gold, "Time", "06:00 PM", "v");
            MakeListCard(t, "ModeRow", 740, 96, new Vector2(0, -185), SpriteGen.IconShield, Theme.Gold, "Mode", "Online Match", "v");

            var btn = UIComponents.PrimaryButton("ScheduleBtn", t, "Schedule Match", 420, 62);
            Place(btn.gameObject, new Vector2(0, -330));
        }

        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        // 23 â€” NOTIFICATIONS
        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        public static void BuildNotifications(Transform parent)
        {
            var s = BuildScreen<NotificationsScreen>("NotificationsScreen", parent, ScreenIds.Notifications);
            var t = s.transform;
            UIComponents.Header("Notifications", t);

            (Sprite icon, Color col, string title, string sub, string time)[] items = {
                (SpriteGen.IconUsers, Theme.Info,    "Match Invite",   "Arjun K. invited you to play.",     "Now"),
                (SpriteGen.IconCoin,  Theme.Gold,    "Reward Claimed", "You received 200 coins.",           "11 min ago"),
                (SpriteGen.IconBell,  Theme.Info,    "Game Update",    "New features are available!",       "1 hr ago"),
                (SpriteGen.IconCheck, Theme.Success, "Support Update", "Your ticket has been resolved.",    "2 hr ago")
            };
            for (int i = 0; i < items.Length; i++)
            {
                MakeListCard(t, $"Notif_{i}", 940, 136, new Vector2(0, 240 - i * 160),
                    items[i].icon, items[i].col, items[i].title, items[i].sub, items[i].time, Theme.TextDisabled);
            }
        }

    }
}
#endif
