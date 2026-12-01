using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace JPHACKS2026
{
    /// <summary>
    /// 「自分の物語（AI）」：今ある場面と登場人物のまま、プレイヤーが声で行動を伝えると、
    /// ClaudeがAIの語り部として続きの展開を作る。場面（浜辺・海・竜宮城・村）の切り替えもAIが決める。
    /// </summary>
    public static class AiStoryFlow
    {
        static readonly string[] Scenes = { "beach", "sea", "ryugu", "village" };

        public static IEnumerator Run(GameManager gm)
        {
            var input = AiPlayerInput.Create();
            var history = new List<AiHistoryItem>();
            string scene = "beach";
            string said = "";
            int turn = 0;

            yield return gm.GoToArea("beach");

            while (true)
            {
                AiReply reply = null;
                string error = null;
                gm.Subtitle.Show("", "物語を紡いでいます……");
                yield return AiStoryClient.Request(scene, turn, said, history, (r, e) => { reply = r; error = e; });
                gm.Subtitle.Hide();

                if (reply == null)
                {
                    int sel = -1;
                    gm.Menu.Show("つながりません", error ?? "", ("もう一度", () => sel = 0), ("タイトルに戻る", () => sel = 1));
                    while (sel < 0)
                    {
                        int k = GameInput.DebugNumberKeyDown();
                        if (k == 0 || k == 1) sel = k;
                        yield return null;
                    }
                    gm.Menu.Hide();
                    if (sel == 1) { gm.GoToTitle(); yield break; }
                    continue;
                }

                // 場面の切り替え（AIが選んだ場面が、いまと違うときだけ）
                if (System.Array.IndexOf(Scenes, reply.scene) >= 0 && reply.scene != scene)
                {
                    yield return gm.GoToArea(reply.scene);
                    scene = reply.scene;
                }

                // 語りと登場人物のセリフ
                var told = new StringBuilder();
                foreach (var line in reply.lines)
                {
                    if (string.IsNullOrEmpty(line.text)) continue;
                    yield return gm.narration.Say(new Line("", line.speaker ?? "", line.text));
                    if (told.Length > 0) told.Append(' ');
                    told.Append(string.IsNullOrEmpty(line.speaker) ? line.text : line.speaker + "「" + line.text + "」");
                }
                history.Add(new AiHistoryItem { who = "story", text = told.ToString() });

                if (reply.ended)
                {
                    yield return Ending(gm, reply.ending);
                    yield break;
                }

                // プレイヤーの番：声で話す（または文字で入力）
                string prompt = string.IsNullOrEmpty(reply.prompt) ? "あなたはどうしますか？" : reply.prompt;
                gm.Rig.LocomotionEnabled = false;
                input.Begin();
                string shown = null;
                while (!input.Done)
                {
                    input.KeepAlive();
                    string status = prompt + "\n" + input.Status;
                    if (status != shown)
                    {
                        shown = status;
                        gm.Subtitle.Show("", status);
                    }
                    yield return null;
                }
                gm.Subtitle.Hide();
                gm.Rig.LocomotionEnabled = true;

                said = input.Result;
                history.Add(new AiHistoryItem { who = "player", text = said });
                turn++;
            }
        }

        static IEnumerator Ending(GameManager gm, string title)
        {
            int sel = -1;
            string body = "<size=130%><color=#FFE6B0>『" + (string.IsNullOrEmpty(title) ? "あなただけの物語" : title) + "』</color></size>\n<size=80%>あなたがつくった、あなただけの物語</size>";
            gm.Menu.Show("おわり", body, ("もう一度つくる", () => sel = 0), ("タイトルに戻る", () => sel = 1));
            while (sel < 0)
            {
                int k = GameInput.DebugNumberKeyDown();
                if (k == 0 || k == 1) sel = k;
                yield return null;
            }
            gm.Menu.Hide();
            if (sel == 0) gm.StartAiStory();
            else gm.GoToTitle();
        }
    }
}
