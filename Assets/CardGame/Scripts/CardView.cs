using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CardGame
{
    /// <summary>
    /// The visual card (UI prefab).
    ///
    /// Prefab layout:
    ///   Card (this script, an invisible Image for clicks, CanvasGroup)
    ///     Visual            &lt;- the part that moves / flies / lifts on hover
    ///       SelectedGlow    (shown while the card is selected in your hand)
    ///       Front           (name, cost, art, type, attack, health)
    ///       Back            (card back, shown when face down)
    ///
    /// The root object snaps to its new place (hand layout or board slot) instantly.
    /// The "Visual" child then animates from where the card used to be, which gives
    /// the "card flying onto the table" effect.
    /// </summary>
    public class CardView : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        [Header("Animated child")]
        public RectTransform visual;

        [Header("Front")]
        public GameObject front;
        public TMP_Text nameText;
        public TMP_Text costText;
        public TMP_Text typeText;
        public TMP_Text attackText;
        public TMP_Text healthText;
        public TMP_Text descriptionText;
        public GameObject healthBox;
        public Image artImage;

        [Tooltip("Image on the Front object (the frame). Found automatically if left empty.")]
        public Image frameImage;
        [Tooltip("Dark panel inside the frame (Front/Face). Hidden when the card has its own Base sprite. Found automatically if left empty.")]
        public Image faceBackground;

        [Header("Stat numbers")]
        [Tooltip("Number sprites for cost / ATK / HP (Card_StatNumbers_Sheet). Loaded from Resources/CardStatNumbers if empty.")]
        public CardStatNumbers statNumbers;

        [Header("Back")]
        public GameObject back;

        [Header("Misc")]
        public GameObject selectedGlow;
        public CanvasGroup canvasGroup;
        public float hoverLift = 60f;
        public float hoverScale = 1.3f;
        public float flyDuration = 0.8f;

        public CardInstance Card { get; private set; }
        public bool InHand { get; set; }
        public bool IsAnimating => animCount > 0;

        public bool Selected
        {
            get => selected;
            set
            {
                selected = value;
                if (selectedGlow) selectedGlow.SetActive(value);
                if (!IsAnimating) RestPose();
            }
        }

        Action<CardView> onClick;
        int animCount;
        bool selected;
        bool hovered;
        Canvas onTopCanvas;
        Color healthDefaultColor = Color.white;

        // default frame look, restored for cards that have no Base sprite
        bool defaultsSaved;
        Sprite defaultFrameSprite;
        Image.Type defaultFrameType;
        Color defaultFrameColor;

        // Number sprites drawn onto the card art. Positions are the top-left of a 16x10 sheet cell,
        // in pixels of the 82x120 *_Base art (y down), measured from the art: mana orb, HP strip, ATK strip.
        static readonly Vector2 CostCell = new Vector2(5f, 9f);
        static readonly Vector2 HealthCell = new Vector2(61f, 89f);
        static readonly Vector2 AttackCell = new Vector2(61f, 106f);
        static readonly Vector2 DigitCellSize = new Vector2(16f, 10f);
        Image costDigits, attackDigits, healthDigits;
        Image torrentDrop;   // water drop on a servant carrying a TORRENT counter
        // Top-left of the drop, in pixels of the 82x120 *_Base art: the top-right corner of the picture.
        static readonly Vector2 TorrentDropCell = new Vector2(64f, 18f);
        static readonly Vector2 TorrentDropSize = new Vector2(11f, 14f);

        // ---------------------------------------------------------------- setup

        /// <summary>Raised when the mouse enters (true) or leaves (false) a card. Used by the card preview.</summary>
        public static event Action<CardView, bool> HoverChanged;

        /// <param name="bindToCard">False for a display-only copy (the preview), so card.view keeps pointing at the real card.</param>
        public void Setup(CardInstance card, bool faceUp, Action<CardView> clickHandler, bool bindToCard = true)
        {
            LoadSounds();
            Card = card;
            if (bindToCard) card.view = this;
            onClick = clickHandler;
            SaveFrameDefaults();
            if (selectedGlow) selectedGlow.SetActive(false);
            SetFaceUp(faceUp);
            Refresh();
        }

        /// <summary>Art for card backs (set by the GameManager). Null keeps the placeholder back.</summary>
        public static Sprite BackSprite;

        /// <summary>
        /// Turns a placeholder card back (coloured box + "?" children) into the card-back sprite.
        /// Safe to call repeatedly. Also used for the deck piles.
        /// </summary>
        public static void ApplyBackArt(GameObject backObject, Sprite sprite)
        {
            if (backObject == null || sprite == null) return;
            Image img = backObject.GetComponent<Image>();
            if (img == null) img = backObject.AddComponent<Image>();
            if (img.sprite == sprite) return;
            img.sprite = sprite;
            img.type = Image.Type.Simple;
            img.color = Color.white;
            img.preserveAspect = true;
            foreach (Transform child in backObject.transform) child.gameObject.SetActive(false);
        }

        public void SetFaceUp(bool faceUp)
        {
            if (!faceUp) ApplyBackArt(back, BackSprite);
            if (front) front.SetActive(faceUp);
            if (back) back.SetActive(!faceUp);
        }

        public bool IsFaceUp => front == null || front.activeSelf;

        public void Refresh()
        {
            if (Card == null) return;
            CardData d = Card.data;
            if (nameText) nameText.text = d.cardName;
            if (costText) costText.text = d.cost.ToString();
            if (typeText) typeText.text = d.type == CardType.Trap ? "TRAP" : d.type == CardType.Spell ? "MAGIC" : "SERVANT";
            if (attackText) attackText.text = Card.attack.ToString();
            if (healthBox) healthBox.SetActive(d.type == CardType.Servant);
            if (healthText)
            {
                healthText.text = Card.health.ToString();
                healthText.color = Card.health < Card.maxHealth ? new Color(1f, 0.35f, 0.35f) : healthDefaultColor;
            }
            if (descriptionText) descriptionText.text = d.description;
            if (artImage)
            {
                artImage.sprite = d.artwork;
                artImage.color = d.artwork ? Color.white : d.artColor;
                artImage.type = d.artwork ? Image.Type.Simple : defaultFrameType;
                artImage.preserveAspect = d.artwork != null;
                // A card with only a Base sprite (picture already drawn on it) needs no art box.
                artImage.enabled = d.artwork != null || d.baseSprite == null;
            }

            // Your own card frame (the *_Base sprite) replaces the default frame and dark panel.
            bool customFrame = d.baseSprite != null;
            if (frameImage)
            {
                frameImage.sprite = customFrame ? d.baseSprite : defaultFrameSprite;
                frameImage.type = customFrame ? Image.Type.Simple : defaultFrameType;
                frameImage.color = customFrame ? Color.white : defaultFrameColor;
                frameImage.preserveAspect = customFrame;
            }
            if (faceBackground) faceBackground.enabled = !customFrame;

            // The *_Base art already has the name, the "SERVANT" plate and the effect text drawn on it.
            if (nameText) nameText.gameObject.SetActive(!customFrame);
            if (typeText) typeText.gameObject.SetActive(!customFrame);
            if (descriptionText) descriptionText.gameObject.SetActive(!customFrame);

            RefreshStatDigits(d, customFrame);
            RefreshTorrentDrop(customFrame);
        }

        /// <summary>A water drop on the picture while the servant has a TORRENT counter (one more destroys it).</summary>
        void RefreshTorrentDrop(bool customFrame)
        {
            bool show = customFrame && frameImage != null && frameImage.sprite != null && Card.torrentCounters > 0;
            if (!show)
            {
                if (torrentDrop) torrentDrop.enabled = false;
                return;
            }
            if (torrentDrop == null)
            {
                var go = new GameObject("TorrentDrop", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(frameImage.transform, false);
                torrentDrop = go.GetComponent<Image>();
                torrentDrop.raycastTarget = false;
                torrentDrop.sprite = DropSprite();
            }
            torrentDrop.enabled = true;
            PlaceOnArt(torrentDrop, TorrentDropCell, TorrentDropSize);
        }

        static Sprite dropSprite;

        /// <summary>Pixel-art water drop, made once in code (no asset needed).</summary>
        static Sprite DropSprite()
        {
            if (dropSprite) return dropSprite;
            string[] rows =
            {
                "....##.....",
                "...#bb#....",
                "...#bb#....",
                "..#bbbb#...",
                "..#wbbb#...",
                ".#wbbbbb#..",
                ".#wbbbbb#..",
                "#bbbbbbbb#.",
                "#bbbbbbbb#.",
                "#bbbbbbdb#.",
                ".#bbbbdb#..",
                "..#dddd#...",
                "...####....",
                "...........",
            };
            var colours = new System.Collections.Generic.Dictionary<char, Color32>
            {
                ['#'] = new Color32(14, 22, 58, 255),
                ['b'] = new Color32(56, 128, 228, 255),
                ['w'] = new Color32(178, 222, 255, 255),
                ['d'] = new Color32(30, 78, 168, 255),
                ['.'] = new Color32(0, 0, 0, 0),
            };
            int w = rows[0].Length, h = rows.Length;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    tex.SetPixel(x, h - 1 - y, colours[rows[y][x]]);
            tex.Apply();
            dropSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            dropSprite.name = "TorrentDrop";
            return dropSprite;
        }

        /// <summary>
        /// Adds the printed cost / ATK / HP number sprites onto an image that shows a card's *_Base art
        /// at <paramref name="scale"/> UI units per art pixel (the image's rect must be exactly the art's size × scale).
        /// For cards shown outside play: the grave pile and the deck editor.
        /// </summary>
        public static void AddPrintedStatDigits(RectTransform art, CardData d, float scale)
        {
            CardStatNumbers n = CardStatNumbers.Default;
            if (n == null || d == null || d.baseSprite == null) return;
            AddPrintedDigit(art, CardStatNumbers.Pick(n.cost, d.cost), CostCell, scale);
            if (d.type != CardType.Servant) return;
            AddPrintedDigit(art, CardStatNumbers.Pick(n.health, d.health), HealthCell, scale);
            AddPrintedDigit(art, CardStatNumbers.Pick(n.attack, d.attack), AttackCell, scale);
        }

        static void AddPrintedDigit(RectTransform art, Sprite sprite, Vector2 cellTopLeft, float scale)
        {
            if (sprite == null) return;
            var go = new GameObject("StatDigit", typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(art, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f); // top-left corner of the art
            rt.sizeDelta = DigitCellSize * scale;
            rt.anchoredPosition = new Vector2(cellTopLeft.x, -cellTopLeft.y) * scale;
        }

        /// <summary>Puts an image over a rectangle of the *_Base art (pixels, top-left origin, y down).</summary>
        void PlaceOnArt(Image img, Vector2 cellTopLeft, Vector2 cellSize)
        {
            img.transform.SetAsLastSibling();
            RectTransform frameRt = frameImage.rectTransform;
            Rect r = frameRt.rect;
            Vector2 artSize = frameImage.sprite.rect.size;
            float scale = Mathf.Min(r.width / artSize.x, r.height / artSize.y);
            Vector2 artTopLeft = r.center + new Vector2(-artSize.x, artSize.y) * (0.5f * scale);
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = cellSize * scale;
            rt.localScale = Vector3.one;
            rt.anchoredPosition = artTopLeft + new Vector2(cellTopLeft.x, -cellTopLeft.y) * scale - r.center;
        }

        /// <summary>
        /// On cards with their own *_Base art, cost / ATK / HP are drawn with the number sprites in the
        /// boxes printed on the art, and the old placeholder circles are hidden.
        /// Damaged HP is red, buffed ATK/HP is green.
        /// </summary>
        void RefreshStatDigits(CardData d, bool customFrame)
        {
            if (statNumbers == null) statNumbers = CardStatNumbers.Default;
            bool useDigits = customFrame && frameImage != null && frameImage.sprite != null && statNumbers != null;
            bool servant = d.type == CardType.Servant;

            SetCircleVisible(costText, !useDigits);
            SetCircleVisible(attackText, !useDigits);
            if (healthBox) healthBox.SetActive(servant && !useDigits);

            if (!useDigits)
            {
                ShowDigit(ref costDigits, null, CostCell);
                ShowDigit(ref attackDigits, null, AttackCell);
                ShowDigit(ref healthDigits, null, HealthCell);
                return;
            }

            CardStatNumbers n = statNumbers;
            Sprite[] atkSet = Card.attack > d.attack ? n.attackBuffed : n.attack;
            // Red while hurt (below its current max), green while above its printed HP (Bloom, OVERGROW...).
            Sprite[] hpSet = Card.health < Card.maxHealth ? n.healthDamaged : (Card.health > d.health ? n.healthBuffed : n.health);

            ShowDigit(ref costDigits, CardStatNumbers.Pick(n.cost, d.cost), CostCell);
            ShowDigit(ref attackDigits, servant ? CardStatNumbers.Pick(atkSet, Card.attack) : null, AttackCell);
            ShowDigit(ref healthDigits, servant ? CardStatNumbers.Pick(hpSet, Mathf.Max(0, Card.health)) : null, HealthCell);
        }

        /// <summary>Hides/shows the placeholder circle a stat text sits in (e.g. "Cost", "Attack").</summary>
        void SetCircleVisible(TMP_Text text, bool on)
        {
            if (text == null) return;
            Transform circle = text.transform.parent;
            if (circle == null || circle == transform || circle == visual || (front && circle == front.transform)) return;
            circle.gameObject.SetActive(on);
        }

        /// <summary>Shows a number sprite at a cell position on the card art (hidden when sprite is null).</summary>
        void ShowDigit(ref Image img, Sprite sprite, Vector2 cellTopLeft)
        {
            if (sprite == null)
            {
                if (img) img.enabled = false;
                return;
            }

            if (img == null)
            {
                var go = new GameObject("StatDigit", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(frameImage.transform, false);
                img = go.GetComponent<Image>();
                img.raycastTarget = false;
                img.preserveAspect = false;
            }
            img.transform.SetAsLastSibling(); // draw above the art and its children
            img.sprite = sprite;
            img.enabled = true;

            // Where the (aspect-preserved) art is actually drawn inside the frame's rect.
            RectTransform frameRt = frameImage.rectTransform;
            Rect r = frameRt.rect;
            Vector2 artSize = frameImage.sprite.rect.size;
            float scale = Mathf.Min(r.width / artSize.x, r.height / artSize.y);
            Vector2 artTopLeft = r.center + new Vector2(-artSize.x, artSize.y) * (0.5f * scale);

            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = DigitCellSize * scale;
            rt.localScale = Vector3.one;
            // anchoredPosition is measured from the anchor (centre of the parent rect)
            rt.anchoredPosition = artTopLeft + new Vector2(cellTopLeft.x, -cellTopLeft.y) * scale - r.center;
        }

        void SaveFrameDefaults()
        {
            if (defaultsSaved) return;
            defaultsSaved = true;
            if (healthText) healthDefaultColor = healthText.color; // once, before any damage tint

            // Works with prefabs made before these fields existed.
            if (frameImage == null && front != null) frameImage = front.GetComponent<Image>();
            if (faceBackground == null && front != null)
            {
                Transform face = front.transform.Find("Face");
                if (face != null) faceBackground = face.GetComponent<Image>();
            }

            if (frameImage)
            {
                defaultFrameSprite = frameImage.sprite;
                defaultFrameType = frameImage.type;
                defaultFrameColor = frameImage.color;
            }
            else defaultFrameType = Image.Type.Sliced;
        }

        /// <summary>Greys out cards you can't afford.</summary>
        public void SetPlayable(bool playable)
        {
            if (canvasGroup) canvasGroup.alpha = playable ? 1f : 0.5f;
        }

        // ---------------------------------------------------------------- input

        public void OnPointerClick(PointerEventData eventData)
        {
            if (IsAnimating || onClick == null) return;
            PlaySound(selectSound, 0.8f);
            onClick.Invoke(this);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            hovered = true;
            if (InHand && !IsAnimating) RestPose();
            // Swish only for your own face-up hand cards (not the enemy's hidden hand or board cards).
            if (InHand && IsFaceUp && !IsAnimating) PlaySound(hoverSound, 0.35f);
            HoverChanged?.Invoke(this, true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            hovered = false;
            if (InHand && !IsAnimating) RestPose();
            HoverChanged?.Invoke(this, false);
        }

        void OnDisable()
        {
            // A card destroyed or hidden under the mouse never gets OnPointerExit.
            if (hovered) { hovered = false; HoverChanged?.Invoke(this, false); }
        }

        /// <summary>Normal resting position: lifted if hovered/selected in hand, flat otherwise.</summary>
        void RestPose()
        {
            bool lifted = InHand && (hovered || selected);
            // In the fanned hand a lifted card straightens up and rises straight up, so it's easy to read.
            Quaternion straighten = lifted ? Quaternion.Inverse(transform.localRotation) : Quaternion.identity;
            visual.localPosition = lifted ? straighten * new Vector3(0f, hoverLift, 0f) : Vector3.zero;
            visual.localRotation = straighten;
            visual.localScale = Vector3.one * (lifted ? hoverScale : 1f);
            SetOnTop(lifted);
        }

        // ---------------------------------------------------------------- animations

        /// <summary>
        /// Call right after the card was moved to its new place (hand or slot).
        /// The card's picture starts at worldStart and flies to its new spot.
        /// </summary>
        /// <param name="startWorldScale">The picture's on-screen scale before the move (visual.lossyScale.x),
        /// so a card shrinking from the big hand into a small slot does it smoothly. 0 = no change.</param>
        public void FlyFrom(Vector3 worldStart, float delay = 0f, float startRotationZ = 0f, float startWorldScale = 0f)
        {
            StartCoroutine(FlyRoutine(worldStart, delay, startRotationZ, startWorldScale));
        }

        IEnumerator FlyRoutine(Vector3 worldStart, float delay, float startRotZ, float startWorldScale)
        {
            animCount++;
            SetOnTop(true);

            // Make a layout group (if any) place the root at its final slot right now.
            if (transform.parent is RectTransform parentRect)
                LayoutRebuilder.ForceRebuildLayoutImmediate(parentRect);

            visual.position = worldStart;
            visual.localRotation = Quaternion.Euler(0f, 0f, startRotZ);
            float rootScale = transform.lossyScale.x;
            float fromScale = startWorldScale > 0f && rootScale > 0f ? startWorldScale / rootScale : 0.95f;
            visual.localScale = Vector3.one * fromScale;

            if (delay > 0f) yield return new WaitForSeconds(delay);

            float t = 0f;
            while (t < 1f)
            {
                t = Mathf.Min(1f, t + Time.deltaTime / flyDuration);
                float e = EaseInOutCubic(t);
                // Target is read every frame, so it stays correct if the layout shifts mid-flight.
                visual.position = Vector3.Lerp(worldStart, transform.position, e);
                visual.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(startRotZ, 0f, e));
                // Lifts a little mid-flight, then settles, so the eye can follow it.
                visual.localScale = Vector3.one * (Mathf.Lerp(fromScale, 1f, e) + 0.08f * Mathf.Sin(t * Mathf.PI));
                yield return null;
            }

            animCount--;
            RestPose();
            // Landed on the board (drawing into your hand stays quiet).
            if (!InHand) PlaySound(placeSound, 0.9f);
        }

        /// <summary>
        /// Attack: pulls back and grows (wind-up), lunges at the target, holds on the hit, then eases home.
        /// Yield on it from a coroutine; damage is applied when it finishes.
        /// </summary>
        public IEnumerator AttackNudge(Vector3 targetWorld, float duration = 0.8f)
        {
            animCount++;
            SetOnTop(true);
            Vector3 start = transform.position;
            Vector3 hit = Vector3.Lerp(start, targetWorld, 0.6f);
            Vector3 windUp = Vector3.LerpUnclamped(start, targetWorld, -0.08f);

            yield return Tween(duration * 0.30f, t =>       // wind-up
            {
                float e = EaseInOutCubic(t);
                visual.position = Vector3.Lerp(start, windUp, e);
                visual.localScale = Vector3.one * Mathf.Lerp(1f, 1.1f, e);
            });
            yield return Tween(duration * 0.20f, t =>       // lunge
            {
                visual.position = Vector3.Lerp(windUp, hit, t * t * t);
            });
            yield return new WaitForSeconds(duration * 0.15f);   // impact
            yield return Tween(duration * 0.35f, t =>       // return
            {
                float e = EaseInOutCubic(t);
                visual.position = Vector3.Lerp(hit, transform.position, e);
                visual.localScale = Vector3.one * Mathf.Lerp(1.1f, 1f, e);
            });

            animCount--;
            RestPose();
        }

        /// <summary>Grows and shrinks once (used when a trap springs).</summary>
        public IEnumerator Pulse(float duration = 0.6f)
        {
            animCount++;
            SetOnTop(true);
            yield return Tween(duration, t => visual.localScale = Vector3.one * (1f + 0.25f * Mathf.Sin(EaseInOutCubic(t) * Mathf.PI)));
            animCount--;
            RestPose();
        }

        /// <summary>Flies the card to a point (e.g. the grave), then destroys it and calls onArrive.</summary>
        public void FlyToAndDestroy(Vector3 targetWorld, Action onArrive, float delay = 0.15f)
        {
            InHand = false;
            if (canvasGroup) canvasGroup.blocksRaycasts = false;
            if (Card != null && Card.view == this) Card.view = null;
            StartCoroutine(FlyToRoutine(targetWorld, onArrive, delay));
        }

        IEnumerator FlyToRoutine(Vector3 targetWorld, Action onArrive, float delay)
        {
            animCount++;
            SetOnTop(true);
            if (delay > 0f) yield return new WaitForSeconds(delay);

            Vector3 start = visual.position;
            Vector3 startScale = visual.localScale;
            yield return Tween(flyDuration, t =>
            {
                float e = EaseInOutCubic(t);
                visual.position = Vector3.Lerp(start, targetWorld, e);
                visual.localRotation = Quaternion.Euler(0f, 0f, e * 12f);
                visual.localScale = Vector3.Lerp(startScale, Vector3.one * 0.9f, e);
            });

            onArrive?.Invoke();
            Destroy(gameObject);
        }

        // ---------------------------------------------------------------- sounds

        // Loaded from any Resources folder: card_select, card_hover, card_place
        static AudioClip selectSound, hoverSound, placeSound;

        static void LoadSounds()
        {
            if (selectSound == null) selectSound = Resources.Load<AudioClip>("card_select");
            if (hoverSound == null) hoverSound = Resources.Load<AudioClip>("card_hover");
            if (placeSound == null) placeSound = Resources.Load<AudioClip>("card_place");
        }

        static void PlaySound(AudioClip clip, float volume) => UIClickSound.PlayClip(clip, volume);

        // ---------------------------------------------------------------- helpers

        /// <summary>Draws this card above everything else (nested canvas with a high sorting order).</summary>
        void SetOnTop(bool on)
        {
            if (!on && onTopCanvas == null) return;
            if (onTopCanvas == null)
            {
                onTopCanvas = visual.GetComponent<Canvas>();
                if (onTopCanvas == null) onTopCanvas = visual.gameObject.AddComponent<Canvas>();
            }
            onTopCanvas.overrideSorting = on;
            onTopCanvas.sortingOrder = on ? 100 : 0;
        }

        /// <summary>Runs step(t) every frame with t going 0..1 over 'duration' seconds, always ending on exactly 1.</summary>
        static IEnumerator Tween(float duration, Action<float> step)
        {
            if (duration <= 0f) { step(1f); yield break; }
            for (float t = 0f; t < 1f; )
            {
                t = Mathf.Min(1f, t + Time.deltaTime / duration);
                step(t);
                yield return null;
            }
        }

        /// <summary>Slow start, slow finish: no snapping or overshoot.</summary>
        static float EaseInOutCubic(float t) =>
            t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f;
    }
}