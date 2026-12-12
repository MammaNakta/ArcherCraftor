using System.IO;
using UnityEditor;
using UnityEngine;

namespace ArcherCraftor.Editor
{
    public struct HudSpriteBundle
    {
        public Sprite woodFrame;
        public Sprite slotWell;
        public Sprite borderGlow;
        public Sprite bevelFill;
        public Sprite heart;
        public Sprite arrowStandard;
        public Sprite arrowSpecial;
        public Sprite glowDisc;
        public Sprite mouseL;
        public Sprite mouseR;
        public Sprite mouseW;
        public Sprite dashIcon;
        public Sprite[] elemIcons;
        public Sprite[] itemIcons;
    }

    /// <summary>
    /// 레퍼런스 우드+에메랄드 HUD 스타일의 픽셀아트 UI 스프라이트를 Assets/Sprites/UI/에 생성·임포트합니다.
    /// </summary>
    public static class HudSpriteGenerator
    {
        private const string UiSpritesDir = "Assets/Sprites/UI";

        public static HudSpriteBundle GenerateAll()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Sprites"))
            {
                AssetDatabase.CreateFolder("Assets", "Sprites");
            }
            if (!AssetDatabase.IsValidFolder(UiSpritesDir))
            {
                AssetDatabase.CreateFolder("Assets/Sprites", "UI");
            }

            var bundle = new HudSpriteBundle
            {
                woodFrame = CreateWoodFrameSprite("Spr_UI_WoodFrame", 32),
                slotWell = CreateSlotWellSprite("Spr_UI_SlotWell", 32),
                borderGlow = CreateBorderGlowSprite("Spr_UI_BorderGlow", 32),
                bevelFill = CreateBevelFillSprite("Spr_UI_BevelFill", 16),
                heart = CreateHeartSprite("Spr_UI_Heart", 24),
                arrowStandard = CreateArrowSprite("Spr_UI_ArrowStandard", 48, isSpecial: false),
                arrowSpecial = CreateArrowSprite("Spr_UI_ArrowSpecial", 48, isSpecial: true),
                glowDisc = CreateGlowDiscSprite("Spr_UI_GlowDisc", 32),
                mouseL = CreateMouseIconSprite("Spr_UI_MouseL", 20, 24, mode: 0),
                mouseR = CreateMouseIconSprite("Spr_UI_MouseR", 20, 24, mode: 1),
                mouseW = CreateMouseIconSprite("Spr_UI_MouseW", 20, 24, mode: 2),
                dashIcon = CreateDashIconSprite("Spr_UI_Dash", 48),
                elemIcons = new[]
                {
                    CreateElementIconSprite("Spr_UI_Elem_Impact", 24, 0),
                    CreateElementIconSprite("Spr_UI_Elem_Blast", 24, 1),
                    CreateElementIconSprite("Spr_UI_Elem_Frost", 24, 2),
                    CreateElementIconSprite("Spr_UI_Elem_Spark", 24, 3),
                    CreateElementIconSprite("Spr_UI_Elem_Toxic", 24, 4)
                },
                itemIcons = new[]
                {
                    CreateConsumableIconSprite("Spr_UI_Item_Potion", 32, 0),
                    CreateConsumableIconSprite("Spr_UI_Item_Antidote", 32, 1),
                    CreateConsumableIconSprite("Spr_UI_Item_Swift", 32, 2),
                    CreateConsumableIconSprite("Spr_UI_Item_Focus", 32, 3)
                }
            };

            return bundle;
        }

        private static Sprite SaveAndLoadUiSprite(string name, Texture2D tex, Vector4 border)
        {
            string path = $"{UiSpritesDir}/{name}.png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 32f;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.spriteBorder = border;

                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);

                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Texture2D CreateBlankTex(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var clear = new Color32[w * h];
            tex.SetPixels32(clear);
            return tex;
        }

