using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Script.ManagerGame
{
    // Builds UI from code in the pixel-stone look of the Main Menu's PLAY button.
    // Used for the Main Menu volume slider / Continue button, the pause menu, the shop and the player HUD,
    // so no scene has to be edited.
    public static class RuntimeUI
    {
        public static readonly Color DarkText = new Color32(0x28, 0x12, 0x0c, 0xff);
        public static readonly Color LightText = new Color32(0xdd, 0xc3, 0xad, 0xff);
        public static readonly Color PanelTint = new Color(0.55f, 0.5f, 0.5f, 0.97f);
        public static readonly Color CardTint = new Color(0.75f, 0.7f, 0.68f, 1f);

        // Colours taken from image/button/PlayButton.png.
        private static readonly string[] StoneRows =
        {
            ".oooooooooo.",
            "ollllllllllo",
            "osffffffffso",
            "osffffffffso",
            "osffffffffso",
            "osffffffffso",
            "osffffffffso",
            "osffffffffso",
            "osffffffffso",
            "osffffffffso",
            "oddddddddddo",
            ".oooooooooo.",
        };

        // The shop's Power Potion has no art in the project, so it gets this small orange bottle.
        private static readonly string[] BottleRows =
        {
            "....oooo....",
            "....occo....",
            "...oooooo...",
            "....oggo....",
            "...oggggo...",
            "..ohpppppo..",
            ".ohpppppppo.",
            ".ohpppppppo.",
            ".oppppppppo.",
            ".oppppppppo.",
            "..oppppppo..",
            "...oooooo...",
        };

        // Strength upgrade.
        private static readonly string[] SwordRows =
        {
            ".........ooo",
            "........oggo",
            ".......oggo.",
            "......oggo..",
            ".....oggo...",
            "..o.oggo....",
            "..ohggo.....",
            "...ohho.....",
            "..occho.....",
            ".occo.o.....",
            "occo........",
            "oo..........",
        };

        // Haste upgrade.
        private static readonly string[] HourglassRows =
        {
            ".oooooooooo.",
            "..oggggggo..",
            "..ohhhhhgo..",
            "...ohhhgo...",
            "....ohgo....",
            ".....oo.....",
            ".....oo.....",
            "....ogho....",
            "...ogghho...",
            "..ogghhhho..",
            "..ohhhhhho..",
            ".oooooooooo.",
        };

        // Luck upgrade.
        private static readonly string[] CloverRows =
        {
            "..oo....oo..",
            ".ovvo..ovvo.",
            ".ovvvoovvvo.",
            "..ovvvvvvo..",
            "...ovvvvo...",
            "..ovvvvvvo..",
            ".ovvvoovvvo.",
            ".ovvo..ovvo.",
            "..oo.oo.oo..",
            ".....oco....",
            "......oco...",
            ".......oo...",
        };

        // Spring Boots charm.
        private static readonly string[] BootRows =
        {
            "..oooo......",
            "..occo......",
            "..occo......",
            "..occo......",
            "..occooo....",
            "..occccco...",
            "..occcccco..",
            "..oooooooo..",
            "...ogoogo...",
            "....ogogo...",
            "...ogoogo...",
            "...oooooo...",
        };

        // Iron Skin charm.
        private static readonly string[] ShieldRows =
        {
            ".oooooooooo.",
            ".ogghoohggo.",
            ".ogghoohggo.",
            ".ogghoohggo.",
            ".ohhhoohhho.",
            ".oooooooooo.",
            ".ogghoohggo.",
            "..oghoohgo..",
            "..oghoohgo..",
            "...ohoohgo..",
            "....ooooo...",
            ".....oo.....",
        };

        // Quick Focus charm: a healing cross.
        private static readonly string[] FocusRows =
        {
            "....oooo....",
            "....ohgo....",
            "....oggo....",
            "....oggo....",
            "oooooggooooo",
            "ohgggggggggo",
            "oggggggggggo",
            "oooooggooooo",
            "....oggo....",
            "....oggo....",
            "....oggo....",
            "....oooo....",
        };

        // Mirror Blade charm: a glass sword.
        private static readonly string[] MirrorRows =
        {
            ".........ooo",
            "........ohgo",
            ".......ohgo.",
            "......ohgo..",
            ".....ohgo...",
            "....ohgo....",
            "..o.ohgo....",
            "..oohgo.....",
            "...occo.....",
            "..occoo.....",
            ".occo.oo....",
            ".ooo........",
        };

        // Fury charm.
        private static readonly string[] FlameRows =
        {
            ".....o......",
            "....oro.....",
            "....orro....",
            "...orrro.o..",
            "..orrpro.oo.",
            "..orppprorro",
            ".orpphpprro.",
            ".orphhhpro..",
            ".orphhhpro..",
            "..orphhpro..",
            "...orrrro...",
            "....oooo....",
        };

        // Bloodthirst charm.
        private static readonly string[] DropRows =
        {
            ".....oo.....",
            ".....oo.....",
            "....orro....",
            "....orro....",
            "...orrrro...",
            "...ohrrro...",
            "..ohrrrrro..",
            "..ohrrrrro..",
            "..orrrrrro..",
            "..orrrrrro..",
            "...orrrro...",
            "....oooo....",
        };

        private static Sprite boot;
        private static Sprite shield;
        private static Sprite drop;
        private static Sprite focus, mirror, flame;
        private static Sprite stone;
        private static Sprite clover;
        private static Sprite bottle;
        private static Sprite coin;
        private static Sprite heart;
        private static Sprite sword;
        private static Sprite hourglass;

        public static Sprite UpgradeIcon(UpgradeType upgrade) => upgrade switch
        {
            UpgradeType.MaxHealth => ItemIcon(ItemType.HealthPotion),
            UpgradeType.Damage => sword != null ? sword : sword = PixelSprite(SwordRows, 0f),
            UpgradeType.Cooldown => hourglass != null ? hourglass : hourglass = PixelSprite(HourglassRows, 0f),
            _ => clover != null ? clover : clover = PixelSprite(CloverRows, 0f),
        };

        // A move's scroll in the world (WorldPickup).
        private static readonly string[] ScrollRows =
        {
            "............",
            ".oooooooooo.",
            "occcccccccco",
            ".oooooooooo.",
            "..ollllllo..",
            "..olorrolo..",
            "..ollrrllo..",
            "..olorrolo..",
            "..ollllllo..",
            ".oooooooooo.",
            "occcccccccco",
            ".oooooooooo.",
        };
        private static Sprite scroll;
        public static Sprite ScrollIcon => scroll != null ? scroll : scroll = PixelSprite(ScrollRows, 0f);

        public static Sprite CharmIcon(CharmType charm) => charm switch
        {
            CharmType.LongBlade => UpgradeIcon(UpgradeType.Damage),
            CharmType.SpringBoots => boot != null ? boot : boot = PixelSprite(BootRows, 0f),
            CharmType.IronSkin => shield != null ? shield : shield = PixelSprite(ShieldRows, 0f),
            CharmType.QuickFocus => focus != null ? focus : focus = PixelSprite(FocusRows, 0f),
            CharmType.MirrorBlade => mirror != null ? mirror : mirror = PixelSprite(MirrorRows, 0f),
            CharmType.Fury => flame != null ? flame : flame = PixelSprite(FlameRows, 0f),
            _ => drop != null ? drop : drop = PixelSprite(DropRows, 0f),
        };

        // 9-sliced: any size keeps a thin outline and rounded corners.
        public static Sprite Stone => stone != null ? stone : stone = PixelSprite(StoneRows, 3f);
        public static Sprite CoinIcon => coin != null ? coin : coin = Resources.Load<Sprite>("UI/Coin");

        public static Sprite ItemIcon(ItemType item)
        {
            if (item == ItemType.HealthPotion) return heart != null ? heart : heart = Resources.Load<Sprite>("UI/Heart-Full");
            return bottle != null ? bottle : bottle = PixelSprite(BottleRows, 0f);
        }

        private static Color32 PaletteColor(char c) => c switch
        {
            'o' => new Color32(0x28, 0x12, 0x0c, 0xff), // outline
            'l' => new Color32(0xdd, 0xc3, 0xad, 0xff), // top highlight
            's' => new Color32(0x3c, 0x31, 0x2f, 0xff), // inner side
            'f' => new Color32(0x79, 0x6e, 0x65, 0xff), // stone face
            'd' => new Color32(0x40, 0x2a, 0x26, 0xff), // bottom shadow
            'c' => new Color32(0x8a, 0x5a, 0x2b, 0xff), // cork
            'g' => new Color32(0xc8, 0xd8, 0xe0, 0xff), // glass
            'h' => new Color32(0xff, 0xe9, 0xa0, 0xff), // shine
            'p' => new Color32(0xe8, 0x76, 0x1a, 0xff), // potion
            'r' => new Color32(0xc8, 0x1e, 0x1e, 0xff), // blood
            'v' => new Color32(0x4c, 0xb0, 0x3a, 0xff), // clover leaf
            _ => new Color32(0, 0, 0, 0),
        };

        private static Sprite PixelSprite(string[] rows, float border)
        {
            int height = rows.Length;
            int width = rows[0].Length;
            Color32[] pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    pixels[y * width + x] = PaletteColor(rows[height - 1 - y][x]); // row 0 is the top
                }
            }

            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontUnloadUnusedAsset, // scene loads must not unload it from under the menus
            };
            texture.SetPixels32(pixels);
            texture.Apply();
            // 25 px per unit: each texel draws 4 UI units, about the pixel size of the PLAY button.
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 25f, 0,
                SpriteMeshType.FullRect, new Vector4(border, border, border, border));
            sprite.hideFlags = HideFlags.DontUnloadUnusedAsset;
            return sprite;
        }

        public static RectTransform CreateRect(string name, Transform parent, Vector2 position, Vector2 size)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform));
            gameObject.transform.SetParent(parent, false);
            RectTransform rect = (RectTransform)gameObject.transform;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        public static void Stretch(RectTransform rect, float inset = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }

        public static TextMeshProUGUI CreateLabel(Transform parent, string text, Vector2 position, Vector2 size, float fontSize)
        {
            TextMeshProUGUI label = CreateRect("Label", parent, position, size).gameObject.AddComponent<TextMeshProUGUI>();
            Lang.Attach(label);
            label.text = text;
            label.fontSize = fontSize;
            label.color = LightText;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            return label;
        }

        public static Image CreatePanel(Transform parent, Vector2 position, Vector2 size, Color tint)
        {
            Image image = CreateRect("Panel", parent, position, size).gameObject.AddComponent<Image>();
            SetStone(image, tint);
            return image;
        }

        public static Image CreateIcon(Transform parent, Sprite sprite, Vector2 position, float size)
        {
            Image image = CreateRect("Icon", parent, position, new Vector2(size, size)).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        public static void SetStone(Image image, Color tint, float pixelsPerUnitMultiplier = 1f)
        {
            image.sprite = Stone;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = pixelsPerUnitMultiplier;
            image.color = tint;
        }

        public static Button CreateButton(Transform parent, string text, Vector2 position, Vector2 size, UnityAction onClick)
        {
            RectTransform rect = CreateRect(text, parent, position, size);
            Image image = rect.gameObject.AddComponent<Image>();
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(onClick);

            TextMeshProUGUI label = CreateLabel(rect, text, Vector2.zero, Vector2.zero, 34f);
            Stretch((RectTransform)label.transform, 8f);
            StyleButton(button, 1f);
            return button;
        }

        // A box to type in (the online account's name and password).
        public static TMP_InputField CreateInput(Transform parent, string hint, Vector2 position, Vector2 size, bool password)
        {
            Image box = CreatePanel(parent, position, size, Color.white);
            TMP_InputField input = box.gameObject.AddComponent<TMP_InputField>();
            RectTransform area = CreateRect("Text Area", box.transform, Vector2.zero, Vector2.zero);
            Stretch(area, 14f);
            area.gameObject.AddComponent<RectMask2D>();
            TextMeshProUGUI placeholder = CreateLabel(area, hint, Vector2.zero, Vector2.zero, 32f);
            TextMeshProUGUI text = CreateLabel(area, "", Vector2.zero, Vector2.zero, 32f);
            text.textPreprocessor = null; // what is typed is never translated
            foreach (TextMeshProUGUI label in new[] { placeholder, text })
            {
                Stretch((RectTransform)label.transform);
                label.alignment = TextAlignmentOptions.Left;
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.color = DarkText;
            }
            placeholder.alpha = 0.5f;
            input.targetGraphic = box;
            input.textViewport = area;
            input.textComponent = text;
            input.placeholder = placeholder;
            input.characterLimit = 32;
            if (password) input.contentType = TMP_InputField.ContentType.Password;
            return input;
        }

        // Stone face, darker when idle, light on hover, sunk when pressed, faded when it can't be used.
        public static void StyleButton(Button button, float pixelsPerUnitMultiplier)
        {
            if (button.targetGraphic is Image image) SetStone(image, Color.white, pixelsPerUnitMultiplier);

            ColorBlock colors = button.colors;
            colors.normalColor = new Color(0.85f, 0.83f, 0.82f);
            colors.highlightedColor = Color.white;
            colors.selectedColor = colors.normalColor; // a clicked button must not stay lit
            colors.pressedColor = new Color(0.6f, 0.55f, 0.55f);
            colors.disabledColor = new Color(0.5f, 0.48f, 0.48f, 0.6f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            foreach (TMP_Text label in button.GetComponentsInChildren<TMP_Text>(true))
            {
                label.color = DarkText;
                label.fontStyle |= FontStyles.Bold;
            }
        }

        // Scene buttons still on Unity's default grey sprite (the Game Over screen's) get the stone look;
        // buttons with their own art (PLAY, OPTION, QUIT) are left alone.
        public static void StyleDefaultButtons()
        {
            foreach (Button button in Object.FindObjectsByType<Button>(FindObjectsInactive.Include))
            {
                Image image = button.targetGraphic as Image;
                Canvas canvas = button.GetComponentInParent<Canvas>(true);
                if (image == null || canvas == null || canvas.rootCanvas.renderMode == RenderMode.WorldSpace) continue;
                // Transparent ones are click areas laid over art: painting stone on them would cover the art.
                if ((image.sprite == null || image.sprite.name == "UISprite") && image.enabled && image.color.a > 0.1f)
                {
                    StyleButton(button, 2f);
                }
            }
        }

        public static void StyleSlider(Slider slider, Color fillColor)
        {
            Transform background = slider.transform.Find("Background");
            if (background != null && background.TryGetComponent(out Image backgroundImage))
                SetStone(backgroundImage, new Color(0.4f, 0.36f, 0.36f), 2f);
            if (slider.fillRect != null && slider.fillRect.TryGetComponent(out Image fill))
                SetStone(fill, fillColor, 2f);
            if (slider.handleRect != null && slider.handleRect.TryGetComponent(out Image handle))
                SetStone(handle, Color.white, 2f);
        }

        public static Slider CreateVolumeSlider(Transform parent, Vector2 position, Vector2 size)
        {
            GameObject sliderObject = DefaultControls.CreateSlider(new DefaultControls.Resources());
            sliderObject.name = "Volume";
            sliderObject.transform.SetParent(parent, false);
            RectTransform rect = (RectTransform)sliderObject.transform;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            Slider slider = sliderObject.GetComponent<Slider>();
            StyleSlider(slider, new Color(0.85f, 0.2f, 0.15f));
            slider.value = GameSettings.Volume;
            slider.onValueChanged.AddListener(GameSettings.SetVolume);

            TextMeshProUGUI label = CreateLabel(sliderObject.transform, "Volume", new Vector2(0f, 4f), new Vector2(size.x, 36f), 28f);
            RectTransform labelRect = (RectTransform)label.transform;
            labelRect.anchorMin = labelRect.anchorMax = new Vector2(0.5f, 1f);
            labelRect.pivot = new Vector2(0.5f, 0f);
            return slider;
        }

        // Buttons need an EventSystem; levels get one from the Canvas prefab, this covers any scene that doesn't.
        public static void EnsureEventSystem()
        {
            if (EventSystem.current == null && Object.FindAnyObjectByType<EventSystem>() == null)
            {
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            }
        }
    }
}
