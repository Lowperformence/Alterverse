using Alterverse.Match;
using UnityEngine;

namespace Alterverse.UI
{
    public sealed partial class MainMenuController
    {
        private GUIStyle newsTitle, newsEyebrow;
        private Rect HomeNewsRect => new(Right - 274f,
            HomeAdvertisingActive ? Mathf.Max(110f, HomeBannerMenuRect.y - 268f) : 460f, 274f, 256f);
        private float HomeHeroColumnX => Left + ContentWidth * .62f + 44f;
        private float HomeHeroColumnWidth => Mathf.Max(100f, HomeNewsRect.x - HomeHeroColumnX - 12f);
        private float HomeHeroPreviewWidth => Mathf.Min(320f, HomeHeroColumnWidth * 1.6f);
        private float HomeHeroCaptionX => HomeAdvertisingActive
            ? HomeNewsRect.x - 12f - (HomeHeroPreviewWidth + HomeHeroColumnWidth) * .5f
            : Left + ContentWidth * .62f + 24f;
        private float HomeHeroCaptionY => HomeAdvertisingActive ? HomeBannerMenuRect.y - 66f : 616f;
        private float HomeHeroCaptionWidth =>
            HomeAdvertisingActive ? HomeHeroColumnWidth :
            Mathf.Max(150f, HomeNewsRect.x - HomeHeroCaptionX - 12f);
        private Rect HomeHeroPreviewRect(float heroX) => HomeAdvertisingActive
            // Grow into the free space on the left; retain the full portrait and pedestal.
            ? new Rect(HomeNewsRect.x - 12f - HomeHeroPreviewWidth, 124f, HomeHeroPreviewWidth,
                Mathf.Max(140f, HomeHeroCaptionY - 132f))
            : new Rect(heroX - 64f, 152f, Right - heroX, 450f);

        private void DrawHomeNews()
        {
            Rect panel = HomeNewsRect;
            Color iceBlue = new(.55f, .88f, 1f, 1f);
            theme.Panel(panel);
            FrontEndTheme.Fill(new Rect(panel.x + 14, panel.y + 1, panel.width - 28, 2), iceBlue);
            newsEyebrow ??= new GUIStyle(theme.Small) { fontSize = 14, fontStyle = FontStyle.Bold };
            newsTitle ??= new GUIStyle(theme.Heading) { fontSize = 24 };
            newsEyebrow.normal.textColor = iceBlue;

            theme.FitLabel(new Rect(panel.x + 16, panel.y + 12, 66, 22), "NEWS", theme.Small, true);
            theme.FitLabel(new Rect(panel.x + 86, panel.y + 12, 172, 22), "SHARD EVENT", newsEyebrow);
            theme.FitLabel(new Rect(panel.x + 16, panel.y + 40, 242, 32), "Shard Drop", newsTitle);
            ShardShopVisualOverlay.DrawShardIcon(new Rect(panel.x + 12, panel.y + 80, 86, 86));
            theme.FitLabel(new Rect(panel.x + 108, panel.y + 85, 150, 26),
                $"Every {ChristmasSnowmanRules.SpawnInterval / 60f:0} min", theme.Body);
            theme.FitLabel(new Rect(panel.x + 108, panel.y + 118, 150, 30),
                $"+{ChristmasSnowmanRules.ShardsPerSnowman} SHARD", newsTitle);
            theme.StatusBadge(new Rect(panel.x + 16, panel.y + 177, 242, 28),
                Alterverse.Multiplayer.OnlineServerMode.DedicatedServerEnabled ? "ONLINE + OFFLINE" : "ALL 4v4 MATCHES", iceBlue);
            theme.FitLabel(new Rect(panel.x + 16, panel.y + 216, 242, 24),
                Alterverse.Multiplayer.OnlineServerMode.DedicatedServerEnabled
                    ? "Players only. No bot pickups."
                    : "Collect shards on the map.", theme.Small, true);
        }
    }
}