        private static Sprite CreateWoodFrameSprite(string name, int size)
        {
            var tex = CreateBlankTex(size, size);
            Color borderDark = new Color(0.11f, 0.06f, 0.03f, 1f);
            Color woodTop = new Color(0.35f, 0.21f, 0.13f, 1f);
            Color woodBot = new Color(0.20f, 0.12f, 0.07f, 1f);
            Color woodHilite = new Color(0.49f, 0.31f, 0.19f, 1f);
            Color emeraldMain = new Color(0.14f, 0.62f, 0.44f, 1f);
            Color emeraldLight = new Color(0.32f, 0.88f, 0.64f, 1f);
            Color emeraldDark = new Color(0.05f, 0.26f, 0.18f, 1f);

            for (int y = 0; y < size; y++)
            {
                float t = y / (float)(size - 1);
                Color body = Color.Lerp(woodBot, woodTop, t);

                for (int x = 0; x < size; x++)
                {
                    bool isCornerSquare = (x < 6 || x >= size - 6) && (y < 6 || y >= size - 6);
                    bool isOuterEdge = x == 0 || x == size - 1 || y == 0 || y == size - 1;
                    bool isInnerBevel = x == 1 || x == size - 2 || y == 1 || y == size - 2;

                    if (isCornerSquare)
                    {
                        if (isOuterEdge || x == 5 || x == size - 6 || y == 5 || y == size - 6)
                        {
                            tex.SetPixel(x, y, emeraldDark);
                        }
                        else if (x == 1 || y == size - 2)
                        {
                            tex.SetPixel(x, y, emeraldLight);
                        }
                        else
                        {
                            tex.SetPixel(x, y, emeraldMain);
                        }
                        continue;
                    }

                    if (isOuterEdge)
                    {
                        tex.SetPixel(x, y, borderDark);
                    }
                    else if (y == size - 2)
                    {
                        tex.SetPixel(x, y, woodHilite);
                    }
                    else if (isInnerBevel)
                    {
                        tex.SetPixel(x, y, Color.Lerp(body, borderDark, 0.35f));
                    }
                    else
                    {
                        tex.SetPixel(x, y, body);
                    }
                }
            }

            tex.Apply();
            return SaveAndLoadUiSprite(name, tex, new Vector4(8f, 8f, 8f, 8f));
        }

        private static Sprite CreateSlotWellSprite(string name, int size)
        {
            var tex = CreateBlankTex(size, size);
            Color edge = new Color(0.08f, 0.11f, 0.09f, 1f);
            Color top = new Color(0.14f, 0.18f, 0.15f, 0.96f);
            Color bot = new Color(0.08f, 0.11f, 0.09f, 0.96f);
            Color innerShadow = new Color(0.04f, 0.06f, 0.05f, 1f);

            for (int y = 0; y < size; y++)
            {
                Color body = Color.Lerp(top, bot, y / (float)(size - 1));
                for (int x = 0; x < size; x++)
                {
                    if (x == 0 || x == size - 1 || y == 0 || y == size - 1)
                    {
                        tex.SetPixel(x, y, edge);
                    }
                    else if (y >= size - 3 || x == 1 || x == size - 2)
                    {
                        tex.SetPixel(x, y, innerShadow);
                    }
                    else
                    {
                        tex.SetPixel(x, y, body);
                    }
                }
            }

            tex.Apply();
            return SaveAndLoadUiSprite(name, tex, new Vector4(6f, 6f, 6f, 6f));
        }

