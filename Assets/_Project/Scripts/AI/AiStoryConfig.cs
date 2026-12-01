namespace JPHACKS2026
{
    /// <summary>
    /// 「自分の物語（AI）」の接続先。ClaudeのAPIキーはサーバー（Supabase Edge Function「douwa-story」）だけが持つので、
    /// ここに書くのは公開しても問題のない鍵（Supabaseのanonキー）だけ。
    /// </summary>
    public static class AiStoryConfig
    {
        public const string FunctionUrl = "https://fbkllqektscrvjxoelbn.supabase.co/functions/v1/douwa-story";
        public const string AnonKey = "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJpc3MiOiJzdXBhYmFzZSIsInJlZiI6ImZia2xscWVrdHNjcnZqeG9lbGJuIiwicm9sZSI6ImFub24iLCJpYXQiOjE3OTU5NzA3NzYsImV4cCI6MjExMTU0Njc3Nn0.dgyfGp8meDMsfRH2-TIbF3Wk6KzpPCZ9pVeFm-1vVBw";

        /// <summary>物語の長さ（プレイヤーが話す回数）。この回数を超えるとAIが結末に向かう。</summary>
        public const int MaxTurns = 8;
    }
}
