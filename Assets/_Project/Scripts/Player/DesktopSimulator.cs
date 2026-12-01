using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR;

namespace JPHACKS2026
{
    /// <summary>
    /// ヘッドセットなしで遊ぶためのPC操作。XRデバイスが無効なときだけ有効になる（VRのときは何もしない）。
    /// 右ドラッグ：見回す / Q・E：向きを変える / WASD：移動 / マウス：右手を動かす / 左クリック：UI決定
    /// 左クリック：右手で持つ・離して置く / G・F：従来のグリップ / H：右手を口元へ / X：首を横に振る
    /// 1〜3：選択肢を直接選ぶ / Space：台詞送り / Esc・Tab：ポーズ / F1：操作説明の表示切り替え
    /// </summary>
    [DefaultExecutionOrder(-90)]
    public class DesktopSimulator : MonoBehaviour
    {
        public static bool Active { get; private set; }

        public PlayerRig rig;
        public float eyeHeight = 1.6f;
        public float lookSpeed = 0.15f;

        float yaw, pitch;
        float shakeTime, shakeAmount;
        GameObject help;
        float helpAutoHide = 14f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Active = false;
        float checkTimer = 1.5f;
        bool decided;

        void Update()
        {
            if (!decided)
            {
                // XRの初期化を少し待ってから判定する
                checkTimer -= Time.unscaledDeltaTime;
                if (XRSettings.isDeviceActive && rig.head.GetComponent<TrackedPose>().IsTracking) { decided = true; Active = false; return; }
                if (checkTimer > 0) return;
                decided = true;
                Active = !XRSettings.isDeviceActive;
                if (Active)
                {
                    Debug.Log("[DesktopSimulator] XRデバイスが見つからないため、デスクトップ操作で動かします。");
                    rig.head.localPosition = new Vector3(0, eyeHeight, 0);
                    rig.head.localRotation = Quaternion.identity;
                    CreateHelp();
                }
            }
            if (!Active) return;

            var mouse = Mouse.current;
            var keyboard = Keyboard.current;
            if (mouse != null && mouse.rightButton.isPressed)
            {
                var d = mouse.delta.ReadValue();
                yaw += d.x * lookSpeed;
                pitch = Mathf.Clamp(pitch - d.y * lookSpeed, -80, 80);
            }
            if (keyboard != null && !AiPlayerInput.Capturing)   // AIの物語で文字や声を入れているあいだは、キー操作を止める
            {
                // Q・E：マウスを使わず向きを変える
                float turn = (keyboard.eKey.isPressed ? 1f : 0f) - (keyboard.qKey.isPressed ? 1f : 0f);
                yaw += turn * 100f * Time.unscaledDeltaTime;
                // X：首を横に振る（断る）。押している間、頭が左右に往復する
                bool shaking = keyboard.xKey.isPressed;
                shakeAmount = Mathf.MoveTowards(shakeAmount, shaking ? 1f : 0f, Time.unscaledDeltaTime * 8f);
                if (shaking) shakeTime += Time.unscaledDeltaTime;
                if (keyboard.f1Key.wasPressedThisFrame && help != null) { help.SetActive(!help.activeSelf); helpAutoHide = 0f; }
            }
            if (help != null && helpAutoHide > 0f)
            {
                helpAutoHide -= Time.unscaledDeltaTime;
                if (helpAutoHide <= 0f) help.SetActive(false);
            }
            float shake = Mathf.Sin(shakeTime * Mathf.PI * 2f * 2.5f) * 28f * shakeAmount;
            rig.head.localRotation = Quaternion.Euler(pitch, yaw + shake, 0);

            UpdateHands();
        }

        /// <summary>画面の左下に出す、PC用の操作説明。F1で表示を切り替える。</summary>
        void CreateHelp()
        {
            var canvasObj = new GameObject("DesktopHelp", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasObj.transform.SetParent(transform, false);
            var canvas = canvasObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 200;
            var scaler = canvasObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var panel = UIFactory.CreateImage(canvasObj.transform, "Panel", new Color(0.1f, 0.07f, 0.05f, 0.82f), new Vector2(1180, 270));
            var rt = (RectTransform)panel.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.zero;
            rt.anchoredPosition = new Vector2(24, 24);
            var text = UIFactory.CreateText(panel.transform, "Text",
                "<b>PC操作（ヘッドセットなし）</b>\n" +
                "WASD：移動　　Q・E：向きを変える　　右ボタンを押しながらマウス：見回す\n" +
                "マウス：右手を動かす　　左クリック：つかむ・ボタンを押す\n" +
                "H：右手を口元へ（食べる）　　X：首を横に振る（断る）\n" +
                "1〜3：選択肢を直接選ぶ　　Space：台詞送り\n" +
                "Esc・Tab：ポーズ　　F1：この説明を出す・消す",
                30, Color.white, new Vector2(1140, 240), Vector2.zero, TextAlignmentOptions.TopLeft);
            UIFactory.Stretch((RectTransform)text.transform, 20);
            help = panel.gameObject;
        }

        void UpdateHands()
        {
            var cam = rig.head.GetComponent<Camera>();
            var kb = Keyboard.current;
            var mouse = Mouse.current;

            // 左手は視界の左下に固定
            rig.leftHand.transform.position = rig.head.TransformPoint(new Vector3(-0.22f, -0.25f, 0.45f));
            rig.leftHand.transform.rotation = rig.head.rotation;

            Vector3 target;
            if (kb != null && kb.hKey.isPressed)
            {
                target = rig.head.TransformPoint(new Vector3(0, -0.08f, 0.12f));
            }
            else
            {
                var ray = mouse != null ? cam.ScreenPointToRay(mouse.position.ReadValue()) : new Ray(rig.head.position, rig.head.forward);
                float dist = 0.6f;
                if (Physics.Raycast(ray, out var hit, 1.3f, ~0, QueryTriggerInteraction.Ignore)) dist = Mathf.Max(0.25f, hit.distance - 0.03f);
                target = ray.GetPoint(dist);
            }
            var rh = rig.rightHand.transform;
            rh.position = Vector3.Lerp(rh.position, target, 1 - Mathf.Exp(-25f * Time.unscaledDeltaTime));
            rh.rotation = rig.head.rotation;
        }

        public static Vector2 Move()
        {
            var kb = Keyboard.current;
            if (kb == null) return Vector2.zero;
            var v = Vector2.zero;
            if (kb.wKey.isPressed) v.y += 1;
            if (kb.sKey.isPressed) v.y -= 1;
            if (kb.dKey.isPressed) v.x += 1;
            if (kb.aKey.isPressed) v.x -= 1;
            return v;
        }

        public void LookAt(Vector3 worldPoint)
        {
            rig.head.rotation = Quaternion.LookRotation(worldPoint - rig.head.position);
            yaw = rig.head.localEulerAngles.y;
            pitch = Mathf.DeltaAngle(0, rig.head.localEulerAngles.x);
        }

        public static float Grip(HandSide side)
        {
            var kb = Keyboard.current;
            if (kb == null) return 0;
            return (side == HandSide.Right ? kb.gKey.isPressed : kb.fKey.isPressed) ? 1 : 0;
        }

        public static float Trigger(HandSide side)
        {
            var mouse = Mouse.current;
            if (side != HandSide.Right || mouse == null) return 0;
            return mouse.leftButton.isPressed ? 1 : 0;
        }
    }
}