        private static Sprite CreateBorderGlowSprite(string name, int size)
        {
            var tex = CreateBlankTex(size, size);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool isRim = x < 2 || x >= size - 2 || y < 2 || y >= size - 2;
                    if (isRim)
                    {
                        tex.SetPixel(x, y, Color.white);
                    }
                }
            }

            tex.Apply();
            return SaveAndLoadUiSprite(name, tex, new Vector4(4f, 4f, 4f, 4f));
        }

        private static Sprite CreateBevelFillSprite(string name, int size)
        {
            var tex = CreateBlankTex(size, size);
            for (int y = 0; y < size; y++)
            {
                float t = y / (float)(size - 1);
                float shade = y >= size - 3 ? 1.0f : Mathf.Lerp(0.75f, 0.95f, t);
                Color c = new Color(shade, shade, shade, 1f);
                for (int x = 0; x < size; x++)
                {
                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            return SaveAndLoadUiSprite(name, tex, new Vector4(2f, 2f, 2f, 2f));
        }

        private static Sprite CreateHeartSprite(string name, int size)
        {
            var tex = CreateBlankTex(size, size);
            Color outline = new Color(0.38f, 0.05f, 0.07f, 1f);
            Color fill = new Color(0.92f, 0.16f, 0.20f, 1f);
            Color hilite = new Color(1.0f, 0.58f, 0.58f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - size * 0.5f) / (size * 0.42f);
                    float ny = (y - size * 0.44f) / (size * 0.42f);
                    float eq = Mathf.Pow(nx * nx + ny * ny - 1f, 3f) - nx * nx * ny * ny * ny;

                    if (eq <= 0.06f)
                    {
                        if (eq > -0.18f)
                        {
                            tex.SetPixel(x, y, outline);
                        }
                        else if (nx < -0.15f && ny > 0.12f && ny < 0.55f)
                        {
                            tex.SetPixel(x, y, hilite);
                        }
                        else
                        {
                            tex.SetPixel(x, y, fill);
                        }
                    }
                }
            }

            tex.Apply();
            return SaveAndLoadUiSprite(name, tex, Vector4.zero);
        }

        private static Sprite CreateArrowSprite(string name, int size, bool isSpecial)
        {
            var tex = CreateBlankTex(size, size);
            Color shaftCol = isSpecial ? new Color(0.98f, 0.92f, 0.65f, 1f) : new Color(0.84f, 0.89f, 0.94f, 1f);
            Color tipCol = isSpecial ? Color.white : new Color(0.49f, 0.84f, 0.98f, 1f);
            Color fletchCol = isSpecial ? new Color(0.95f, 0.78f, 0.28f, 1f) : new Color(0.58f, 0.66f, 0.74f, 1f);
            Color outline = new Color(0.08f, 0.10f, 0.12f, 1f);

            // Diagonal from bottom-left (6,6) to top-right (42,42)
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + y) * 0.5f;        // along arrow axis (0..48)
                    float v = Mathf.Abs(x - y);      // perpendicular distance

                    bool isTip = u >= 30f && u <= 43f && v <= (43f - u) * 0.85f;
                    bool isShaft = u >= 7f && u < 32f && v <= 1.8f;
                    bool isFletch = u >= 5f && u <= 13f && v >= 1.5f && v <= 6.5f && Mathf.Abs((u - 5f) - v) <= 2.2f;

                    if (isTip)
                    {
                        tex.SetPixel(x, y, v >= (43f - u) * 0.85f - 1.3f ? outline : tipCol);
                    }
                    else if (isShaft)
                    {
                        tex.SetPixel(x, y, v > 1.1f ? outline : shaftCol);
                    }
                    else if (isFletch)
                    {
                        tex.SetPixel(x, y, fletchCol);
                    }
                }
            }

            tex.Apply();
            return SaveAndLoadUiSprite(name, tex, Vector4.zero);
        }

        private static Sprite CreateGlowDiscSprite(string name, int size)
        {
            var tex = CreateBlankTex(size, size);
            float center = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center)) / center;
                    float alpha = Mathf.Clamp01(1f - dist);
                    alpha *= alpha;
                    if (alpha > 0.01f)
                    {
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                    }
                }
            }

            tex.Apply();
            return SaveAndLoadUiSprite(name, tex, Vector4.zero);
        }

        private static Sprite CreateMouseIconSprite(string name, int w, int h, int mode)
        {
            var tex = CreateBlankTex(w, h);
            Color outline = new Color(0.12f, 0.08f, 0.05f, 1f);
            Color body = new Color(0.82f, 0.74f, 0.62f, 1f);
            Color active = mode == 2 ? new Color(0.38f, 0.90f, 1.0f, 1f) : new Color(0.98f, 0.76f, 0.25f, 1f);

            for (int y = 2; y < h - 2; y++)
            {
                for (int x = 3; x < w - 3; x++)
                {
                    bool isRim = y == 2 || y == h - 3 || x == 3 || x == w - 4;
                    bool isDivider = y == h / 2 || (y > h / 2 && (x == w / 2 || x == w / 2 - 1));
                    bool isWheel = x >= w / 2 - 2 && x <= w / 2 + 1 && y >= h / 2 + 2 && y <= h - 6;

                    if (isRim)
                    {
                        tex.SetPixel(x, y, outline);
                    }
                    else if (mode == 2 && isWheel)
                    {
                        tex.SetPixel(x, y, active);
                    }
                    else if (isDivider)
                    {
                        tex.SetPixel(x, y, outline);
                    }
                    else if (mode == 0 && y > h / 2 && x < w / 2)
                    {
                        tex.SetPixel(x, y, active);
                    }
                    else if (mode == 1 && y > h / 2 && x >= w / 2)
                    {
                        tex.SetPixel(x, y, active);
                    }
                    else
                    {
                        tex.SetPixel(x, y, body);
                    }
                }
            }

            tex.Apply();
            return SaveAndLoadUiSprite(name, tex, Vector4.zero);
        }

        private static Sprite CreateElementIconSprite(string name, int size, int elemIdx)
        {
            var tex = CreateBlankTex(size, size);
            float c = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - c) / (size * 0.42f);
                    float dy = (y - c) / (size * 0.42f);
                    bool draw = false;

                    switch (elemIdx)
                    {
                        case 0: // Impact rock/diamond
                            draw = Mathf.Abs(dx) * 0.9f + Mathf.Abs(dy) <= 0.92f;
                            break;
                        case 1: // Blast flame
                            draw = (dx * dx + (dy + 0.15f) * (dy + 0.15f) <= 0.55f && dy <= 0.2f)
                                || (Mathf.Abs(dx) <= (0.85f - dy) * 0.65f && dy > -0.1f && dy <= 0.85f);
                            break;
                        case 2: // Frost crystal
                            draw = Mathf.Abs(dx) <= 0.14f || Mathf.Abs(dy) <= 0.14f || Mathf.Abs(Mathf.Abs(dx) - Mathf.Abs(dy)) <= 0.16f;
                            draw = draw && (dx * dx + dy * dy <= 0.85f);
                            break;
                        case 3: // Spark bolt
                            draw = (dy >= 0f && dx >= -0.35f && dx <= 0.35f - dy * 0.4f)
                                || (dy < 0f && dx >= -0.1f + dy * 0.4f && dx <= 0.45f + dy * 0.3f);
                            break;
                        case 4: // Toxic flask/drop
                            draw = (dx * dx + (dy + 0.2f) * (dy + 0.2f) <= 0.48f)
                                || (Mathf.Abs(dx) <= 0.22f && dy >= 0f && dy <= 0.72f);
                            break;
                    }

                    if (draw)
                    {
                        tex.SetPixel(x, y, Color.white);
                    }
                }
            }

            tex.Apply();
            return SaveAndLoadUiSprite(name, tex, Vector4.zero);
        }

        private static Sprite CreateConsumableIconSprite(string name, int size, int itemIdx)
        {
            var tex = CreateBlankTex(size, size);
            Color cork = new Color(0.75f, 0.50f, 0.20f, 1f);
            Color outline = new Color(0.08f, 0.08f, 0.10f, 1f);
            Color glassHilite = new Color(1f, 1f, 1f, 0.6f);
            Color fill;

            switch (itemIdx)
            {
                case 0: fill = new Color(0.90f, 0.18f, 0.22f, 1f); break; // Potion
                case 1: fill = new Color(0.10f, 0.78f, 0.52f, 1f); break; // Antidote
                case 2: fill = new Color(0.14f, 0.70f, 0.96f, 1f); break; // Swiftness
                default: fill = new Color(0.95f, 0.72f, 0.18f, 1f); break; // Focus Salve
            }

            float cx = (size - 1) * 0.5f;
            for (int y = 3; y < size - 3; y++)
            {
                for (int x = 4; x < size - 4; x++)
                {
                    float dx = (x - cx) / (size * 0.36f);
                    float dy = (y - size * 0.38f) / (size * 0.32f);

                    if (itemIdx == 3) // Salve jar
                    {
                        bool lid = y >= size - 10 && y <= size - 6 && Mathf.Abs(x - cx) <= 7f;
                        bool jar = y >= 5 && y < size - 10 && Mathf.Abs(x - cx) <= 8.5f;
                        if (lid)
                        {
                            tex.SetPixel(x, y, y == size - 6 ? outline : cork);
                        }
                        else if (jar)
                        {
                            bool rim = y == 5 || Mathf.Abs(x - cx) >= 7.5f;
                            tex.SetPixel(x, y, rim ? outline : fill);
                        }
                        continue;
                    }

                    bool isCork = y >= size - 7 && y <= size - 4 && Mathf.Abs(x - cx) <= 3.2f;
                    bool isNeck = y >= size - 11 && y < size - 7 && Mathf.Abs(x - cx) <= 2.6f;
                    float dist = dx * dx + dy * dy;
                    bool isBulb = dist <= 0.85f;

                    if (isCork)
                    {
                        tex.SetPixel(x, y, cork);
                    }
                    else if (isNeck)
                    {
                        tex.SetPixel(x, y, Mathf.Abs(x - cx) > 1.6f ? outline : Color.Lerp(fill, Color.white, 0.35f));
                    }
                    else if (isBulb)
                    {
                        if (dist > 0.66f)
                        {
                            tex.SetPixel(x, y, outline);
                        }
                        else if (dx < -0.2f && dy > 0.1f)
                        {
                            tex.SetPixel(x, y, Color.Lerp(fill, glassHilite, 0.55f));
                        }
                        else if (itemIdx == 1 && (Mathf.Abs(x - cx) <= 1.2f && Mathf.Abs(y - size * 0.38f) <= 4f || Mathf.Abs(y - size * 0.38f) <= 1.2f && Mathf.Abs(x - cx) <= 4f))
                        {
                            tex.SetPixel(x, y, Color.white);
                        }
                        else
                        {
                            tex.SetPixel(x, y, fill);
                        }
                    }
                }
            }

            tex.Apply();
            return SaveAndLoadUiSprite(name, tex, Vector4.zero);
        }

        private static Sprite CreateDashIconSprite(string name, int size)
        {
            var tex = CreateBlankTex(size, size);
            Color outline = new Color(0.06f, 0.14f, 0.18f, 1f);
            Color trailMain = new Color(0.28f, 0.88f, 0.86f, 1f);
            Color trailBright = new Color(0.72f, 0.98f, 1f, 1f);
            Color wingMain = new Color(0.45f, 0.94f, 0.92f, 1f);
            Color wingCore = new Color(0.94f, 0.99f, 1f, 1f);

            // 1. 왼쪽 수평 바람/잔상 라인 3줄 (고속 돌진감)
            int[] streakYs = { 13, 23, 33 };
            int[] streakStarts = { 5, 3, 7 };
            int[] streakEnds = { 17, 19, 18 };
            for (int s = 0; s < streakYs.Length; s++)
            {
                int cy = streakYs[s];
                for (int y = cy - 2; y <= cy + 2; y++)
                {
                    for (int x = streakStarts[s] - 1; x <= streakEnds[s] + 1; x++)
                    {
                        if (x < 0 || x >= size || y < 0 || y >= size) continue;
                        bool inner = y >= cy - 1 && y <= cy + 1 && x >= streakStarts[s] && x <= streakEnds[s];
                        if (inner)
                        {
                            tex.SetPixel(x, y, y == cy ? trailBright : trailMain);
                        }
                        else
                        {
                            tex.SetPixel(x, y, outline);
                        }
                    }
                }
            }

            // 2. 오른쪽 전진 쉐브론/날개 실루엣 (>> 형태와 상단 날개 깃)
            for (int y = 7; y < size - 7; y++)
            {
                for (int x = 16; x < size - 4; x++)
                {
                    float ny = (y - (size * 0.5f - 1f)) / (size * 0.34f); // -1..1
                    float absY = Mathf.Abs(ny);

                    // 주 전진 화살촉/쉐브론 (우측 방향)
                    float primaryTipX = 41f - absY * 14f;
                    float primaryTailX = 30f - absY * 14f;
                    bool inPrimary = absY <= 0.98f && x >= primaryTailX && x <= primaryTipX;
                    bool primaryRim = absY >= 0.86f || x <= primaryTailX + 1.4f || x >= primaryTipX - 1.4f;

                    // 보조 후방 쉐브론 (잔상)
                    float ghostTipX = 28f - absY * 11f;
                    float ghostTailX = 21f - absY * 11f;
                    bool inGhost = absY <= 0.78f && x >= ghostTailX && x <= ghostTipX;
                    bool ghostRim = absY >= 0.66f || x <= ghostTailX + 1.2f || x >= ghostTipX - 1.2f;

                    if (inPrimary)
                    {
                        if (primaryRim)
                        {
                            tex.SetPixel(x, y, outline);
                        }
                        else
                        {
                            tex.SetPixel(x, y, x >= primaryTipX - 5.5f ? wingCore : wingMain);
                        }
                    }
                    else if (inGhost)
                    {
                        tex.SetPixel(x, y, ghostRim ? outline : trailMain);
                    }
                }
            }

            tex.Apply();
            return SaveAndLoadUiSprite(name, tex, Vector4.zero);
        }
    }
}
