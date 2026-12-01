using System.Collections;
using UnityEngine;
#if (UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN) && !DOUWA_NO_VOICE
using UnityEngine.Windows.Speech;
#endif

namespace JPHACKS2026
{
    /// <summary>
    /// 「自分の物語（AI）」でプレイヤーの発言を受け取る。声（Windowsの音声入力）で話すと文字になり、
    /// うまく聞き取れないときは画面下の入力欄に打ち込んで Enter で送れる。
    /// 声が使えない環境（Windows以外）は文字入力だけになる。
    /// コンパイルエラーで音声が使えないときは、Scripting Define Symbols に DOUWA_NO_VOICE を追加すると音声部分だけ外せる。
    /// </summary>
    public class AiPlayerInput : MonoBehaviour
    {
        static AiPlayerInput instance;

        /// <summary>発言の受け付け中（このあいだ、移動などのキー操作を止める）。ポーズ中は false。</summary>
        public static bool Capturing =>
            instance != null && instance.active && !(GameManager.Instance != null && GameManager.Instance.IsPaused);

        public string Status { get; private set; } = "";
        public string Result { get; private set; } = "";
        public bool Done { get; private set; }

        bool active;
        bool focusPending;
        string typed = "";
        float lastKeepAlive;

        public static AiPlayerInput Create()
        {
            if (instance != null) Destroy(instance.gameObject);
            var go = new GameObject("AiPlayerInput");
            instance = go.AddComponent<AiPlayerInput>();
            return instance;
        }

        /// <summary>物語を進めるコルーチンが生きている間、毎フレーム呼ぶ。止まったら入力も自動でやめる。</summary>
        public void KeepAlive() => lastKeepAlive = Time.unscaledTime;

        public void Begin()
        {
            Result = "";
            typed = "";
            Done = false;
            active = true;
            focusPending = true;
            lastKeepAlive = Time.unscaledTime;
#if (UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN) && !DOUWA_NO_VOICE
            Status = "声で話してください（または下の欄に打ち込んで Enter）";
            StartVoice();
#else
            Status = "下の欄に打ち込んで Enter で送ってください";
#endif
        }

        public void Cancel()
        {
            active = false;
#if (UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN) && !DOUWA_NO_VOICE
            StopVoice();
#endif
        }

        void Submit(string text)
        {
            text = (text ?? "").Trim();
            if (text.Length == 0 || Done) return;
            Result = text;
            Done = true;
            Cancel();
        }

        void Update()
        {
            // 物語のコルーチンが止まった（タイトルに戻った等）ら、入力を受け付けたままにしない
            if (active && Time.unscaledTime - lastKeepAlive > 0.6f) Cancel();
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
#if (UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN) && !DOUWA_NO_VOICE
            StopVoice();
#endif
        }

        void OnGUI()
        {
            if (!Capturing) return;
            float w = Mathf.Min(900f, Screen.width - 40f), h = 150f;
            var rect = new Rect((Screen.width - w) / 2f, Screen.height - h - 24f, w, h);
            GUI.Box(rect, GUIContent.none);

            var label = new GUIStyle(GUI.skin.label) { fontSize = 22, wordWrap = true, alignment = TextAnchor.MiddleLeft };
            label.normal.textColor = Color.white;
            GUI.Label(new Rect(rect.x + 16f, rect.y + 8f, w - 32f, 56f), Status, label);

            var e = Event.current;
            bool enter = e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter);
            if (enter) e.Use();

            var field = new GUIStyle(GUI.skin.textField) { fontSize = 24 };
            GUI.SetNextControlName("AiInput");
            typed = GUI.TextField(new Rect(rect.x + 16f, rect.y + 72f, w - 160f, 44f), typed, 80, field);
            if (focusPending && e.type == EventType.Repaint) { GUI.FocusControl("AiInput"); focusPending = false; }

            if (GUI.Button(new Rect(rect.x + w - 130f, rect.y + 72f, 114f, 44f), "送る") || enter) Submit(typed);
        }

#if (UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN) && !DOUWA_NO_VOICE
        DictationRecognizer recognizer;
        bool voiceBroken;

        void StartVoice()
        {
            if (voiceBroken) return;
            try
            {
                if (PhraseRecognitionSystem.isSupported) PhraseRecognitionSystem.Shutdown();
                recognizer = new DictationRecognizer();
                recognizer.InitialSilenceTimeoutSeconds = 30f;
                recognizer.AutoSilenceTimeoutSeconds = 2.5f;
                recognizer.DictationHypothesis += OnHypothesis;
                recognizer.DictationResult += OnResult;
                recognizer.DictationComplete += OnComplete;
                recognizer.DictationError += OnError;
                recognizer.Start();
                Debug.Log("[AI声] 認識を開始 status=" + recognizer.Status + " マイク=" + string.Join(",", Microphone.devices));
                StartCoroutine(WatchVoice(recognizer));
            }
            catch (System.Exception ex)
            {
                BreakVoice("声の入力を始められませんでした（" + ex.Message + "）");
            }
        }

        void StopVoice()
        {
            if (recognizer == null) return;
            var r = recognizer;
            recognizer = null;
            try
            {
                r.DictationHypothesis -= OnHypothesis;
                r.DictationResult -= OnResult;
                r.DictationComplete -= OnComplete;
                r.DictationError -= OnError;
                if (r.Status == SpeechSystemStatus.Running) r.Stop();
                r.Dispose();
            }
            catch (System.Exception) { }
        }

        void BreakVoice(string message)
        {
            voiceBroken = true;
            Status = message + "\n下の欄に打ち込んで Enter で送ってください";
        }

        void OnHypothesis(string text)
        {
            Debug.Log("[AI声] 途中: " + text);
            if (active && !string.IsNullOrEmpty(text)) Status = "聞いています……　" + text;
        }

        void OnResult(string text, ConfidenceLevel confidence)
        {
            Debug.Log("[AI声] 結果: " + text + " (" + confidence + ")");
            if (active) Submit(text);
        }

        void OnComplete(DictationCompletionCause cause)
        {
            Debug.Log("[AI声] 終了: " + cause);
            if (!active || Done) return;
            if (cause == DictationCompletionCause.Complete || cause == DictationCompletionCause.TimeoutExceeded
                || cause == DictationCompletionCause.PauseLimitExceeded)
                StartCoroutine(RestartVoice());   // 何も話さないまま区切れただけなので、もう一度聞く
            else
                BreakVoice("声がうまく使えません（" + cause + "）。Windowsの「オンライン音声認識」とマイクの設定を確認してください。");
        }

        void OnError(string error, int hresult)
        {
            Debug.Log("[AI声] エラー: " + error + " hresult=0x" + hresult.ToString("X"));
            if (active && !Done) BreakVoice("声の認識でエラーが出ました。Windowsの「オンライン音声認識」とマイクの設定を確認してください。");
        }

        IEnumerator WatchVoice(DictationRecognizer r)
        {
            for (int i = 1; i <= 8; i++)
            {
                yield return new WaitForSecondsRealtime(1f);
                if (recognizer != r) yield break;
                string st;
                try { st = r.Status.ToString(); } catch (System.Exception ex) { st = "例外:" + ex.Message; }
                Debug.Log("[AI声] " + i + "秒後 status=" + st);
            }
        }

        IEnumerator RestartVoice()
        {
            yield return null;
            if (!active || Done || voiceBroken) yield break;
            StopVoice();
            StartVoice();
        }
#endif
    }
}
