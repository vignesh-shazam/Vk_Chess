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
        // 20 â€” SETTINGS
        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        public static void BuildSettings(Transform parent)
        {
            var s = BuildScreen<SettingsScreen>("SettingsScreen", parent, ScreenIds.Settings);
            var t = s.transform;
            UIComponents.Header("Settings", t);

            (string label, string val, bool toggle)[] rows = {
                ("Sound & Music", "",        true),
                ("Vibration",     "",        true),
                ("Graphics",      "High >",  false),
                ("Controls",      "Touch >", false),
                ("Language",      "English >", false),
                ("Notifications", "",        true)
            };
            for (int i = 0; i < rows.Length; i++)
            {
                var pos = new Vector2(0, 360 - i * 148);
                MakeListCard(t, $"Set_{rows[i].label}", 940, 128, pos,
                    SpriteGen.IconSettings, Theme.Gold, rows[i].label, rows[i].toggle ? "Enabled" : "Tap to change",
                    rows[i].toggle ? "ON" : rows[i].val,
                    rows[i].toggle ? Theme.Gold : Theme.TextSecondary);
            }
        }


        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        // 24 â€” SUPPORT
        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        public static void BuildSupport(Transform parent)
        {
            var s = BuildScreen<SupportScreen>("SupportScreen", parent, ScreenIds.Support);
            var t = s.transform;
            UIComponents.Header("Help & Support", t);

            var card = UIComponents.Card("SupportCard", t, 940, 620);
            Place(card, new Vector2(0, -10));

            UIComponents.Text("CatLbl", card.transform, "Issue Category", Theme.FontSm,
                Theme.TextSecondary, TextAlignmentOptions.Left, 840, 30)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 245);
            var cat = UIComponents.InputField("CategoryField", card.transform, "Gameplay Issue", 840, 58);
            Place(cat.gameObject, new Vector2(0, 200));

            UIComponents.Text("SubLbl", card.transform, "Subject", Theme.FontSm,
                Theme.TextSecondary, TextAlignmentOptions.Left, 840, 30)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 135);
            var sub = UIComponents.InputField("SubjectField", card.transform, "Game not starting", 840, 58);
            Place(sub.gameObject, new Vector2(0, 90));

            UIComponents.Text("DescLbl", card.transform, "Description", Theme.FontSm,
                Theme.TextSecondary, TextAlignmentOptions.Left, 840, 30)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 25);
            var desc = UIComponents.InputField("DescField", card.transform,
                "The game is stuck on loading screen...", 840, 140);
            Place(desc.gameObject, new Vector2(0, -65));

            var attach = UIComponents.SecondaryButton("AttachBtn", card.transform,
                "Attach Screenshot (Optional)", 400, 54);
            Place(attach.gameObject, new Vector2(-220, -210));

            var submit = UIComponents.PrimaryButton("SubmitBtn", card.transform, "+  Submit Ticket", 400, 58);
            Place(submit.gameObject, new Vector2(220, -210));
        }

        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        // 25 â€” PRIVACY POLICY
        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        public static void BuildPrivacyPolicy(Transform parent)
        {
            var s = BuildScreen<PrivacyPolicyScreen>("PrivacyPolicyScreen", parent, ScreenIds.PrivacyPolicy);
            var t = s.transform;
            UIComponents.Header("Privacy Policy", t);

            var card = UIComponents.Card("PolicyCard", t, 940, 680);
            Place(card, new Vector2(0, -25));

            string[] sections = {
                "1.  Information We Collect",
                "2.  How We Use Your Data",
                "3.  Data Storage & Security",
                "4.  Data Sharing",
                "5.  Data Retention",
                "6.  Your Rights",
                "7.  Contact Us"
            };
            for (int i = 0; i < sections.Length; i++)
            {
                var row = UIComponents.Text($"Sec_{i}", card.transform, sections[i], Theme.FontH2,
                    Theme.TextPrimary, TextAlignmentOptions.Left, 840, 54, bold: true);
                row.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 240 - i * 80);
            }
        }

        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        // 26 â€” DELETE ACCOUNT
        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        public static void BuildDeleteAccount(Transform parent)
        {
            var s = BuildScreen<DeleteAccountScreen>("DeleteAccountScreen", parent, ScreenIds.DeleteAccount);
            var t = s.transform;
            UIComponents.Header("Delete Account", t);

            var card = UIComponents.Card("DeleteCard", t, 940, 580);
            Place(card, new Vector2(0, -20));

            string[] bullets = {
                "-  Your profile and account information will be deleted.",
                "-  Your game progress, settings, and preferences will be removed.",
                "-  Your online match history and related data will be deleted."
            };
            for (int i = 0; i < bullets.Length; i++)
            {
                UIComponents.Text($"Bullet_{i}", card.transform, bullets[i], Theme.FontH2,
                    Theme.TextPrimary, TextAlignmentOptions.Left, 840, 58)
                    .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 175 - i * 78);
            }

            var confirm = UIComponents.Text("ConfirmCheck", card.transform,
                "[ ]  I understand that this action is permanent and cannot be undone.",
                Theme.FontBody, Theme.TextSecondary, TextAlignmentOptions.Left, 840, 54);
            confirm.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -75);

            var del = UIComponents.DangerButton("DeleteBtn", card.transform,
                "Request Account Deletion", 480, 64);
            Place(del.gameObject, new Vector2(0, -185));
        }

        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        // 27 â€” CONNECTION ERROR
        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        public static void BuildConnectionError(Transform parent)
        {
            var s = BuildScreen<ConnectionErrorScreen>("ConnectionErrorScreen", parent, ScreenIds.ConnectionError);
            var t = s.transform;

            MakeCircleBadge("ErrRing", t, 180, SpriteGen.IconWifiErr, 86, Theme.Error, new Vector2(0, 140));
            UIComponents.Text("Title", t, "Connection Error", 48, Theme.TextPrimary,
                TextAlignmentOptions.Center, 700, 60, bold: true)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -10);
            UIComponents.Text("Desc", t,
                "Unable to connect to the server.\nPlease check your internet connection and try again.",
                Theme.FontH2, Theme.TextSecondary, TextAlignmentOptions.Center, 820, 80)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -95);

            var retry = UIComponents.PrimaryButton("RetryBtn", t, "Retry", 360, 62);
            Place(retry.gameObject, new Vector2(0, -220));
        }

        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        // 28 â€” UPDATE PROMPT
        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        public static void BuildUpdatePrompt(Transform parent)
        {
            var s = BuildScreen<UpdatePromptScreen>("UpdatePromptScreen", parent, ScreenIds.UpdatePrompt);
            var t = s.transform;

            MakeGlow("UpdateGlow", t, 420, new Vector2(0, 140), 0.7f);
            MakeCircleBadge("UpdateIcon", t, 170, SpriteGen.IconDownload, 82, Theme.Gold, new Vector2(0, 140));

            UIComponents.Text("Title", t, "Update Available", 48, Theme.TextPrimary,
                TextAlignmentOptions.Center, 700, 60, bold: true)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -10);
            UIComponents.Text("Desc", t,
                "A new version of VKing is ready\nwith new features and improvements.",
                Theme.FontH2, Theme.TextSecondary, TextAlignmentOptions.Center, 760, 80)
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -95);

            var update = UIComponents.PrimaryButton("UpdateBtn", t, "Update Now", 380, 62);
            Place(update.gameObject, new Vector2(0, -220));
        }


        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        // 30 â€” CONFIRM MODAL
        // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
        public static void BuildConfirmModal(Transform parent)
        {
            var s = BuildScreen<VKingModal>("ConfirmModal", parent, ScreenIds.ConfirmModal);
            var t = s.transform;
            s.GetComponent<Image>().color = Theme.Transparent;
            UIComponents.StretchRect("Overlay", t, Theme.ModalOverlay);

            var card = UIComponents.Card("ModalCard", t, 700, 360);
            Place(card, Vector2.zero);

            var title = UIComponents.Text("ModalTitle", card.transform, "Confirm Action", Theme.FontTitle,
                Theme.TextPrimary, TextAlignmentOptions.Center, 600, 50, bold: true);
            title.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 95);
            var msg = UIComponents.Text("ModalMsg", card.transform, "Are you sure you want to continue?",
                Theme.FontH2, Theme.TextSecondary, TextAlignmentOptions.Center, 600, 60);
            msg.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 15);

            var confirm = UIComponents.PrimaryButton("ConfirmBtn", card.transform, "Confirm", 260, 58);
            Place(confirm.gameObject, new Vector2(150, -95));
            var cancel = UIComponents.SecondaryButton("CancelBtn", card.transform, "Cancel", 260, 58);
            Place(cancel.gameObject, new Vector2(-150, -95));

            SetField(s, "_titleText", title);
            SetField(s, "_messageText", msg);
            SetField(s, "_confirmUnityButton", confirm);
            SetField(s, "_cancelUnityButton", cancel);

            // Render ConfirmModal above ModalBlocker (sortingOrder 90).
            var mc = s.gameObject.AddComponent<Canvas>();
            mc.overrideSorting = true;
            mc.sortingOrder    = 91;
            s.gameObject.AddComponent<GraphicRaycaster>();
        }
    }
}
#endif
