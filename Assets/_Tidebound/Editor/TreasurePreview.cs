using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Tidebound.EditorTools
{
    /// <summary>Hazine tasarımlarının önizlemesi: sahneye dokunmadan geçici nesnelerle fotoğraf çeker.</summary>
    public static class TreasurePreview
    {
        public const float WorldScale = 1.5f;

        public static string Render(string path)
        {
            var palette = new AquariumPalette(new HarborPalette());
            var created = new List<Object>();
            Vector3 ground = new Vector3(-0.5f, 1.1f, 40.8f);

            GameObject Make(string name, Transform parent, MeshKit kit, Vector3 local)
            {
                var go = new GameObject(name) { hideFlags = HideFlags.HideAndDontSave };
                go.transform.SetParent(parent, false);
                go.transform.localPosition = local;
                Mesh mesh = kit.ToMesh(name);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterials = kit.Materials;
                created.Add(mesh);
                created.Add(go);
                return go;
            }

            var camGo = new GameObject("TmpCam") { hideFlags = HideFlags.HideAndDontSave };
            var cam = camGo.AddComponent<Camera>();
            cam.CopyFrom(Camera.main);
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 400f;
            cam.fieldOfView = 34f;
            Quaternion rig = Quaternion.Euler(43f, 24f, 0f);
            cam.transform.rotation = rig;
            cam.transform.position = ground + Vector3.up * 0.7f - rig * Vector3.forward * 13.5f;

            const int w = 800, h = 520;
            var sheet = new Texture2D(w * 3, h * 2, TextureFormat.RGB24, false);

            void Shot(int col, int row)
            {
                var rt = new RenderTexture(w, h, 24) { antiAliasing = 4 };
                cam.targetTexture = rt;
                cam.aspect = w / (float)h;
                cam.Render();
                RenderTexture.active = rt;
                var tile = new Texture2D(w, h, TextureFormat.RGB24, false);
                tile.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tile.Apply();
                RenderTexture.active = null;
                cam.targetTexture = null;
                rt.Release();
                Object.DestroyImmediate(rt);
                sheet.SetPixels(col * w, (1 - row) * h, w, h, tile.GetPixels());
                Object.DestroyImmediate(tile);
            }

            GameObject Scene(int variant, float chestRise, float lidAngle, float digProgress, bool mark, bool shovelStanding)
            {
                var art = new TreasureArt(palette, variant);
                var root = new GameObject("Hazine") { hideFlags = HideFlags.HideAndDontSave };
                root.transform.position = ground;
                root.transform.localScale = Vector3.one * WorldScale;
                created.Add(root);

                if (mark) { art.Begin(); art.Mark(); Make("X", root.transform, art.Kit, Vector3.zero); }
                if (digProgress > 0f)
                {
                    art.Begin(); art.Pit();
                    Make("Cukur", root.transform, art.Kit, Vector3.zero).transform.localScale = new Vector3(digProgress, 1f, digProgress);
                    art.Begin(); art.Mounds();
                    Make("Hoyuk", root.transform, art.Kit, Vector3.zero).transform.localScale = Vector3.one * digProgress;
                }

                if (chestRise > -2f)
                {
                    art.Begin(); art.Body();
                    GameObject chest = Make("Sandik", root.transform, art.Kit, new Vector3(0f, chestRise, 0f));
                    art.Begin(); art.Lid();
                    GameObject lid = Make("Kapak", chest.transform, art.Kit, art.Pivot());
                    lid.transform.localRotation = Quaternion.Euler(lidAngle, 0f, 0f);
                }

                art.Begin(); art.Shovel();
                GameObject shovel = Make("Kurek", root.transform, art.Kit, shovelStanding ? new Vector3(1.9f, -0.05f, 0.9f) : new Vector3(-1.4f, -0.05f, 0.5f));
                shovel.transform.localRotation = Quaternion.Euler(0f, 20f, shovelStanding ? 10f : -10f);
                return root;
            }

            void Clear()
            {
                foreach (Object o in created) if (o != null) Object.DestroyImmediate(o);
                created.Clear();
            }

            // Önce: kırmızı X ve yanında saplanmış kürek. Sonra dört tasarım (kazılmış, açık sandık). Son: kazı sürerken.
            Scene(0, -3f, 0f, 0f, true, true); Shot(0, 0); Clear();
            Scene(0, 0f, 110f, 1f, false, false); Shot(1, 0); Clear();
            Scene(1, 0f, 118f, 1f, false, false); Shot(2, 0); Clear();
            Scene(2, 0f, 110f, 1f, false, false); Shot(0, 1); Clear();
            Scene(3, 0f, 78f, 1f, false, false); Shot(1, 1); Clear();
            Scene(0, -0.55f, 0f, 0.6f, false, false); Shot(2, 1); Clear();

            sheet.Apply();
            File.WriteAllBytes(path, sheet.EncodeToPNG());
            Object.DestroyImmediate(sheet);
            Object.DestroyImmediate(camGo);
            return "ok";
        }
    }
}
