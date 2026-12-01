using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace JPHACKS2026
{
    [Serializable] public class AiHistoryItem { public string who; public string text; }
    [Serializable] public class AiLine { public string speaker; public string text; }
    [Serializable] public class AiReply { public AiLine[] lines; public string scene; public string prompt; public bool ended; public string ending; }

    [Serializable] class AiRequestBody { public string scene; public int turn; public int maxTurns; public string said; public AiHistoryItem[] history; }
    [Serializable] class AiErrorBody { public string message; }
    [Serializable] class AiErrorWrapper { public AiErrorBody error; }

    /// <summary>サーバー（Supabase Edge Function）経由でClaudeに物語の続きを作らせる。</summary>
    public static class AiStoryClient
    {
        /// <summary>done(返答, エラー文)。成功なら返答があり、失敗なら返答は null でエラー文が入る。</summary>
        public static IEnumerator Request(string scene, int turn, string said, List<AiHistoryItem> history, Action<AiReply, string> done)
        {
            var body = new AiRequestBody
            {
                scene = scene,
                turn = turn,
                maxTurns = AiStoryConfig.MaxTurns,
                said = said ?? "",
                history = history.ToArray(),
            };
            byte[] payload = Encoding.UTF8.GetBytes(JsonUtility.ToJson(body));

            using (var www = new UnityWebRequest(AiStoryConfig.FunctionUrl, UnityWebRequest.kHttpVerbPOST))
            {
                www.uploadHandler = new UploadHandlerRaw(payload);
                www.downloadHandler = new DownloadHandlerBuffer();
                www.SetRequestHeader("Content-Type", "application/json");
                www.SetRequestHeader("apikey", AiStoryConfig.AnonKey);
                www.SetRequestHeader("Authorization", "Bearer " + AiStoryConfig.AnonKey);
                www.timeout = 40;
                yield return www.SendWebRequest();

                string text = www.downloadHandler != null ? www.downloadHandler.text : "";
                if (www.result != UnityWebRequest.Result.Success)
                {
                    done(null, ExtractError(text) ?? ("通信できませんでした（" + www.error + "）"));
                    yield break;
                }
                AiReply reply = null;
                try { reply = JsonUtility.FromJson<AiReply>(text); }
                catch (Exception) { /* 下で処理 */ }
                if (reply == null || reply.lines == null || reply.lines.Length == 0)
                {
                    done(null, ExtractError(text) ?? "物語の続きを受け取れませんでした");
                    yield break;
                }
                done(reply, null);
            }
        }

        static string ExtractError(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                var e = JsonUtility.FromJson<AiErrorWrapper>(json);
                if (e != null && e.error != null && !string.IsNullOrEmpty(e.error.message)) return e.error.message;
            }
            catch (Exception) { }
            return null;
        }
    }
}
