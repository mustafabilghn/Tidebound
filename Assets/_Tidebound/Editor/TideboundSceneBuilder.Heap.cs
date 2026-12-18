using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static Tidebound.EditorTools.HarborModels;
using static Tidebound.EditorTools.HarborWiring;

namespace Tidebound.EditorTools
{
    /// <summary>Akvaryum parasının biriktiği altın tepesi (bkz. GoldHeap).</summary>
    public sealed partial class TideboundSceneBuilder
    {
        private const int HeapCoins = 500;
        private const float HeapCoinRadius = 0.16f;
        private const float HeapCoinHeight = 0.062f;
        private const float HeapLevel = 0.075f;
        private const float HeapSpacing = 0.31f;
        // Ortadan uzaklaşan her metrede tepe bu kadar para alçalır.
        private const float HeapSlope = 17f;

        private GoldHeap BuildGoldHeap(string name, FishKind kind, Vector3 position, HarborPlayer player, Transform playerPocket)
        {
            var root = Empty(name, world, position);

            var mat = new MeshKit();
            mat.Cylinder(p.Green, Vector3.zero, 0.85f, 0.025f, 24);
            mat.Ring(p.Cream, new Vector3(0f, 0.032f, 0f), 0.72f, 0.85f, 24);
            GameObject marker = Part("Hali", root.transform, mat, default, false, "HeapMat");

            // Para yerleri: altıgen dizilmiş sütunlar; koni biçiminde, ortadan dışa ve aşağıdan yukarı dolar.
            // Paranın kenarı koyu, yüzü açık: üst üste duran sıralar ayırt edilsin.
            Material side = HarborAssets.Unlit("GoldDeep", new Color(0.88f, 0.58f, 0.07f));
            var random = new System.Random(5);
            var spots = new List<(float key, Vector2 at, int level)>();
            for (int row = -8; row <= 8; row++)
            {
                for (int column = -8; column <= 8; column++)
                {
                    var at = new Vector2((column + (row & 1) * 0.5f) * HeapSpacing, row * HeapSpacing * 0.866f);
                    if (at.magnitude > 2.2f) continue;
                    float start = at.magnitude * HeapSlope + (float)random.NextDouble() * 2.2f;
                    for (int level = 0; level < 36; level++) spots.Add((start + level, at, level));
                }
            }

            spots.Sort((a, b) => a.key.CompareTo(b.key));
            var kit = new MeshKit();
            var radii = new float[HeapCoins];
            var heights = new float[HeapCoins];
            float radius = 0f, height = 0f;
            for (int i = 0; i < HeapCoins; i++)
            {
                var (_, at, level) = spots[i];
                var jitter = new Vector2((float)random.NextDouble() - 0.5f, (float)random.NextDouble() - 0.5f) * 0.06f;
                kit.Cylinder(side, new Vector3(at.x + jitter.x, 0.035f + level * HeapLevel, at.y + jitter.y), HeapCoinRadius,
                    HeapCoinHeight, 10, p.Gold);
                radius = Mathf.Max(radius, at.magnitude + HeapCoinRadius);
                height = Mathf.Max(height, 0.035f + (level + 1) * HeapLevel);
                radii[i] = radius;
                heights[i] = height;
            }

            Mesh mesh = HarborAssets.Save("GoldHeap", kit.ToMesh("GoldHeap"));
            GameObject pile = Instance("Yigin", root.transform, mesh, kit.Materials, Vector3.zero);
            pile.SetActive(false);
            Transform top = Empty("Tepe", root.transform).transform;

            RectTransform label = ui.WorldPanel("ParaEtiketi", root.transform, position + new Vector3(0f, 1.15f, 0f),
                new Vector2(220f, 66f), 0.95f, camera);
            ui.Image("Zemin", label, Middle, Vector2.zero, label.sizeDelta, ui.Panel, HarborUi.Ink);
            var text = ui.Text("Metin", label, Middle, Vector2.zero, new Vector2(204f, 58f), "0 Gold", 40f, HarborHud.GoldColor);
            HarborUi.Fit(text, 24f);
            label.gameObject.SetActive(false);

            var heap = root.AddComponent<GoldHeap>();
            Set(heap, "harbor", harbor);
            Set(heap, "kind", kind);
            Set(heap, "player", player);
            Set(heap, "effects", effects);
            Set(heap, "sounds", sounds);
            Set(heap, "hud", hud);
            Set(heap, "coins", pile.GetComponent<MeshFilter>());
            Set(heap, "marker", marker.transform);
            Set(heap, "top", top);
            Set(heap, "label", label);
            Set(heap, "labelText", text);
            Set(heap, "playerPocket", playerPocket);
            Set(heap, "radii", radii);
            Set(heap, "heights", heights);
            return heap;
        }

        // Ödüllü reklamın ekranı: sitede "yükleniyor" perdesi, masaüstünde yer tutucu.
        private RewardedAd BuildRewardedAd()
        {
            Canvas canvas = OverlayCanvas("ReklamEkrani", 650);
            RectTransform screen = Stretch("Ekran", canvas.transform);
            Image back = ui.Image("Zemin", screen, Middle, Vector2.zero, Vector2.zero, ui.Panel, new Color(0.03f, 0.05f, 0.09f, 0.98f));
            back.rectTransform.anchorMin = Vector2.zero;
            back.rectTransform.anchorMax = Vector2.one;
            back.rectTransform.offsetMin = new Vector2(-30f, -30f);
            back.rectTransform.offsetMax = new Vector2(30f, 30f);
            back.raycastTarget = true;
            RectTransform placeholder = Stretch("YerTutucu", screen);
            ui.Text("Baslik", placeholder, Middle, new Vector2(0f, 90f), new Vector2(1000f, 90f), "AD PLACEHOLDER", 64f, HarborHud.GoldColor);
            ui.Text("Aciklama", placeholder, Middle, new Vector2(0f, 0f), new Vector2(1200f, 70f), "A real ad will play here", 36f, Color.white);
            var count = ui.Text("Sayac", screen, Middle, new Vector2(0f, -110f), new Vector2(600f, 70f), "Reward in 5", 44f,
                HarborHud.FishColor);
            var ad = canvas.gameObject.AddComponent<RewardedAd>();
            Set(ad, "screen", screen.gameObject);
            Set(ad, "countText", count);
            Set(ad, "placeholder", placeholder.gameObject);
            Set(ad, "hud", hud);
            screen.gameObject.SetActive(false);
            return ad;
        }
    }
}
