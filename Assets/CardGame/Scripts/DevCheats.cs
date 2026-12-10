using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CardGame
{
    /// <summary>
    /// Developer cheat, bound to M. Only active in the Unity editor and development builds.
    ///
    /// M toggles god mode. Turning it on also gives +99 gold. While on, your servants are immune to
    /// everything (damage, TORRENT, Entangle, traps) and have 999 ATK. Turning it off puts their real ATK back.
    /// GameManager applies it to the board (see GameManager.ApplyDevMode).
    /// </summary>
    public class DevCheats : MonoBehaviour
    {
        public const int GoldPerPress = 99;
        public const int ServantAttack = 999;

        /// <summary>Toggled by M: player servants are immune and hit for 999.</summary>
        public static bool GodMode { get; private set; }

        /// <summary>Fired on every M press, after GodMode changes (the battle refreshes the board and logs it).</summary>
        public static event Action Activated;

        TextMeshProUGUI toast;
        float toastTime;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void CreateOnStart()
        {
            GodMode = false;
            Activated = null;
            if (!Debug.isDebugBuild) return; // never in release builds
            var go = new GameObject("Dev Cheats (M)", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            DontDestroyOnLoad(go);
            go.AddComponent<DevCheats>();
        }

        void Awake()
        {
            var canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 600; // above everything, including the pause menu
            var scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var textGo = new GameObject("Toast", typeof(RectTransform), typeof(TextMeshProUGUI));
            textGo.transform.SetParent(transform, false);
            toast = textGo.GetComponent<TextMeshProUGUI>();
            var style = Resources.Load<PauseMenuStyle>(PauseMenuStyle.ResourcePath);
            if (style != null && style.font != null) toast.font = style.font;
            toast.fontSize = 34f;
            toast.color = new Color(0.55f, 1f, 0.55f, 1f);
            toast.alignment = TextAlignmentOptions.Center;
            toast.outlineWidth = 0.25f;
            toast.outlineColor = new Color32(10, 20, 10, 255);
            toast.raycastTarget = false;
            var rt = toast.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -130f);
            rt.sizeDelta = new Vector2(1400f, 50f);
            toast.gameObject.SetActive(false);
        }

        void Update()
        {
            if (toast.gameObject.activeSelf)
            {
                toastTime -= Time.unscaledDeltaTime;
                toast.alpha = Mathf.Clamp01(toastTime);
                if (toastTime <= 0f) toast.gameObject.SetActive(false);
            }

            Keyboard k = Keyboard.current;
            if (k == null || PauseMenu.IsPaused || !k.mKey.wasPressedThisFrame) return;

            GodMode = !GodMode;
            if (GodMode)
            {
                ProloguePurse.Current.EarnGold(GoldPerPress);
                Debug.Log($"[DevCheats] God mode ON: servants immune, {ServantAttack} ATK. +{GoldPerPress} gold (now {ProloguePurse.Current.Gold}).");
                toast.text = $"DEV: +{GoldPerPress} GOLD   ·   GOD MODE ON (M TO TURN OFF)";
                toast.color = new Color(0.55f, 1f, 0.55f, 1f);
            }
            else
            {
                Debug.Log("[DevCheats] God mode OFF.");
                toast.text = "DEV: GOD MODE OFF";
                toast.color = new Color(1f, 0.6f, 0.55f, 1f);
            }
            Activated?.Invoke();

            toast.alpha = 1f;
            toastTime = 2.5f;
            toast.gameObject.SetActive(true);
        }
    }
}
