using UnityEngine;
using UnityEngine.UI;
using static Tidebound.EditorTools.HarborWiring;

namespace Tidebound.EditorTools
{
    public sealed partial class TideboundSceneBuilder
    {
        // Site bağlantısı ve site beklenirken görünen perde.
        private void BuildPlatformLink(GameObject systems)
        {
            Canvas canvas = OverlayCanvas("SiteBekleme", 700);
            RectTransform cover = Stretch("Perde", canvas.transform);
            Image back = ui.Image("Zemin", cover, Middle, Vector2.zero, Vector2.zero, ui.Panel, new Color(0.03f, 0.05f, 0.09f));
            back.rectTransform.anchorMin = Vector2.zero;
            back.rectTransform.anchorMax = Vector2.one;
            back.rectTransform.offsetMin = new Vector2(-30f, -30f);
            back.rectTransform.offsetMax = new Vector2(30f, 30f);
            back.raycastTarget = true;
            ui.Text("Yazi", cover, Middle, Vector2.zero, new Vector2(800f, 90f), "Loading...", 56f, Color.white);
            var link = systems.AddComponent<PlatformLink>();
            Set(link, "cover", cover.gameObject);
            cover.gameObject.SetActive(false);
        }
    }
}
